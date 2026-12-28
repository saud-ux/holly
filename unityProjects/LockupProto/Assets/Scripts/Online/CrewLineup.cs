using System.Collections.Generic;
using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.Online
{
    /// <summary>
    /// The 16 characters standing in the lobby. Offline they are placeholders. In an online room they step
    /// aside and lend their looks and their spots to the real players.
    /// </summary>
    public class CrewLineup : MonoBehaviour
    {
        private const string LookName = "OnlineLook";

        [SerializeField] private PlayerController localPlayer;
        [Tooltip("All 16 characters in order. The first one is the local player's own body.")]
        [SerializeField] private List<Transform> crew = new List<Transform>();

        private readonly List<List<GameObject>> bodyParts = new List<List<GameObject>>();
        private readonly List<Pose> spots = new List<Pose>();
        private bool isOnline;
        private bool wasInLobby;
        private int localCharacter = -1;

        public static CrewLineup Instance { get; private set; }
        public PlayerController LocalPlayer => localPlayer;
        public PlayerInteractor LocalInteractor { get; private set; }

        public void Configure(PlayerController player, List<Transform> characters)
        {
            localPlayer = player;
            crew = characters;
        }

        private void Awake()
        {
            Instance = this;
            LocalInteractor = localPlayer.GetComponent<PlayerInteractor>();
            foreach (Transform member in crew)
            {
                List<GameObject> parts = new List<GameObject>();
                foreach (Transform child in member)
                {
                    if (child.GetComponent<MeshRenderer>() != null) parts.Add(child.gameObject);
                }
                bodyParts.Add(parts);
                spots.Add(new Pose(member.position, member.rotation));
            }
        }

        // Runs after the phase change has moved the player to the shared lobby anchor
        private void LateUpdate()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            if (gm.IsOnline != isOnline)
            {
                isOnline = gm.IsOnline;
                foreach (Transform member in crew)
                {
                    if (member != localPlayer.transform) member.gameObject.SetActive(!isOnline);
                }
                if (!isOnline) BecomeCharacter(0);
                localCharacter = -1;
            }
            if (!isOnline) return;

            OnlinePlayer me = OnlinePlayer.Local;
            bool isInLobby = gm.CurrentPhase == GamePhase.Lobby;
            bool cameBack = isInLobby && !wasInLobby;
            wasInLobby = isInLobby;
            if (me != null && me.Character >= 0 && (me.Character != localCharacter || cameBack))
            {
                localCharacter = me.Character;
                BecomeCharacter(localCharacter);
            }
        }

        private void BecomeCharacter(int character)
        {
            bool ownLook = character == 0;
            foreach (GameObject part in bodyParts[0]) part.SetActive(ownLook);
            if (ownLook) Undress(localPlayer.transform);
            else Dress(localPlayer.transform, character);
            localPlayer.Teleport(spots[character].position, spots[character].rotation);
        }

        /// <summary>Gives the target the body of one of the 16 characters.</summary>
        public void Dress(Transform target, int character)
        {
            Undress(target);
            Transform look = new GameObject(LookName).transform;
            look.SetParent(target, false);
            foreach (GameObject part in bodyParts[character]) Instantiate(part, look).SetActive(true);
        }

        private static void Undress(Transform target)
        {
            Transform look = target.Find(LookName);
            if (look == null) return;
            // Destroy waits for the end of the frame, so free the name now
            look.name = "OldLook";
            look.gameObject.SetActive(false);
            Destroy(look.gameObject);
        }
    }
}
