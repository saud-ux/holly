using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Services.Authentication;
using UnityEngine;
using PCLockdown.Core;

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

        private NetworkTransform networkTransform;

        public static IReadOnlyList<OnlinePlayer> Spawned => spawned;
        /// <summary>Raised when a player appears, leaves, or gets their character.</summary>
        public static event Action OnPlayersChanged;

        /// <summary>Which of the 16 crew characters this player is, or -1 until the host has picked.</summary>
        public int Character => character.Value;
        /// <summary>The player's id in the room, matching RoomMember.id.</summary>
        public string PlayerId => playerId.Value.ToString();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            spawned.Clear();
            OnPlayersChanged = null;
        }

        /// <summary>Returns the character of a room member, or -1 while it is unknown.</summary>
        public static int FindCharacter(string memberId)
        {
            OnlinePlayer player = spawned.Find(p => p.PlayerId == memberId);
            return player != null ? player.Character : -1;
        }

        private void Awake()
        {
            networkTransform = GetComponent<NetworkTransform>();
        }

        public override void OnNetworkSpawn()
        {
            spawned.Add(this);
            character.OnValueChanged += HandleCharacterChanged;
            playerId.OnValueChanged += HandleIdChanged;

            if (IsServer) character.Value = FirstFreeCharacter();
            if (IsOwner) playerId.Value = AuthenticationService.Instance.PlayerId;
            ShowCharacter();
        }

        public override void OnNetworkDespawn()
        {
            character.OnValueChanged -= HandleCharacterChanged;
            playerId.OnValueChanged -= HandleIdChanged;
            spawned.Remove(this);
            OnPlayersChanged?.Invoke();
        }

        private void HandleCharacterChanged(int before, int now) => ShowCharacter();
        private void HandleIdChanged(FixedString64Bytes before, FixedString64Bytes now) => OnPlayersChanged?.Invoke();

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
