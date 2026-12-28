using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using PCLockdown.Core;
using PCLockdown.Gameplay;
using PCLockdown.PCBuilding;

namespace PCLockdown.Online
{
    /// <summary>
    /// Shares one match between the devices in a room. The host runs the real match, checks every request and
    /// publishes the result; the other devices only show it.
    /// </summary>
    public class MatchSync : NetworkBehaviour
    {
        private const float PublishInterval = 1f / 15f;
        // The host sees other players slightly late, so they may have come closer than it knows
        private const float LatencyReach = 2f;
        private const double ClockTolerance = 0.25;
        private const float ChatInterval = 0.5f;

        private class TimedTask
        {
            public TaskStation station;
            public float elapsed;
        }

        private NetworkList<PartState> parts;
        private NetworkList<byte> taskPercents;
        private NetworkList<MatchPlayer> roster;
        private readonly NetworkVariable<MatchStatus> status = new NetworkVariable<MatchStatus>();
        private readonly NetworkVariable<FixedString512Bytes> result = new NetworkVariable<FixedString512Bytes>();
        private readonly NetworkVariable<FixedString64Bytes> voiceChannel = new NetworkVariable<FixedString64Bytes>();

        // Host: tasks being worked on, by player slot
        private readonly Dictionary<int, TimedTask> timedTasks = new Dictionary<int, TimedTask>();
        // Host: when each player may write in the chat again, by player slot
        private readonly Dictionary<int, float> nextChatAt = new Dictionary<int, float>();
        private float nextPublish;
        private int matchId;

        // Other devices: what is on screen now
        private PartState?[] shownParts;
        private PlayerSecret shownSecret;
        private int shownMatch;
        private bool rosterChanged;

        private static GameManager Game => GameManager.Instance;
        private static MatchWorld World => GameManager.Instance.World;
        private static PlayerInteractor LocalInteractor => CrewLineup.Instance.LocalInteractor;

        public static MatchSync Instance { get; private set; }
        /// <summary>Where this room talks. Only those who were let in ever get to know it.</summary>
        public string VoiceChannel { get; private set; }

        private void Awake()
        {
            parts = new NetworkList<PartState>();
            taskPercents = new NetworkList<byte>();
            roster = new NetworkList<MatchPlayer>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            shownParts = new PartState?[World.PartCount];
            if (IsServer)
            {
                voiceChannel.Value = new FixedString64Bytes(Guid.NewGuid().ToString("N"));
                for (int i = 0; i < World.PartCount; i++) parts.Add(World.Capture(i, SlotHolding));
                for (int i = 0; i < TaskManager.Instance.Tasks.Count; i++) taskPercents.Add(TaskManager.Instance.PercentAt(i));
            }
            else
            {
                roster.OnListChanged += HandleRosterChanged;
            }
            VoiceChannel = voiceChannel.Value.ToString();
        }

        public override void OnNetworkDespawn()
        {
            roster.OnListChanged -= HandleRosterChanged;
            if (Instance == this) Instance = null;
        }

        private void HandleRosterChanged(NetworkListEvent<MatchPlayer> change) => rosterChanged = true;

        private void Update()
        {
            if (!IsSpawned || !Game.IsOnline) return;
            if (!IsServer)
            {
                ShowMatch();
                return;
            }
            RunTimedTasks();
            if (Time.time < nextPublish) return;
            nextPublish = Time.time + PublishInterval;
            Publish();
        }

        // ---------------------------------------------------------------- Host

        /// <summary>Tells each player their role. Called before the match starts.</summary>
        public void BeginMatch()
        {
            matchId++;
            timedTasks.Clear();
            roster.Clear();
            for (int slot = 0; slot < Game.Players.Count; slot++)
            {
                PlayerSlotInfo player = Game.Players[slot];
                OnlinePlayer avatar = OnlinePlayer.FindClient(player.clientId);
                roster.Add(DescribePlayer(player, avatar));
                avatar.UseSlot(slot);
            }
            PublishSecrets();
        }

        private static MatchPlayer DescribePlayer(PlayerSlotInfo player, OnlinePlayer avatar)
        {
            return new MatchPlayer
            {
                clientId = player.clientId,
                name = new FixedString64Bytes(player.displayName),
                character = (byte)avatar.Character,
                isAlive = player.isAlive,
                hasVoted = player.hasVoted
            };
        }

