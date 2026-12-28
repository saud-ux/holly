using System;
using System.Collections.Generic;
using UnityEngine;
using PCLockdown.Moderation;
using PCLockdown.Online;

namespace PCLockdown.Core
{
    public enum GamePhase
    {
        MainMenu,
        Lobby,
        Playing,
        Meeting,
        TechWin,
        SaboteurWin
    }

    /// <summary>
    /// PC PANIC GameManager supporting 16 players, host-selected 1/2/3 Impostors,
    /// 12 tasks, voting/ejection, sabotage/power state, and lobby countdown.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("WHO BROKE IT? Match Settings")]
        [SerializeField] private int maxPlayers = PCPanicConfig.MaxPlayers; // 16
        [SerializeField] private int impostorCount = 2; // 1, 2, or 3
        [SerializeField] private int targetPCsToDeliver = 1;
        [SerializeField] private float lobbyCountdownSeconds = 45f;
        [SerializeField] private float matchDurationSeconds = 540f; // 9 min for 16 players
        [SerializeField] private bool startInMainMenu = true;
        [SerializeField] private float meetingDurationSeconds = 60f;
        [Tooltip("Shares an online match between the devices. The host creates it with the room.")]
        [SerializeField] private MatchSync matchSyncPrefab;
        [Tooltip("Placeholder players cast random votes so meetings can be tested before online play exists.")]
        [SerializeField] private bool placeholderBotsVote = true;

        [Header("Runtime State")]
        [SerializeField] private GamePhase currentPhase = GamePhase.MainMenu;
        [SerializeField] private int deliveredPCs = 0;
        [SerializeField] private float remainingTime;
        [SerializeField] private float lobbyTimer;
        [SerializeField] private bool powerOnline = true;
        [SerializeField] private string lastResultMessage = "";

        public const int SkipVote = -1;
        public const int MaxChatLength = 120;

        private List<PlayerSlotInfo> players = new List<PlayerSlotInfo>();
        private readonly Dictionary<int, float> botVoteAt = new Dictionary<int, float>();
        private float meetingTimer;
        private float meetingCooldown;
        private float pendingMeetingCooldown;
        private int skipVotes;
        private float hostVoiceMeters = PCPanicConfig.ProximityVoiceMeters;
        private CrewTheme hostCrewTheme;
        private CrewStyle hostCrewStyle;

        public int MaxPlayers => maxPlayers;
        public int ImpostorCount => impostorCount;
        public GamePhase CurrentPhase => currentPhase;
        public int DeliveredPCs => deliveredPCs;
        public int TargetPCs => targetPCsToDeliver;
        public float RemainingTime => remainingTime;
        public float LobbyTimer => lobbyTimer;
        public bool PowerOnline => powerOnline;
        public string LastResultMessage => lastResultMessage;
        public IReadOnlyList<PlayerSlotInfo> Players => players;

        public const int MinOnlinePlayers = 2;

        /// <summary>True while playing in an online room.</summary>
        public bool IsOnline { get; private set; }
        /// <summary>True on the device that decides the match: always offline, only the host online.</summary>
        public bool IsAuthority => !IsOnline || RoomService.Instance.IsHost;
        public MatchWorld World { get; private set; }
        /// <summary>How many metres voices carry. The host decides for the whole room.</summary>
        public float VoiceMeters => IsAuthority ? PCPanicConfig.ProximityVoiceMeters : hostVoiceMeters;

        /// <summary>What the crew wears. The host decides for the whole room.</summary>
        public CrewTheme CrewTheme => IsAuthority ? PCPanicConfig.HostCrewTheme : hostCrewTheme;

        /// <summary>What kind of figures the crew are. The host decides for the whole room.</summary>
        public CrewStyle CrewStyle => IsAuthority ? PCPanicConfig.HostCrewStyle : hostCrewStyle;

        public float MeetingTimer => meetingTimer;
        public float MeetingCooldown => meetingCooldown;

        public PlayerSlotInfo LocalPlayer => players.Find(p => p.isLocalPlayer);
        public bool IsLocalPlayerEjected => LocalPlayer != null && !LocalPlayer.isAlive;

