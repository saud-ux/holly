using System.Collections.Generic;
using UnityEngine;
using PCLockdown.Online;

namespace PCLockdown.Core
{
    /// <summary>
    /// Who hears whom in an online room. Voices fade with distance, a meeting brings everyone to one table, and the
    /// living never hear an ejected player. Each device decides this for the voices it plays, so a changed game on
    /// another device cannot get around it. VoiceRoom carries the sound.
    /// </summary>
    public class ProximityVoiceManager : MonoBehaviour
    {
        // Vivox passes positions on only a few times a second
        private const float UpdateInterval = 0.2f;

        public static ProximityVoiceManager Instance { get; private set; }

        [Tooltip("Enter the first room with the microphone off.")]
        [SerializeField] private bool micMuted = false;

        private readonly HashSet<string> mutedAccounts = new HashSet<string>();
        private VoiceRoom voice;
        private float nextUpdate;

        public VoiceState State => voice.State;
        public bool IsMicMuted => voice.IsMicMuted;

        private static bool IsMatchRunning => GameManager.Instance.CurrentPhase == GamePhase.Playing || GameManager.Instance.CurrentPhase == GamePhase.Meeting;
        /// <summary>True when the living do not hear this device's player.</summary>
        public bool IsLocalPlayerUnheard => IsMatchRunning && GameManager.Instance.IsLocalPlayerEjected;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            voice = new VoiceRoom(MayHearAccount) { IsMicMuted = micMuted };
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            voice.Enter(gm.IsOnline && MatchSync.Instance != null ? MatchSync.Instance.VoiceChannel : "");
            voice.Volume = PCPanicConfig.MasterVolume;
            voice.Tick();

            if (voice.State != VoiceState.On || Time.time < nextUpdate) return;
            nextUpdate = Time.time + UpdateInterval;
            MoveVoice(gm);
            voice.RefreshHearing();
        }

        private void MoveVoice(GameManager gm)
        {
            if (gm.CurrentPhase == GamePhase.Lobby || gm.CurrentPhase == GamePhase.Playing)
            {
                Transform head = CrewLineup.Instance.LocalPlayer.ViewCamera.transform;
                voice.MoveTo(head.position * (VoiceRoom.Reach / gm.VoiceMeters), head.forward, head.up);
                return;
            }
            // Meetings and results are for talking together, wherever everyone stands
            voice.MoveTo(Vector3.zero, Vector3.forward, Vector3.up);
        }

        public void ToggleMic()
        {
            voice.IsMicMuted = !voice.IsMicMuted;
        }

        /// <summary>Whether this device's player has muted another one. Nobody else notices.</summary>
        public bool IsMuted(PlayerSlotInfo player) => mutedAccounts.Contains(GameManager.Instance.AccountOf(player));

        public void ToggleMuted(PlayerSlotInfo player)
        {
            string account = GameManager.Instance.AccountOf(player);
            if (!mutedAccounts.Remove(account)) mutedAccounts.Add(account);
            voice.RefreshHearing();
        }

        /// <summary>Whether a player is talking and can be heard here.</summary>
        public bool IsSpeaking(PlayerSlotInfo player)
        {
            if (player.isLocalPlayer && IsMicMuted) return false;
            return MayHear(player) && voice.IsSpeaking(GameManager.Instance.AccountOf(player));
        }

        private bool MayHear(PlayerSlotInfo player)
        {
            if (IsMuted(player)) return false;
            return player.isAlive || !IsMatchRunning || GameManager.Instance.IsLocalPlayerEjected;
        }

        private bool MayHearAccount(string account)
        {
            GameManager gm = GameManager.Instance;
            foreach (PlayerSlotInfo player in gm.Players)
            {
                if (gm.AccountOf(player) == account) return MayHear(player);
            }
            // Someone in the voice channel who is not a player in this room
            return false;
        }
    }
}