        private void Publish()
        {
            MatchStatus now = new MatchStatus
            {
                matchId = matchId,
                phase = Game.CurrentPhase,
                powerOnline = Game.PowerOnline,
                // The clock stands still during a meeting
                endsAt = Game.CurrentPhase == GamePhase.Playing ? EndTime(Game.RemainingTime, status.Value.endsAt) : status.Value.endsAt,
                meetingClockEndsAt = EndTime(Game.CurrentPhase == GamePhase.Meeting ? Game.MeetingTimer : Game.MeetingCooldown, status.Value.meetingClockEndsAt),
                deliveredPCs = (byte)Game.DeliveredPCs,
                impostorCount = (byte)Game.ImpostorCount,
                voiceMeters = (byte)Game.VoiceMeters,
                crewTheme = Game.CrewTheme,
                crewStyle = Game.CrewStyle
            };
            for (int i = 0; i < World.Racks.Count; i++)
            {
                if (World.Racks[i].HasDeliveredPC) now.filledRacks |= 1u << i;
            }

            result.Value = new FixedString512Bytes(Game.LastResultMessage);
            for (int i = 0; i < parts.Count; i++)
            {
                PartState part = World.Capture(i, SlotHolding);
                if (!parts[i].Equals(part)) parts[i] = part;
            }
            for (int i = 0; i < taskPercents.Count; i++)
            {
                byte percent = TaskManager.Instance.PercentAt(i);
                if (taskPercents[i] != percent) taskPercents[i] = percent;
            }
            if (now.phase != GamePhase.Lobby)
            {
                for (int slot = 0; slot < roster.Count; slot++)
                {
                    MatchPlayer player = roster[slot];
                    PlayerSlotInfo current = Game.Players[slot];
                    if (player.isAlive == current.isAlive && player.hasVoted == current.hasVoted) continue;
                    player.isAlive = current.isAlive;
                    player.hasVoted = current.hasVoted;
                    roster[slot] = player;
                }
                PublishSecrets();
            }
            status.Value = now;
        }

        /// <summary>Turns a countdown into the server time it ends at, keeping the sent value while it is still right.</summary>
        private double EndTime(float secondsLeft, double sent)
        {
            if (secondsLeft <= 0f) return 0;
            double endsAt = NetworkManager.ServerTime.Time + secondsLeft;
            return System.Math.Abs(endsAt - sent) > ClockTolerance ? endsAt : sent;
        }

        private void PublishSecrets()
        {
            ushort impostors = 0;
            uint sabotaged = 0;
            for (int slot = 0; slot < Game.Players.Count; slot++)
            {
                if (Game.Players[slot].role == PlayerRole.Impostor) impostors |= (ushort)(1 << slot);
            }
            for (int i = 0; i < World.LoosePartCount; i++)
            {
                if (World.PartAt(i).IsFaulty) sabotaged |= 1u << i;
            }
            foreach (PlayerSlotInfo player in Game.Players)
            {
                OnlinePlayer avatar = OnlinePlayer.FindClient(player.clientId);
                if (avatar == null) continue;
                bool isImpostor = player.role == PlayerRole.Impostor;
                avatar.TellSecret(new PlayerSecret
                {
                    matchId = matchId,
                    role = player.role,
                    impostors = isImpostor ? impostors : (ushort)0,
                    sabotagedParts = isImpostor ? sabotaged : 0
                });
            }
        }

        private int SlotHolding(PCPartItem part)
        {
            for (int slot = 0; slot < Game.Players.Count; slot++)
            {
                OnlinePlayer avatar = OnlinePlayer.FindClient(Game.Players[slot].clientId);
                if (avatar != null && avatar.Interactor != null && avatar.Interactor.HeldItem == part) return slot;
            }
            return byte.MaxValue;
        }

        private int SlotOf(ulong clientId)
        {
            for (int slot = 0; slot < Game.Players.Count; slot++)
            {
                if (Game.Players[slot].clientId == clientId) return slot;
            }
            return -1;
        }

        /// <summary>Puts down what a leaving player holds and takes them out of the match.</summary>
        public void HandlePlayerLeft(OnlinePlayer avatar)
        {
            if (!Game.IsOnline || NetworkManager.ShutdownInProgress) return;
            if (avatar.Interactor != null) avatar.Interactor.DropHeldItem();
            int slot = SlotOf(avatar.OwnerClientId);
            if (slot < 0) return;
            timedTasks.Remove(slot);
            Game.RemoveOnlinePlayer(slot);
        }