        public event Action<int, int> OnProgressChanged;
        public event Action<GamePhase> OnPhaseChanged;
        public event Action<bool> OnPowerChanged;
        public event Action<float> OnTimerTick;
        public event Action OnRosterChanged;
        /// <summary>Short message for the local player (vote result, faulty PC...).</summary>
        public event Action<string> OnNotice;
        /// <summary>A message in the meeting chat that everyone may see, and who wrote it.</summary>
        public event Action<PlayerSlotInfo, string> OnChatMessage;
        /// <summary>Raised when a match starts so world objects return to their starting state.</summary>
        public static event Action OnMatchReset;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            impostorCount = Mathf.Clamp(PCPanicConfig.HostImpostorCount, 1, 3);
            players = PCPanicConfig.BuildDefault16Roster(impostorCount);
            World = new MatchWorld();
        }

        private void Start()
        {
            remainingTime = matchDurationSeconds;
            lobbyTimer = lobbyCountdownSeconds;
            SetPhase(startInMainMenu ? GamePhase.MainMenu : GamePhase.Lobby);
            OnRosterChanged?.Invoke();

            RoomService.Instance.OnRoomEntered += EnterOnlineLobby;
            RoomService.Instance.OnRoomClosed += LeaveOnlineLobby;
            OnlinePlayer.OnPlayersChanged += RefreshOnlineRoster;
        }

        private void OnDestroy()
        {
            OnlinePlayer.OnPlayersChanged -= RefreshOnlineRoster;
            if (RoomService.Instance == null) return;
            RoomService.Instance.OnRoomEntered -= EnterOnlineLobby;
            RoomService.Instance.OnRoomClosed -= LeaveOnlineLobby;
        }

        private void Update()
        {
            if (currentPhase == GamePhase.Lobby)
            {
                // An online room waits for its players instead of counting down
                if (IsOnline) return;
                if (lobbyTimer > 0f)
                {
                    lobbyTimer = Mathf.Max(0f, lobbyTimer - Time.deltaTime);
                    OnTimerTick?.Invoke(lobbyTimer);
                }
                if (lobbyTimer <= 0f) StartMatch();
                return;
            }

            if (currentPhase == GamePhase.Meeting)
            {
                if (IsAuthority) TickMeeting();
                return;
            }

            if (currentPhase != GamePhase.Playing || !IsAuthority) return;

            meetingCooldown = Mathf.Max(0f, meetingCooldown - Time.deltaTime);
            remainingTime -= Time.deltaTime;
            OnTimerTick?.Invoke(Mathf.Max(0f, remainingTime));

            if (remainingTime <= 0f)
            {
                remainingTime = 0f;
                lastResultMessage = "انتهى الوقت! فاز المخربون (Impostors).";
                SetPhase(GamePhase.SaboteurWin);
            }
        }

        public void SetImpostorCount(int count)
        {
            impostorCount = Mathf.Clamp(count, 1, 3);
            PCPanicConfig.HostImpostorCount = impostorCount;
            if (!IsOnline) players = PCPanicConfig.BuildDefault16Roster(impostorCount);
            OnRosterChanged?.Invoke();
        }

        public void EnterLobby()
        {
            lobbyTimer = lobbyCountdownSeconds;
            players = PCPanicConfig.BuildDefault16Roster(impostorCount);
            SetPhase(GamePhase.Lobby);
            OnRosterChanged?.Invoke();
        }

        public void ReturnToMainMenu()
        {
            SetPhase(GamePhase.MainMenu);
        }

        private void EnterOnlineLobby()
        {
            IsOnline = true;
            ResetWorld();
            if (IsAuthority) Instantiate(matchSyncPrefab).NetworkObject.Spawn();
            ShowOnlineLobby();
        }

        private void ShowOnlineLobby()
        {
            currentPhase = GamePhase.Lobby;
            RefreshOnlineRoster();
            SetPhase(GamePhase.Lobby);
        }

        /// <summary>Host only: brings everyone back to the lobby after a match.</summary>
        public void ReturnToOnlineLobby()
        {
            if (!IsOnline || !IsAuthority) return;
            ResetWorld();
            ShowOnlineLobby();
            RoomService.Instance.IsLocked = false;
        }

        private void LeaveOnlineLobby(string message)
        {
            IsOnline = false;
            ResetWorld();
            players = PCPanicConfig.BuildDefault16Roster(impostorCount);
            SetPhase(GamePhase.MainMenu);
            OnRosterChanged?.Invoke();
            if (!string.IsNullOrEmpty(message)) ShowNotice(message);
        }

        private void RefreshOnlineRoster()
        {
            // A running match keeps the players it started with
            if (!IsOnline || currentPhase != GamePhase.Lobby) return;
            players = PCPanicConfig.BuildOnlineRoster(OnlinePlayer.Spawned);
            OnRosterChanged?.Invoke();
        }

        /// <summary>Host only: a player's device left the room during the match.</summary>
        public void RemoveOnlinePlayer(int slot)
        {
            bool isRunning = currentPhase == GamePhase.Playing || currentPhase == GamePhase.Meeting;
            if (!isRunning || !players[slot].isAlive) return;
            players[slot].isAlive = false;
            OnRosterChanged?.Invoke();
            Announce($"{players[slot].displayName} طلع من المباراة.");
            if (CheckWinConditions()) return;
            // The others may have been waiting for this vote only
            if (currentPhase == GamePhase.Meeting && HasEveryoneVoted) ResolveMeeting();
        }

        /// <summary>Shows a match decided by the host on another player's device.</summary>
        public void ShowOnlineMatch(MatchStatus status, float secondsLeft, float meetingSeconds, string result)
        {
            impostorCount = status.impostorCount;
            hostVoiceMeters = Mathf.Max(PCPanicConfig.MinVoiceMeters, status.voiceMeters);
            hostCrewTheme = status.crewTheme;
            hostCrewStyle = status.crewStyle;
            deliveredPCs = status.deliveredPCs;
            remainingTime = secondsLeft;
            bool isMeeting = status.phase == GamePhase.Meeting;
            meetingTimer = isMeeting ? meetingSeconds : 0f;
            meetingCooldown = isMeeting ? 0f : meetingSeconds;
            lastResultMessage = result;
            if (powerOnline != status.powerOnline)
            {
                powerOnline = status.powerOnline;
                OnPowerChanged?.Invoke(powerOnline);
            }
            if (currentPhase == status.phase) return;
            if (status.phase == GamePhase.Lobby) ShowOnlineLobby();
            else SetPhase(status.phase);
        }

        public void ShowOnlineRoster(List<PlayerSlotInfo> roster)
        {
            players = roster;
            OnRosterChanged?.Invoke();
        }

        /// <summary>Shows a message on this device only.</summary>
        public void ShowNotice(string message)
        {
            OnNotice?.Invoke(message);
        }

        /// <summary>Shows a message to every player. Online, only the host may call this.</summary>
        public void Announce(string message)
        {
            ShowNotice(message);
            if (IsOnline) MatchSync.Instance.SendNotice(message);
        }

        /// <summary>Puts tasks, parts, benches, racks and the power back to how a match starts.</summary>
        public void ResetWorld()
        {
            deliveredPCs = 0;
            remainingTime = matchDurationSeconds;
            powerOnline = true;
            meetingCooldown = 0f;
            lastResultMessage = "";
            if (TaskManager.Instance != null) TaskManager.Instance.ResetAllTasks();
            OnMatchReset?.Invoke();
            OnPowerChanged?.Invoke(powerOnline);
        }

        public void StartMatch()
        {
            if (IsOnline)
            {
                if (!IsAuthority || currentPhase != GamePhase.Lobby) return;
                RefreshOnlineRoster();
                if (players.Count < MinOnlinePlayers) return;
                PCPanicConfig.DealRoles(players, PCPanicConfig.LimitImpostors(impostorCount, players.Count));
                RoomService.Instance.IsLocked = true;
            }
            else
            {
                players = PCPanicConfig.BuildDefault16Roster(impostorCount);
            }

            ResetWorld();
            if (IsOnline) MatchSync.Instance.BeginMatch();
            SetPhase(GamePhase.Playing);
            OnProgressChanged?.Invoke(deliveredPCs, targetPCsToDeliver);
            OnRosterChanged?.Invoke();
        }

        public void RegisterDeliveredPC(bool containsFaultyPart)
        {
            if (currentPhase != GamePhase.Playing) return;
            if (containsFaultyPart)
            {
                remainingTime = Mathf.Max(0f, remainingTime - 25f);
                lastResultMessage = "الجهاز فيه قطعة مخرّبة! (-25 ثانية) رجعت القطع لأماكنها.";
                Announce(lastResultMessage);
                return;
            }
            deliveredPCs++;
            OnProgressChanged?.Invoke(deliveredPCs, targetPCsToDeliver);
            // Ends the match by itself when it was the last task
            TaskManager.Instance?.CompleteTask(TaskId.BuildPC);
        }

        public void TriggerTechWinByTasks()
        {
            if (currentPhase != GamePhase.Playing) return;
            lastResultMessage = "أتم التقنيون جميع المهام! فاز فريق التقنيين.";
            SetPhase(GamePhase.TechWin);
        }

        public void SetPowerState(bool isOnline)
        {
            if (powerOnline == isOnline) return;
            powerOnline = isOnline;
            OnPowerChanged?.Invoke(powerOnline);
            if (!isOnline)
                TaskManager.Instance?.SabotageTask(TaskId.RestoreBreaker);
            else
                TaskManager.Instance?.CompleteTask(TaskId.RestoreBreaker);
        }

        /// <summary>Starts a meeting unless the button is still cooling down. The cooldown runs after the meeting ends.</summary>
        public bool TriggerEmergencyMeeting(float cooldownSeconds = 30f)
        {
            if (currentPhase != GamePhase.Playing || meetingCooldown > 0f) return false;
            pendingMeetingCooldown = cooldownSeconds;
            TaskManager.Instance?.CompleteTask(TaskId.CallEmergencyMeeting);
            // Completing a task can end the match
            if (currentPhase != GamePhase.Playing) return false;

            skipVotes = 0;
            meetingTimer = meetingDurationSeconds;
            botVoteAt.Clear();
            foreach (var p in players)
            {
                p.votesReceived = 0;
                p.hasVoted = false;
                if (placeholderBotsVote && p.isBotPlaceholder && p.isAlive)
                    botVoteAt[p.slotIndex] = meetingDurationSeconds - UnityEngine.Random.Range(3f, 15f);
            }
            SetPhase(GamePhase.Meeting);
            OnRosterChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Records one vote (targetSlot = SkipVote to skip). The meeting resolves when every living
        /// player has voted or the timer runs out.
        /// </summary>
        public bool CastVote(int voterSlot, int targetSlot)
        {
            if (currentPhase != GamePhase.Meeting) return false;
            if (!IsAliveSlot(voterSlot) || players[voterSlot].hasVoted) return false;
            if (targetSlot != SkipVote && !IsAliveSlot(targetSlot)) return false;

            players[voterSlot].hasVoted = true;
            if (targetSlot == SkipVote) skipVotes++;
            else players[targetSlot].votesReceived++;
            OnRosterChanged?.Invoke();

            if (HasEveryoneVoted) ResolveMeeting();
            return true;
        }

        private bool HasEveryoneVoted => players.TrueForAll(p => !p.isAlive || p.hasVoted);

        /// <summary>
        /// Shows a living player's message to everyone in the meeting. Online, only the host may call this.
        /// Returns why the message was refused, in words for its writer, or nothing.
        /// </summary>
        public string PostChat(int slot, string message)
        {
            if (currentPhase != GamePhase.Meeting || !IsAliveSlot(slot)) return "";
            string text = RoomService.CleanText(message, MaxChatLength);
            if (text.Length == 0) return "";

            PlayerSlotInfo writer = players[slot];
            if (!ChatModerationGuard.Instance.IsAllowed(AccountOf(writer), writer.displayName, text, out string refusal)) return refusal;
            ShowChat(slot, text);
            if (IsOnline) MatchSync.Instance.SendChat(slot, text);
            return "";
        }

        public void ShowChat(int slot, string message)
        {
            if (slot < players.Count) OnChatMessage?.Invoke(players[slot], message);
        }

        /// <summary>The account that warnings and bans belong to.</summary>
        public string AccountOf(PlayerSlotInfo player)
        {
            if (!IsOnline) return "local_host";
            OnlinePlayer avatar = OnlinePlayer.FindClient(player.clientId);
            return avatar != null ? avatar.Account : $"client_{player.clientId}";
        }

        private bool IsAliveSlot(int slot)
        {
            return slot >= 0 && slot < players.Count && players[slot].isAlive;
        }

        private void TickMeeting()
        {
            meetingTimer = Mathf.Max(0f, meetingTimer - Time.deltaTime);

            foreach (var p in players)
            {
                if (p.hasVoted || !botVoteAt.TryGetValue(p.slotIndex, out float voteAt) || meetingTimer > voteAt) continue;
                List<PlayerSlotInfo> options = players.FindAll(o => o.isAlive && o.slotIndex != p.slotIndex);
                int pick = UnityEngine.Random.Range(-1, options.Count);
                CastVote(p.slotIndex, pick < 0 ? SkipVote : options[pick].slotIndex);
                if (currentPhase != GamePhase.Meeting) return;
            }

            if (meetingTimer <= 0f) ResolveMeeting();
        }

        /// <summary>Ejects the player with the most votes. A tie, or a skip count that matches it, ejects nobody.</summary>
        private void ResolveMeeting()
        {
            PlayerSlotInfo target = null;
            int best = skipVotes;
            foreach (var p in players)
            {
                if (!p.isAlive) continue;
                if (p.votesReceived > best) { best = p.votesReceived; target = p; }
                else if (p.votesReceived == best) target = null;
            }

            if (target != null)
            {
                target.isAlive = false;
                string roleAr = target.role == PlayerRole.Impostor ? "مُخرِّب (Impostor)!" : "تقني بريء.";
                lastResultMessage = $"تم التصويت على طرد {target.displayName} ({target.colorNameAr}) — كان {roleAr}";
            }
            else
            {
                lastResultMessage = "تعادل أو تخطي — لم يُطرد أحد.";
            }

            meetingCooldown = pendingMeetingCooldown;
            OnRosterChanged?.Invoke();
            Announce(lastResultMessage);
            // Without an ejection the numbers are the same as before the meeting
            if (target == null || !CheckWinConditions()) SetPhase(GamePhase.Playing);
        }

        private bool CheckWinConditions()
        {
            int aliveTech = 0;
            int aliveImp = 0;
            foreach (var p in players)
            {
                if (!p.isAlive) continue;
                if (p.role == PlayerRole.Impostor) aliveImp++;
                else aliveTech++;
            }

            if (aliveImp == 0)
            {
                lastResultMessage = "ما بقى أي مخرّب! فاز التقنيون.";
                SetPhase(GamePhase.TechWin);
                return true;
            }
            if (aliveImp >= aliveTech)
            {
                lastResultMessage = "تساوى عدد المخربين مع التقنيين! فاز المخربون.";
                SetPhase(GamePhase.SaboteurWin);
                return true;
            }
            if (TaskManager.Instance != null && TaskManager.Instance.CoreCompletedCount >= TaskManager.Instance.CoreTotalCount)
            {
                lastResultMessage = "أكمل التقنيون كل مهام الـ PC والسيت أب! فاز التقنيون.";
                SetPhase(GamePhase.TechWin);
                return true;
            }
            return false;
        }

        private void SetPhase(GamePhase newPhase)
        {
            currentPhase = newPhase;
            OnPhaseChanged?.Invoke(currentPhase);
        }
    }
}
