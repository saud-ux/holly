using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Vivox;
using UnityEngine;

namespace PCLockdown.Online
{
    public enum VoiceState { Off, Connecting, On, Failed }

    /// <summary>
    /// Carries the voices of one online room through Vivox, and connects again by itself when that fails.
    /// It knows no game rules: ProximityVoiceManager tells it where this player is and who may be heard.
    /// </summary>
    public class VoiceRoom
    {
        /// <summary>
        /// How far voices carry, in Vivox's own units. Vivox fixes this when the channel opens, so the game scales
        /// its metres to it, and the host can change the range while people talk.
        /// </summary>
        public const int Reach = 100;
        // Full volume within the first ninth of the range, which is 2 of 18 metres
        private const int FullVolumeReach = 11;
        private const float RetrySeconds = 10f;

        // Everyone within earshot, by account. Vivox adds and removes people as they come closer or walk away.
        private readonly Dictionary<string, VivoxParticipant> people = new Dictionary<string, VivoxParticipant>();
        private readonly Func<string, bool> mayHear;

        private IVivoxService vivox;
        private string wantedRoom = "";
        private string joinedRoom = "";
        private bool isChanging;
        private float retryAt;
        private bool isMicMuted;
        private float volume = 1f;

        /// <param name="mayHear">Whether an account's voice may be played on this device.</param>
        public VoiceRoom(Func<string, bool> mayHear)
        {
            this.mayHear = mayHear;
        }

        public VoiceState State { get; private set; } = VoiceState.Off;

        public bool IsMicMuted
        {
            get => isMicMuted;
            set
            {
                isMicMuted = value;
                ApplyMic();
            }
        }

        /// <summary>From 0 to 1, like AudioListener.volume, which has no effect on Vivox.</summary>
        public float Volume
        {
            get => volume;
            set
            {
                if (Mathf.Approximately(volume, value)) return;
                volume = value;
                ApplyVolume();
            }
        }

        private bool IsReady => vivox != null && vivox.InitializationState == VivoxInitializationState.Initialized;

        /// <summary>Which room to talk in. An empty name disconnects and lets go of the microphone.</summary>
        public void Enter(string room)
        {
            if (room == wantedRoom) return;
            wantedRoom = room;
            retryAt = 0f;
        }

        /// <summary>Call every frame: connects, disconnects and tries again when needed.</summary>
        public void Tick()
        {
            if (isChanging) return;
            if (wantedRoom == joinedRoom)
            {
                if (wantedRoom.Length == 0) State = VoiceState.Off;
                return;
            }
            if (Time.unscaledTime >= retryAt) _ = ChangeRoomAsync();
        }

        public void MoveTo(Vector3 position, Vector3 forward, Vector3 up)
        {
            if (State == VoiceState.On) vivox.Set3DPosition(position, position, forward, up, joinedRoom);
        }

        /// <summary>Asks again who may be heard, after something in the game has changed.</summary>
        public void RefreshHearing()
        {
            foreach (VivoxParticipant person in people.Values) ApplyHearing(person);
        }

        public bool IsSpeaking(string account)
        {
            return people.TryGetValue(account, out VivoxParticipant person) && person.SpeechDetected;
        }

        private async Task ChangeRoomAsync()
        {
            isChanging = true;
            string room = wantedRoom;
            try
            {
                State = room.Length > 0 ? VoiceState.Connecting : VoiceState.Off;
                Forget();
                // Signing out leaves the channel too
                if (vivox != null) await vivox.LogoutAsync();
                if (room.Length > 0) await SignInAsync();
                // The player may have left the room meanwhile. Then the next change signs out again.
                if (room.Length > 0 && room == wantedRoom)
                {
                    await JoinAsync(room);
                    State = VoiceState.On;
                }
                joinedRoom = room;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[VoiceRoom] Voice is not connected: {e.Message}");
                State = VoiceState.Failed;
                retryAt = Time.unscaledTime + RetrySeconds;
                // Signing in may have worked, and nobody should stay connected outside a room
                if (vivox != null) _ = vivox.LogoutAsync();
            }
            finally
            {
                isChanging = false;
            }
        }

        private async Task SignInAsync()
        {
            if (vivox != VivoxService.Instance)
            {
                vivox = VivoxService.Instance;
                vivox.ParticipantAddedToChannel += HandleAdded;
                vivox.ParticipantRemovedFromChannel += person => people.Remove(person.PlayerId);
                vivox.ConnectionRecovering += () => HandleConnection(VoiceState.Connecting);
                vivox.ConnectionRecovered += () => HandleConnection(VoiceState.On);
                vivox.ConnectionFailedToRecover += HandleDropped;
                vivox.LoggedOut += HandleDropped;
                vivox.ChannelLeft += _ => HandleDropped();
            }
            // Windows would otherwise turn down every other sound while the microphone is open
            if (!IsReady) await vivox.InitializeAsync(new VivoxConfigurationOptions { DisableAudioDucking = true });
            ApplyVolume();
            await vivox.LoginAsync();
            // Before joining, so a muted player is never heard for a moment
            ApplyMic();
        }

        private async Task JoinAsync(string room)
        {
            await vivox.JoinPositionalChannelAsync(room, ChatCapability.AudioOnly,
                new Channel3DProperties(Reach, FullVolumeReach, 1f, AudioFadeModel.LinearByDistance));
            // Some failures are only written to the log
            if (!vivox.ActiveChannels.ContainsKey(room)) throw new InvalidOperationException("the channel did not open");
        }

        private void HandleAdded(VivoxParticipant person)
        {
            people[person.PlayerId] = person;
            // Before any of their sound arrives
            ApplyHearing(person);
        }

        private void HandleConnection(VoiceState state)
        {
            if (!isChanging && joinedRoom.Length > 0) State = state;
        }

        // Also raised by our own sign out, which clears up after itself
        private void HandleDropped()
        {
            if (isChanging || joinedRoom.Length == 0) return;
            Forget();
            State = VoiceState.Connecting;
        }

        private void Forget()
        {
            people.Clear();
            joinedRoom = "";
        }

        private void ApplyHearing(VivoxParticipant person)
        {
            if (person.IsSelf) return;
            bool mute = !mayHear(person.PlayerId);
            if (person.IsMuted == mute) return;
            if (mute) person.MutePlayerLocally();
            else person.UnmutePlayerLocally();
        }

        private void ApplyMic()
        {
            if (!IsReady) return;
            if (isMicMuted) vivox.MuteInputDevice();
            else vivox.UnmuteInputDevice();
            // The device mute covers the microphone only. This way nothing leaves a muted player by any road.
            if (vivox.IsLoggedIn) _ = vivox.SetChannelTransmissionModeAsync(isMicMuted ? TransmissionMode.None : TransmissionMode.All);
        }

        private void ApplyVolume()
        {
            if (!IsReady) return;
            // Vivox counts in decibels: 0 changes nothing and -50 is its quietest
            int decibels = volume <= 0f ? -50 : Mathf.Max(-50, Mathf.RoundToInt(20f * Mathf.Log10(volume)));
            vivox.SetOutputDeviceVolume(decibels);
        }
    }
}
