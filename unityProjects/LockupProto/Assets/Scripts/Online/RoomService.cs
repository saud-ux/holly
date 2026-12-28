using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.Online
{
    public enum RoomState { Offline, Connecting, InRoom, Leaving }

    public class RoomMember
    {
        public string id;
        public string name;
        public bool isHost;
        public bool isLocal;
        /// <summary>Their character in the scene, or null while they are still connecting.</summary>
        public OnlinePlayer avatar;
    }

    /// <summary>
    /// Creates, joins and leaves online rooms by code. A room lives as long as its host:
    /// when the host goes, everyone returns to the menu.
    /// </summary>
    public class RoomService : MonoBehaviour
    {
        public const int MaxNameLength = 16;
        private const string NameProperty = "name";
        private const string SavedNameKey = "WhoBrokeIt.PlayerName";
        private const int ReloadDelayMs = 2000;

        public static RoomService Instance { get; private set; }

        private readonly List<RoomMember> members = new List<RoomMember>();
        private ISession session;
        private bool runInBackgroundBefore;
        private bool isReloading;

        public RoomState State { get; private set; } = RoomState.Offline;
        public bool IsHost => session != null && session.IsHost;
        public string Code => session != null ? session.Code : "";
        /// <summary>The room's long id. Unlike the code nobody outside the room sees it, so it also names the voice channel.</summary>
        public string Id => session != null ? session.Id : "";
        /// <summary>Why the last attempt to create or join failed, in words for the player.</summary>
        public string LastError { get; private set; } = "";
        public IReadOnlyList<RoomMember> Members => members;
        public static string SavedName => PlayerPrefs.GetString(SavedNameKey, "");

        public event Action OnRoomEntered;
        public event Action OnMembersChanged;
        /// <summary>Raised with a message for the player, or an empty one when they chose to leave.</summary>
        public event Action<string> OnRoomClosed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateInstance()
        {
            GameObject host = new GameObject("RoomService");
            DontDestroyOnLoad(host);
            Instance = host.AddComponent<RoomService>();
        }

        private void OnDestroy()
        {
            // The session leaves by itself when the game quits
            Detach();
        }

        public Task CreateRoomAsync(string playerName)
        {
            return EnterAsync(playerName, async properties => await MultiplayerService.Instance.CreateSessionAsync(
                new SessionOptions
                {
                    Name = PCPanicConfig.GameTitle,
                    MaxPlayers = PCPanicConfig.MaxPlayers,
                    IsPrivate = true,
                    PlayerProperties = properties
                }.WithRelayNetwork()));
        }

        public Task JoinRoomAsync(string code, string playerName)
        {
            string cleanCode = CleanCode(code);
            if (cleanCode.Length == 0)
            {
                LastError = "اكتب كود الغرفة (حروف إنجليزية وأرقام).";
                return Task.CompletedTask;
            }
            return EnterAsync(playerName, properties => MultiplayerService.Instance.JoinSessionByCodeAsync(
                cleanCode, new JoinSessionOptions { PlayerProperties = properties }));
        }

        public Task LeaveRoomAsync()
        {
            return CloseAsync("");
        }

        /// <summary>Leaves the room and tells the player why.</summary>
        public void LeaveBecause(string message)
        {
            _ = CloseAsync(message);
        }

        /// <summary>Host only: keeps new players out while a match runs.</summary>
        public async void SetLocked(bool locked)
        {
            if (!IsHost) return;
            try
            {
                IHostSession hosted = session.AsHost();
                hosted.IsLocked = locked;
                await hosted.SavePropertiesAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RoomService] Could not {(locked ? "lock" : "unlock")} the room: {e.Message}");
            }
        }

        private async Task EnterAsync(string playerName, Func<Dictionary<string, PlayerProperty>, Task<ISession>> open)
        {
            if (State != RoomState.Offline) return;

            string cleanName = CleanName(playerName);
            if (cleanName.Length == 0)
            {
                LastError = "اكتب اسمك أول.";
                return;
            }

            State = RoomState.Connecting;
            LastError = "";
            PlayerPrefs.SetString(SavedNameKey, cleanName);

            ISession opened;
            try
            {
                await SignInAsync();
                // Lets a device with another version of the game read enough to find out, and say so
                NetworkManager.Singleton.NetworkConfig.EnsureNetworkVariableLengthSafety = true;
                opened = await open(new Dictionary<string, PlayerProperty>
                {
                    { NameProperty, new PlayerProperty(cleanName, VisibilityPropertyOptions.Member) }
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RoomService] Could not enter the room: {e}");
                LastError = Describe(e);
                State = RoomState.Offline;
                return;
            }

            // The game may have closed while connecting
            if (this == null) return;

            Attach(opened);
            State = RoomState.InRoom;
            RefreshMembers();
            OnRoomEntered?.Invoke();
        }

        private static async Task SignInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private void Attach(ISession opened)
        {
            session = opened;
            session.Changed += RefreshMembers;
            session.Deleted += HandleRoomDeleted;
            session.SessionHostChanged += HandleHostChanged;
            session.RemovedFromSession += HandleConnectionLost;
            NetworkManager.Singleton.OnClientStopped += HandleNetworkStopped;
            OnlinePlayer.OnPlayersChanged += RefreshMembers;

            // An unfocused window must keep answering, or the player is dropped
            runInBackgroundBefore = Application.runInBackground;
            Application.runInBackground = true;
        }

        private void Detach()
        {
            if (session == null) return;
            session.Changed -= RefreshMembers;
            session.Deleted -= HandleRoomDeleted;
            session.SessionHostChanged -= HandleHostChanged;
            session.RemovedFromSession -= HandleConnectionLost;
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnClientStopped -= HandleNetworkStopped;
            OnlinePlayer.OnPlayersChanged -= RefreshMembers;
            session = null;
            Application.runInBackground = runInBackgroundBefore;
        }

        private void HandleRoomDeleted() => _ = CloseAsync("الهوست قفل الغرفة.");
        private void HandleHostChanged(string newHostId) => _ = CloseAsync("الهوست طلع، وانتهت الغرفة.");
        private void HandleConnectionLost() => HandleNetworkStopped(IsHost);

        private void HandleNetworkStopped(bool wasHost)
        {
            // Players lose the connection before they hear that the host closed the room, so both look the same here
            _ = CloseAsync(wasHost ? "انقطع اتصالك، وانتهت الغرفة." : "الهوست قفل الغرفة أو انقطع الاتصال.");
        }

        private async Task CloseAsync(string message)
        {
            if (State != RoomState.InRoom) return;

            ISession closing = session;
            State = RoomState.Leaving;
            Detach();
            members.Clear();
            OnRoomClosed?.Invoke(message);

            try
            {
                if (closing.State == SessionState.Connected)
                {
                    // Whoever is host now also removes the room, so its code stops working
                    if (closing.IsHost) await closing.AsHost().DeleteAsync();
                    else await closing.LeaveAsync();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RoomService] The room was not left cleanly: {e.Message}");
            }

            if (this == null) return;
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
            State = RoomState.Offline;
        }

        private void RefreshMembers()
        {
            if (session == null) return;
            members.Clear();
            // Same order on every device: the host opened the room, so they are always first
            foreach (IReadOnlyPlayer player in session.Players.OrderBy(p => p.Id != session.Host).ThenBy(p => p.Joined).ThenBy(p => p.Id, StringComparer.Ordinal))
            {
                string sentName = player.Properties.TryGetValue(NameProperty, out PlayerProperty property) ? property.Value : "";
                string shownName = CleanName(sentName);
                members.Add(new RoomMember
                {
                    id = player.Id,
                    name = shownName.Length > 0 ? shownName : $"لاعب {members.Count + 1}",
                    isHost = player.Id == session.Host,
                    isLocal = player.Id == session.CurrentPlayer?.Id,
                    avatar = OnlinePlayer.FindMember(player.Id)
                });
            }
            OnMembersChanged?.Invoke();
            if (!IsListComplete && !isReloading) _ = ReloadAsync();
        }

        /// <summary>Whether the list matches the players who are really connected.</summary>
        public bool IsListComplete => members.Count == OnlinePlayer.Spawned.Count && members.TrueForAll(m => m.avatar != null);

        // The package loses a player from its own list when several join at the same moment, and never notices.
        // It is also incomplete for a moment whenever someone comes or goes, so it gets some time first.
        private async Task ReloadAsync()
        {
            isReloading = true;
            ISession current = session;
            try
            {
                await Task.Delay(ReloadDelayMs);
                if (session == current && !IsListComplete) await current.RefreshAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RoomService] Could not reload who is in the room: {e.Message}");
            }
            isReloading = false;
            if (this != null) RefreshMembers();
        }

        public static string CleanName(string input) => CleanText(input, MaxNameLength);

        /// <summary>Drops invisible characters and rich text tags. Used on names and chat from other players.</summary>
        public static string CleanText(string input, int maxLength)
        {
            StringBuilder clean = new StringBuilder();
            foreach (char c in input ?? "")
            {
                if (char.IsControl(c) || c == '<' || c == '>' || char.GetUnicodeCategory(c) == UnicodeCategory.Format) continue;
                clean.Append(c);
            }
            string text = clean.ToString().Trim();
            return text.Length > maxLength ? text.Substring(0, maxLength).Trim() : text;
        }

        /// <summary>Accepts small letters, spaces and Arabic digits.</summary>
        public static string CleanCode(string input)
        {
            StringBuilder clean = new StringBuilder();
            foreach (char c in (input ?? "").ToUpperInvariant())
            {
                if (char.IsDigit(c)) clean.Append((int)char.GetNumericValue(c));
                else if (c >= 'A' && c <= 'Z') clean.Append(c);
            }
            return clean.ToString();
        }

        private static string Describe(Exception error)
        {
            if (error is SessionException sessionError)
            {
                // A code with the wrong length or letters is refused before it is looked up
                bool badCode = sessionError.Message.IndexOf("session code", StringComparison.OrdinalIgnoreCase) >= 0;
                if (badCode || sessionError.Error == SessionError.SessionNotFound) return "ما فيه غرفة بهذا الكود.";
                if (sessionError.Error == SessionError.RateLimitExceeded) return "محاولات كثيرة، انتظر شوي وجرّب.";
                if (sessionError.Message.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0) return "المباراة بدأت. انتظر لين تخلص.";
                if (sessionError.Message.IndexOf("full", StringComparison.OrdinalIgnoreCase) >= 0) return "الغرفة مليانة.";
            }
            if (Application.internetReachability == NetworkReachability.NotReachable) return "ما فيه إنترنت.";
            return "تعذّر الاتصال. تأكد من الكود والإنترنت وجرّب مرة ثانية.";
        }
    }
}