        /// <summary>Starts the timer of a station for a player who has just used it.</summary>
        public void BeginTimedTask(TaskStation station, PlayerInteractor interactor)
        {
            int slot = interactor.Player.slotIndex;
            RpcParams player = RpcTarget.Single(interactor.Player.clientId, RpcTargetUse.Temp);
            if (timedTasks.Any(task => task.Key != slot && task.Value.station == station))
            {
                NoticeRpc(new FixedString512Bytes("فيه لاعب ثاني يسوي هالمهمة."), player);
                return;
            }
            timedTasks[slot] = new TimedTask { station = station };
            TimerStartedRpc((byte)World.IndexOf(station), player);
        }

        private void RunTimedTasks()
        {
            if (Game.CurrentPhase != GamePhase.Playing) timedTasks.Clear();
            foreach (int slot in timedTasks.Keys.ToList())
            {
                TimedTask task = timedTasks[slot];
                task.elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(task.elapsed / Mathf.Max(0.5f, task.station.DurationSeconds));
                if (progress >= 1f) timedTasks.Remove(slot);
                TaskManager.Instance.SetProgress(task.station.TaskId, progress);
                // Finishing the last task ends the match
                if (Game.CurrentPhase != GamePhase.Playing) return;
            }
        }

        public void SendNotice(string message) => NoticeRpc(new FixedString512Bytes(message), RpcTarget.NotServer);
        public void SendChat(int slot, string message) => ChatRpc((byte)slot, new FixedString512Bytes(message));

        /// <summary>Finds who sent a request, if they may act in the match now.</summary>
        private bool TryGetSender(RpcParams request, out PlayerInteractor sender)
        {
            sender = null;
            if (Game.CurrentPhase != GamePhase.Playing) return false;
            int slot = SlotOf(request.Receive.SenderClientId);
            if (slot < 0 || !Game.Players[slot].isAlive) return false;
            OnlinePlayer avatar = OnlinePlayer.FindClient(request.Receive.SenderClientId);
            sender = avatar != null ? avatar.Interactor : null;
            return sender != null;
        }

        private static bool IsInReach(PlayerInteractor sender, IInteractable target)
        {
            Vector3 chest = sender.transform.position + Vector3.up * 0.9f;
            float reach = sender.InteractRange + LatencyReach;
            return ((MonoBehaviour)target).GetComponentsInChildren<Collider>()
                .Any(c => Vector3.Distance(c.bounds.ClosestPoint(chest), chest) <= reach);
        }

        // ---------------------------------------------------------------- Requests from the other devices

        public void RequestInteract(IInteractable target)
        {
            int index = World.IndexOf(target);
            if (index >= 0) InteractRpc((byte)index);
        }

        public void RequestDropHeldItem() => DropHeldItemRpc();
        public void RequestSabotageHeldPart() => SabotageHeldPartRpc();

        public void RequestCancelTimedTask()
        {
            CancelTimedTaskRpc();
        }

        public void RequestVote(int targetSlot) => CastVoteRpc((sbyte)targetSlot);

