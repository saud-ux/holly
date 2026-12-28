using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Services.Authentication;
using UnityEngine;
using PCLockdown.Core;
using PCLockdown.PCBuilding;

namespace PCLockdown.Online
{
    /// <summary>
    /// A player's character as the others in the room see it. Its owner moves it along with their own
    /// PlayerController, so their controls never wait for the network. The host picks which character it is.
    /// </summary>
    [RequireComponent(typeof(NetworkTransform))]
    public class OnlinePlayer : NetworkBehaviour
    {
        // Longer steps than this are respawns, which must not be shown as a slide across the map
        private const float TeleportDistance = 3f;

        private static readonly List<OnlinePlayer> spawned = new List<OnlinePlayer>();

        private readonly NetworkVariable<int> character = new NetworkVariable<int>(-1);
        private readonly NetworkVariable<FixedString64Bytes> playerId = new NetworkVariable<FixedString64Bytes>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Netcode sends this to the owner's device and to nobody else
        private readonly NetworkVariable<PlayerSecret> secret = new NetworkVariable<PlayerSecret>(
            default, NetworkVariableReadPermission.Owner);

        private NetworkTransform networkTransform;

        public static IReadOnlyList<OnlinePlayer> Spawned => spawned;
        /// <summary>Raised when a player appears, leaves, or gets their character.</summary>
        public static event Action OnPlayersChanged;

        /// <summary>Which of the 16 crew characters this player is, or -1 until the host has picked.</summary>
        public int Character => character.Value;
        /// <summary>The player's id in the room, matching RoomMember.id.</summary>
        public string PlayerId { get; private set; } = "";
        /// <summary>Only filled in for this device's own player.</summary>
        public PlayerSecret Secret => secret.Value;
        /// <summary>Where the others see what this player holds.</summary>
        public Transform Hand { get; private set; }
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

        public static OnlinePlayer FindMember(string memberId) => spawned.Find(p => p.PlayerId == memberId);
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
            character.OnValueChanged += HandleCharacterChanged;
            playerId.OnValueChanged += HandleIdChanged;
            PlayerId = playerId.Value.ToString();

            if (IsServer)
            {
                character.Value = FirstFreeCharacter();
                Interactor = IsOwner ? CrewLineup.Instance.LocalInteractor : gameObject.AddComponent<PlayerInteractor>();
                // Until a match gives them a slot, nobody is behind it
                if (!IsOwner) Interactor.ActForRemotePlayer(int.MaxValue, Hand);
            }
            if (IsOwner) playerId.Value = AuthenticationService.Instance.PlayerId;
            ShowCharacter();
        }

        public override void OnNetworkDespawn()
        {
            character.OnValueChanged -= HandleCharacterChanged;
            playerId.OnValueChanged -= HandleIdChanged;
            if (IsServer && MatchSync.Instance != null) MatchSync.Instance.HandlePlayerLeft(this);
            // Parts in this player's hand must outlive them
            foreach (PCPartItem part in GetComponentsInChildren<PCPartItem>(true)) part.transform.SetParent(null);
            spawned.Remove(this);
            OnPlayersChanged?.Invoke();
        }

        private void HandleCharacterChanged(int before, int now) => ShowCharacter();

        private void HandleIdChanged(FixedString64Bytes before, FixedString64Bytes now)
        {
            PlayerId = now.ToString();
            OnPlayersChanged?.Invoke();
        }

        private void ShowCharacter()
        {
            // Owners already see their own body
            if (!IsOwner && Character >= 0 && CrewLineup.Instance != null) CrewLineup.Instance.Dress(transform, Character);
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
