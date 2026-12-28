using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using PCLockdown.Core;
using PCLockdown.PCBuilding;

namespace PCLockdown.Online
{
    /// <summary>
    /// A player's character as the others in the room see it. Its owner moves it along with their own
    /// PlayerController, so their controls never wait for the network. The host says who it is and picks the character.
    /// </summary>
    [RequireComponent(typeof(NetworkTransform))]
    public class OnlinePlayer : NetworkBehaviour
    {
        // Longer steps than this are respawns, which must not be shown as a slide across the map
        private const float TeleportDistance = 3f;

        private static readonly List<OnlinePlayer> spawned = new List<OnlinePlayer>();

        private readonly NetworkVariable<int> character = new NetworkVariable<int>();
        private readonly NetworkVariable<FixedString64Bytes> account = new NetworkVariable<FixedString64Bytes>();
        private readonly NetworkVariable<FixedString64Bytes> displayName = new NetworkVariable<FixedString64Bytes>();

        // Netcode sends this to the owner's device and to nobody else
        private readonly NetworkVariable<PlayerSecret> secret = new NetworkVariable<PlayerSecret>(
            default, NetworkVariableReadPermission.Owner);

        private NetworkTransform networkTransform;

        /// <summary>Everyone in the room in the order they came, so the host is first. The same on every device.</summary>
        public static IReadOnlyList<OnlinePlayer> Spawned => spawned;
        /// <summary>Raised when a player appears or leaves.</summary>
        public static event Action OnPlayersChanged;

        /// <summary>Which of the 16 crew characters this player is.</summary>
        public int Character => character.Value;
        /// <summary>The player's account. It stays the same from one room to the next.</summary>
        public string Account { get; private set; } = "";
        public string DisplayName { get; private set; } = "";
        /// <summary>Only filled in for this device's own player.</summary>
        public PlayerSecret Secret => secret.Value;
        /// <summary>Where the others see what this player holds.</summary>
        public Transform Hand { get; private set; }
        /// <summary>How the others see this player. Owners look out of their own body instead.</summary>
        public CrewBody Body { get; private set; }
        /// <summary>Host only: does things in the match for this player.</summary>
        public PlayerInteractor Interactor { get; private set; }
        /// <summary>This device's own player.</summary>
        public static OnlinePlayer Local => spawned.Find(p => p.IsOwner);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            spawned.Clear();
            OnPlayersChanged = null;
        }

        public static OnlinePlayer FindClient(ulong clientId) => spawned.Find(p => p.OwnerClientId == clientId);

        private void Awake()
        {
            networkTransform = GetComponent<NetworkTransform>();
            Hand = new GameObject("Hand").transform;
            Hand.SetParent(transform, false);
            Hand.localPosition = new Vector3(0f, 1f, 0.45f);
        }

        /// <summary>Host only: gives the player their slot for the match that is starting.</summary>
        public void UseSlot(int slot)
        {
            if (!IsOwner) Interactor.ActForRemotePlayer(slot, Hand);
        }

        public void TellSecret(PlayerSecret value)
        {
            secret.Value = value;
        }

        public override void OnNetworkSpawn()
        {
            spawned.Add(this);
            spawned.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));

            if (IsServer)
            {
                RoomGuest guest = RoomService.Instance.GuestOf(OwnerClientId);
                account.Value = new FixedString64Bytes(guest.account);
                displayName.Value = new FixedString64Bytes(guest.name);
                character.Value = FirstFreeCharacter();
                Interactor = IsOwner ? CrewLineup.Instance.LocalInteractor : gameObject.AddComponent<PlayerInteractor>();
                // Until a match gives them a slot, nobody is behind it
                if (!IsOwner) Interactor.ActForRemotePlayer(int.MaxValue, Hand);
            }
            // The host fills these in before anyone else gets to see the player, and never changes them
            Account = account.Value.ToString();
            DisplayName = RoomService.CleanName(displayName.Value.ToString());
            // Owners already see their own body
            if (!IsOwner && CrewLineup.Instance != null)
            {
                Body = gameObject.AddComponent<CrewBody>();
                Body.Configure(Hand, carryInFront: true);
                CrewLineup.Instance.Dress(Body, Character);
            }
            OnPlayersChanged?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && MatchSync.Instance != null) MatchSync.Instance.HandlePlayerLeft(this);
            // Parts in this player's hand must outlive them
            foreach (PCPartItem part in GetComponentsInChildren<PCPartItem>(true)) part.transform.SetParent(null);
            spawned.Remove(this);
            OnPlayersChanged?.Invoke();
        }

        private int FirstFreeCharacter()
        {
            for (int i = 0; i < PCPanicConfig.MaxPlayers; i++)
            {
                if (!spawned.Exists(p => p != this && p.Character == i)) return i;
            }
            return 0;
        }

        private void LateUpdate()
        {
            if (!IsSpawned || !IsOwner || CrewLineup.Instance == null) return;

            Transform body = CrewLineup.Instance.LocalPlayer.transform;
            if (Vector3.Distance(transform.position, body.position) > TeleportDistance)
                networkTransform.Teleport(body.position, body.rotation, transform.localScale);
            else
                transform.SetPositionAndRotation(body.position, body.rotation);
        }
    }
}