        public void RequestChat(string message)
        {
            PostChatRpc(new FixedString512Bytes(RoomService.CleanText(message, GameManager.MaxChatLength)));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void InteractRpc(byte index, RpcParams request = default)
        {
            if (!TryGetSender(request, out PlayerInteractor sender)) return;
            IInteractable target = World.InteractableAt(index);
            if (target != null && IsInReach(sender, target) && target.CanInteract(sender)) target.Interact(sender);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void DropHeldItemRpc(RpcParams request = default)
        {
            if (TryGetSender(request, out PlayerInteractor sender)) sender.DropHeldItem();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void SabotageHeldPartRpc(RpcParams request = default)
        {
            if (TryGetSender(request, out PlayerInteractor sender)) sender.SabotageHeldPart();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void CancelTimedTaskRpc(RpcParams request = default)
        {
            timedTasks.Remove(SlotOf(request.Receive.SenderClientId));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void CastVoteRpc(sbyte targetSlot, RpcParams request = default)
        {
            Game.CastVote(SlotOf(request.Receive.SenderClientId), targetSlot);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void PostChatRpc(FixedString512Bytes message, RpcParams request = default)
        {
            ulong writer = request.Receive.SenderClientId;
            int slot = SlotOf(writer);
            if (nextChatAt.TryGetValue(slot, out float allowedAt) && Time.time < allowedAt) return;
            nextChatAt[slot] = Time.time + ChatInterval;
            string refusal = Game.PostChat(slot, message.ToString());
            if (refusal.Length > 0) NoticeRpc(new FixedString512Bytes(refusal), RpcTarget.Single(writer, RpcTargetUse.Temp));
        }

        // ---------------------------------------------------------------- Messages only the host may send

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void TimerStartedRpc(byte stationIndex, RpcParams player)
        {
            if (World.InteractableAt(stationIndex) is TaskStation station) station.ShowTimer();
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void NoticeRpc(FixedString512Bytes message, RpcParams players)
        {
            Game.ShowNotice(message.ToString());
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void ChatRpc(byte slot, FixedString512Bytes message)
        {
            Game.ShowChat(slot, message.ToString());
        }

        // ---------------------------------------------------------------- The other devices

        private void ShowMatch()
        {
            MatchStatus now = status.Value;
            OnlinePlayer me = OnlinePlayer.Local;
            if (me == null) return;
            // The role travels separately. Starting without it would show the wrong one.
            bool isMatch = now.phase != GamePhase.Lobby;
            if (isMatch && (me.Secret.matchId != now.matchId || roster.Count == 0)) return;

            bool isNewMatch = now.matchId != shownMatch;
            if (isNewMatch || (!isMatch && Game.CurrentPhase != GamePhase.Lobby))
            {
                shownMatch = now.matchId;
                Game.ResetWorld();
                Array.Clear(shownParts, 0, shownParts.Length);
            }
            if (isMatch && (isNewMatch || rosterChanged || !me.Secret.Equals(shownSecret))) ShowRoster(me.Secret);

            for (int i = 0; i < taskPercents.Count; i++) TaskManager.Instance.ShowPercent(i, taskPercents[i]);
            ShowParts();
            for (int i = 0; i < World.Racks.Count; i++)
            {
                bool filled = (now.filledRacks & (1u << i)) != 0;
                if (World.Racks[i].HasDeliveredPC != filled) World.Racks[i].ShowDelivered(filled);
            }

            Game.ShowOnlineMatch(now, SecondsUntil(now.endsAt), SecondsUntil(now.meetingClockEndsAt), result.Value.ToString());
        }

        private float SecondsUntil(double serverTime) => Mathf.Max(0f, (float)(serverTime - NetworkManager.ServerTime.Time));

        private void ShowRoster(PlayerSecret secret)
        {
            shownSecret = secret;
            rosterChanged = false;
            List<PlayerSlotInfo> players = new List<PlayerSlotInfo>(roster.Count);
            for (int slot = 0; slot < roster.Count; slot++)
            {
                MatchPlayer player = roster[slot];
                bool isMe = player.clientId == NetworkManager.LocalClientId;
                bool isKnownImpostor = (secret.impostors & (1 << slot)) != 0;
                players.Add(new PlayerSlotInfo
                {
                    slotIndex = slot,
                    clientId = player.clientId,
                    displayName = player.name.ToString(),
                    colorNameAr = PCPanicConfig.CrewPalette16[player.character].nameAr,
                    outfitColor = PCPanicConfig.CrewPalette16[player.character].color,
                    isAlive = player.isAlive,
                    hasVoted = player.hasVoted,
                    isLocalPlayer = isMe,
                    role = isMe ? secret.role : isKnownImpostor ? PlayerRole.Impostor : PlayerRole.Technician
                });
            }
            for (int i = 0; i < World.LoosePartCount; i++) World.PartAt(i).SetFaulty((secret.sabotagedParts & (1u << i)) != 0);
            Game.ShowOnlineRoster(players);
        }

        private void ShowParts()
        {
            int mySlot = Game.LocalPlayer != null ? Game.LocalPlayer.slotIndex : -1;
            for (int i = 0; i < World.LoosePartCount; i++) ShowPart(i, mySlot);

            // Filled benches make their PC here first, then it can be placed
            for (int b = 0; b < World.Benches.Count; b++)
            {
                int index = World.LoosePartCount + b;
                if (World.Benches[b].RefreshFromSlots()) shownParts[index] = null;
                ShowPart(index, mySlot);
            }
        }

        private void ShowPart(int index, int mySlot)
        {
            PartState part = parts[index];
            if (shownParts[index].HasValue && shownParts[index].Value.Equals(part)) return;
            if (World.Show(index, part, LocalInteractor, mySlot, HandOf)) shownParts[index] = part;
        }

        private static Transform HandOf(int slot)
        {
            if (slot >= Game.Players.Count) return null;
            OnlinePlayer avatar = OnlinePlayer.FindClient(Game.Players[slot].clientId);
            return avatar != null ? avatar.Hand : null;
        }
    }
}
