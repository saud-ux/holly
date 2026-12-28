using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.Online
{
    public enum RoomState { Offline, Connecting, InRoom, Leaving }

    /// <summary>What a device tells the host about its player when it asks to come in.</summary>
    [Serializable]
    public class RoomGuest
    {
        public string account;
        public string name;
        public int fingerprint;
    }

    /// <summary>
    /// Creates, joins and leaves online rooms by code. Only the host lets players in, and OnlinePlayer.Spawned is who
    /// is there. A room lives as long as its host: when the host goes, everyone returns to the menu.
    /// </summary>
    /// <remarks>
    /// Unity's ready-made rooms (sessions) are not used on purpose. They remove players by their place in a list that
    /// is ordered differently on each device, so when one player left, another one was thrown out too.
    /// </remarks>
    public class RoomService : MonoBehaviour
    {
        public const int MaxNameLength = 16;
        private const string SavedNameKey = "WhoBrokeIt.PlayerName";
        private const float JoinTimeoutSeconds = 20f;
        private const int MaxAccountBytes = 60;
        // Lets a few more connect than fit in the room, so the host can tell them why they may not come in
        private const int SpareConnections = 4;

        private const string RefusedVersion = "version";
        private const string RefusedLocked = "locked";
        private const string RefusedFull = "full";
        private const string RefusedTwice = "twice";

        private class RefusedException : Exception
        {
            public RefusedException(string reason) : base(reason) { }
        }

        public static RoomService Instance { get; private set; }

        // Host: everyone who was let in, by client id
        private readonly Dictionary<ulong, RoomGuest> guests = new Dictionary<ulong, RoomGuest>();
        private bool runInBackgroundBefore;

        public RoomState State { get; private set; } = RoomState.Offline;
        public bool IsHost => NetworkManager.Singleton.IsHost;
        public string Code { get; private set; } = "";
        /// <summary>Host only: keeps new players out while a match runs.</summary>
        public bool IsLocked { get; set; }
        /// <summary>Why the last attempt to create or join failed, in words for the player.</summary>
        public string LastError { get; private set; } = "";
        public static string SavedName => PlayerPrefs.GetString(SavedNameKey, "");

        public event Action OnRoomEntered;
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
            if (State == RoomState.InRoom) Detach();
        }

        public Task CreateRoomAsync(string playerName)
        {
            return EnterAsync(playerName, OpenAsync);
        }

        public Task JoinRoomAsync(string code, string playerName)
        {
            string cleanCode = CleanCode(code);
            if (cleanCode.Length == 0)
            {
                LastError = "اكتب كود الغرفة (حروف إنجليزية وأرقام).";
                return Task.CompletedTask;
            }
            return EnterAsync(playerName, network => ConnectAsync(network, cleanCode));
        }

        public Task LeaveRoomAsync()
        {
            return CloseAsync("");
        }

        private async Task EnterAsync(string playerName, Func<NetworkManager, Task> open)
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

            NetworkManager network = NetworkManager.Singleton;
            try
            {
                await SignInAsync();
                network.NetworkConfig.ConnectionApproval = true;
                network.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new RoomGuest
                {
                    account = AuthenticationService.Instance.PlayerId,
                    name = cleanName,
                    fingerprint = GameManager.Instance.World.Fingerprint
                }));
                await open(network);
                await WaitUntilInsideAsync(network);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RoomService] Could not enter the room: {e}");
                LastError = Describe(e);
                await StopAsync(network);
                State = RoomState.Offline;
                return;
            }

            Attach();
            State = RoomState.InRoom;
            OnRoomEntered?.Invoke();
        }

        private static async Task SignInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private async Task OpenAsync(NetworkManager network)
        {
            Allocation relay = await RelayService.Instance.CreateAllocationAsync(PCPanicConfig.MaxPlayers - 1 + SpareConnections);
            Code = await RelayService.Instance.GetJoinCodeAsync(relay.AllocationId);
            network.GetComponent<UnityTransport>().SetRelayServerData(relay.ToRelayServerData(RelayProtocol.DTLS));
            guests.Clear();
            IsLocked = false;
            network.ConnectionApprovalCallback = LetIn;
            if (!network.StartHost()) throw new InvalidOperationException("The network did not start.");
        }

        private async Task ConnectAsync(NetworkManager network, string code)
        {
            JoinAllocation relay = await RelayService.Instance.JoinAllocationAsync(code);
            Code = code;
            network.GetComponent<UnityTransport>().SetRelayServerData(relay.ToRelayServerData(RelayProtocol.DTLS));
            if (!network.StartClient()) throw new InvalidOperationException("The network did not start.");
        }

        // The others' characters arrive together with this device's own one, so nobody is missing afterwards
        private async Task WaitUntilInsideAsync(NetworkManager network)
        {
            float deadline = Time.realtimeSinceStartup + JoinTimeoutSeconds;
            while (!network.IsConnectedClient || OnlinePlayer.Local == null)
            {
                if (!network.IsListening) throw new RefusedException(network.DisconnectReason);
                if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("The host did not answer.");
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
        }

        /// <summary>Host only: who is behind a connection that was let in.</summary>
        public RoomGuest GuestOf(ulong clientId) => guests[clientId];

        private void LetIn(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            RoomGuest guest = ReadGuest(request.Payload);
            string refusal = RefusalFor(guest);
            if (refusal.Length > 0)
            {
                response.Reason = refusal;
                return;
            }
            guests[request.ClientNetworkId] = guest;
            response.Approved = true;
            response.CreatePlayerObject = true;
        }

        private static RoomGuest ReadGuest(byte[] payload)
        {
            try
            {
                RoomGuest guest = JsonUtility.FromJson<RoomGuest>(Encoding.UTF8.GetString(payload));
                guest.name = CleanName(guest.name);
                if (guest.name.Length == 0) guest.name = "لاعب";
                bool isAccount = !string.IsNullOrEmpty(guest.account) && Encoding.UTF8.GetByteCount(guest.account) <= MaxAccountBytes;
                return isAccount ? guest : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private string RefusalFor(RoomGuest guest)
        {
            NetworkManager network = NetworkManager.Singleton;
            // Whoever has left since gave up their place
            foreach (ulong client in guests.Keys.ToList())
            {
                if (!network.ConnectedClients.ContainsKey(client) && !network.PendingClients.ContainsKey(client)) guests.Remove(client);
            }

            if (guest == null || guest.fingerprint != GameManager.Instance.World.Fingerprint) return RefusedVersion;
            if (IsLocked) return RefusedLocked;
            if (guests.Count >= PCPanicConfig.MaxPlayers) return RefusedFull;
            // Chat bans and voices go by account, so each one can only be here once
            if (guests.Values.Any(g => g.account == guest.account)) return RefusedTwice;
            return "";
        }

        private void Attach()
        {
            NetworkManager.Singleton.OnClientStopped += HandleNetworkStopped;
            // An unfocused window must keep answering, or the player is dropped
            runInBackgroundBefore = Application.runInBackground;
            Application.runInBackground = true;
        }

        private void Detach()
        {
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnClientStopped -= HandleNetworkStopped;
            Application.runInBackground = runInBackgroundBefore;
        }

        private void HandleNetworkStopped(bool wasHost)
        {
            // A lost connection and a closed room look the same from here
            _ = CloseAsync(wasHost ? "انقطع اتصالك، وانتهت الغرفة." : "الهوست قفل الغرفة أو انقطع الاتصال.");
        }

        private async Task CloseAsync(string message)
        {
            if (State != RoomState.InRoom) return;

            State = RoomState.Leaving;
            Detach();
            OnRoomClosed?.Invoke(message);
            await StopAsync(NetworkManager.Singleton);
            State = RoomState.Offline;
        }

        private static async Task StopAsync(NetworkManager network)
        {
            if (network == null) return;
            network.Shutdown();
            while (network != null && (network.IsListening || network.ShutdownInProgress)) await Awaitable.NextFrameAsync();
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
            if (error is RefusedException)
            {
                switch (error.Message)
                {
                    case RefusedVersion: return "نسخة اللعبة عندك تختلف عن نسخة الهوست.";
                    case RefusedLocked: return "المباراة بدأت. انتظر لين تخلص.";
                    case RefusedFull: return "الغرفة مليانة.";
                    case RefusedTwice: return "أنت موجود في الغرفة من قبل. انتظر نص دقيقة وجرّب.";
                    // Very different versions cannot even talk to each other
                    default: return "ما قدرت تدخل الغرفة. تأكد إن نسختكم من اللعبة نفسها وجرّب مرة ثانية.";
                }
            }
            if (error is RelayServiceException relayError)
            {
                switch (relayError.Reason)
                {
                    case RelayExceptionReason.JoinCodeNotFound:
                    case RelayExceptionReason.InvalidRequest:
                    case RelayExceptionReason.InvalidArgument: return "ما فيه غرفة بهذا الكود.";
                    case RelayExceptionReason.RateLimited: return "محاولات كثيرة، انتظر شوي وجرّب.";
                }
            }
            if (Application.internetReachability == NetworkReachability.NotReachable) return "ما فيه إنترنت.";
            return "تعذّر الاتصال. تأكد من الكود والإنترنت وجرّب مرة ثانية.";
        }
    }
}
