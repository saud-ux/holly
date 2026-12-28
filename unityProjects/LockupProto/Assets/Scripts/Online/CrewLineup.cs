using System.Collections.Generic;
using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.Online
{
    /// <summary>
    /// The 16 characters standing in the lobby. Offline they are placeholders. In an online room they step
    /// aside and lend their looks and their spots to the real players. Everyone wears the theme of the room.
    /// </summary>
    public class CrewLineup : MonoBehaviour
    {
        [SerializeField] private PlayerController localPlayer;
        [Tooltip("All 16 characters in order. The first one is the local player's own body.")]
        [SerializeField] private List<Transform> crew = new List<Transform>();
        [Tooltip("The figures of every theme.")]
        [SerializeField] private CrewCatalog catalog;

        private readonly List<Pose> spots = new List<Pose>();
        private CrewBody localBody;
        private CrewTheme theme;
        private bool isOnline;
        private bool wasInLobby;
        private int localCharacter;

        public static CrewLineup Instance { get; private set; }
        public PlayerController LocalPlayer => localPlayer;
        public PlayerInteractor LocalInteractor { get; private set; }

        public void Configure(PlayerController player, List<Transform> characters, CrewCatalog figures)
        {
            localPlayer = player;
            crew = characters;
            catalog = figures;
        }

        private void Awake()
        {
            Instance = this;
            LocalInteractor = localPlayer.GetComponent<PlayerInteractor>();
            localBody = localPlayer.GetComponent<CrewBody>();
            foreach (Transform member in crew) spots.Add(new Pose(member.position, member.rotation));
        }

        // Runs after the phase change has moved the player to the shared lobby anchor
        private void LateUpdate()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            localBody.ShowShadowOnly(localPlayer.IsFirstPerson);
            if (gm.CrewTheme != theme)
            {
                theme = gm.CrewTheme;
                DressEveryone();
            }

            if (gm.IsOnline != isOnline)
            {
                isOnline = gm.IsOnline;
                foreach (Transform member in crew)
                {
                    if (member != localPlayer.transform) member.gameObject.SetActive(!isOnline);
                }
                if (!isOnline)
                {
                    BecomeCharacter(0);
                    DressEveryone();
                }
                else localCharacter = -1;
            }
            if (!isOnline) return;

            OnlinePlayer me = OnlinePlayer.Local;
            bool isInLobby = gm.CurrentPhase == GamePhase.Lobby;
            bool cameBack = isInLobby && !wasInLobby;
            wasInLobby = isInLobby;
            if (me != null && me.Character >= 0 && (me.Character != localCharacter || cameBack)) BecomeCharacter(me.Character);
        }

        private void BecomeCharacter(int character)
        {
            localCharacter = character;
            Dress(localBody, character);
            localPlayer.Teleport(spots[character].position, spots[character].rotation);
        }

        private void DressEveryone()
        {
            for (int i = 0; i < crew.Count; i++)
            {
                if (crew[i] == localPlayer.transform) Dress(localBody, Mathf.Max(0, localCharacter));
                else if (crew[i].gameObject.activeSelf) Dress(crew[i].GetComponent<CrewBody>(), i);
            }
            foreach (OnlinePlayer player in OnlinePlayer.Spawned)
            {
                if (player.Body != null) Dress(player.Body, player.Character);
            }
        }

        /// <summary>Gives a body the look of one of the 16 characters, in the theme of the room.</summary>
        public void Dress(CrewBody body, int character)
        {
            body.Wear(catalog.FigureOf(theme, character));
        }
    }
}
