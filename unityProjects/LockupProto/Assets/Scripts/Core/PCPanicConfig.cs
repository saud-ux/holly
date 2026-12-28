using System;
using System.Collections.Generic;
using UnityEngine;
using PCLockdown.Online;

namespace PCLockdown.Core
{
    public enum PlayerRole
    {
        Technician,
        Impostor
    }

    [Serializable]
    public class PlayerSlotInfo
    {
        public int slotIndex;          // 0..15
        public string displayName;
        public string colorNameAr;
        public Color outfitColor;
        public PlayerRole role;
        public bool isAlive = true;
        public bool isLocalPlayer = false;
        public bool isBotPlaceholder = false;
        public int votesReceived = 0;
        public bool hasVoted = false;
        /// <summary>Which device the player is on. Only set in an online room.</summary>
        public ulong clientId;
    }

    /// <summary>
    /// Holds 16-player match configuration, host impostor count (1..3), voice range (4m-35m),
    /// and player rosters for WHO BROKE IT?.
    /// </summary>
    public static class PCPanicConfig
    {
        public const int MaxPlayers = 16;
        public const string GameTitle = "WHO BROKE IT?";
        /// <summary>Change it with every build that is given out: devices with different versions cannot play together.</summary>
        public const string Version = "v1.5.0";

        public static int HostImpostorCount = 2;      // 1, 2, or 3
        public const float MinVoiceMeters = 4f;
        public const float MaxVoiceMeters = 35f;
        /// <summary>How far voices carry in the rooms this device hosts. In a room, ask GameManager.VoiceMeters.</summary>
        public static float ProximityVoiceMeters = 18f;
        /// <summary>What the crew wears in the rooms this device hosts. In a room, ask GameManager.CrewTheme.</summary>
        public static CrewTheme HostCrewTheme = CrewTheme.Everyday;
        /// <summary>What kind of figures they are in the rooms this device hosts. In a room, ask GameManager.CrewStyle.</summary>
        public static CrewStyle HostCrewStyle = CrewStyle.Rocketbox;
        public static bool UseFirstPersonView = true;
        public static float MouseSensitivity = 2.0f;
        public static float MasterVolume = 0.85f;
        public static int QualityPreset = 2;

        public static readonly (string nameAr, string labelEn, Color color)[] CrewPalette16 = new (string, string, Color)[]
        {
            ("أحمر مرجاني",  "Red",      new Color(0.88f, 0.26f, 0.22f)),
            ("أزرق بحري",    "Blue",     new Color(0.12f, 0.51f, 0.82f)),
            ("أصفر عنبري",   "Yellow",   new Color(0.95f, 0.72f, 0.14f)),
            ("أخضر زمردي",   "Green",    new Color(0.16f, 0.69f, 0.34f)),
            ("برتقالي دافئ", "Orange",   new Color(0.94f, 0.43f, 0.13f)),
            ("بنفسجي ملكي",  "Purple",   new Color(0.56f, 0.28f, 0.82f)),
            ("وردي ناعم",    "Pink",     new Color(0.92f, 0.45f, 0.65f)),
            ("سماوي فاتح",   "Cyan",     new Color(0.15f, 0.78f, 0.85f)),
            ("ليموني",       "Lime",     new Color(0.58f, 0.84f, 0.20f)),
            ("كحلي أنيق",    "Navy",     new Color(0.16f, 0.26f, 0.52f)),
            ("عاجي كريمي",   "Cream",    new Color(0.91f, 0.88f, 0.80f)),
            ("بني قهوة",     "Mocha",    new Color(0.46f, 0.31f, 0.22f)),
            ("رمادي معدني",  "Slate",    new Color(0.44f, 0.50f, 0.56f)),
            ("عنابي",        "Maroon",   new Color(0.58f, 0.14f, 0.22f)),
            ("تركواز",       "Teal",     new Color(0.11f, 0.58f, 0.56f)),
            ("خوخي",         "Peach",    new Color(0.95f, 0.62f, 0.46f)),
        };

        /// <summary>One slot per real player in the room. Roles are not dealt here.</summary>
        public static List<PlayerSlotInfo> BuildOnlineRoster(IReadOnlyList<OnlinePlayer> avatars)
        {
            List<PlayerSlotInfo> list = new List<PlayerSlotInfo>(avatars.Count);
            for (int i = 0; i < avatars.Count; i++)
            {
                OnlinePlayer avatar = avatars[i];
                var c = CrewPalette16[avatar.Character];
                list.Add(new PlayerSlotInfo
                {
                    slotIndex = i,
                    displayName = avatar.DisplayName,
                    colorNameAr = c.nameAr,
                    outfitColor = c.color,
                    role = PlayerRole.Technician,
                    isLocalPlayer = avatar.IsOwner,
                    clientId = avatar.OwnerClientId
                });
            }
            return list;
        }

        public static List<PlayerSlotInfo> BuildDefault16Roster(int impostorCount)
        {
            int clamped = Mathf.Clamp(impostorCount, 1, 3);
            List<PlayerSlotInfo> list = new List<PlayerSlotInfo>(MaxPlayers);
            for (int i = 0; i < MaxPlayers; i++)
            {
                var c = CrewPalette16[i];
                list.Add(new PlayerSlotInfo
                {
                    slotIndex = i,
                    displayName = i == 0 ? "أنت (Host)" : $"لاعب {i + 1}",
                    colorNameAr = c.nameAr,
                    outfitColor = c.color,
                    role = PlayerRole.Technician,
                    isAlive = true,
                    isLocalPlayer = (i == 0),
                    isBotPlaceholder = (i != 0)
                });
            }

            DealRoles(list, clamped);
            return list;
        }

        /// <summary>Makes some of the players impostors at random and the rest technicians.</summary>
        public static void DealRoles(List<PlayerSlotInfo> players, int impostorCount)
        {
            List<PlayerSlotInfo> remaining = new List<PlayerSlotInfo>(players);
            foreach (PlayerSlotInfo player in players) player.role = PlayerRole.Technician;
            for (int n = 0; n < impostorCount && remaining.Count > 0; n++)
            {
                int pick = UnityEngine.Random.Range(0, remaining.Count);
                remaining[pick].role = PlayerRole.Impostor;
                remaining.RemoveAt(pick);
            }
        }

        /// <summary>Impostors must be fewer than technicians, except that two players still get one to try the game.</summary>
        public static int LimitImpostors(int wanted, int playerCount)
        {
            return Mathf.Clamp(wanted, 1, Mathf.Max(1, (playerCount - 1) / 2));
        }

        /// <summary>Spreads the players of an online match out so they don't start inside each other.</summary>
        public static Vector3 MatchSpawnOffset(int slot)
        {
            return new Vector3((slot % 4 - 1.5f) * 1.1f, 0f, -(slot / 4) * 1.1f);
        }
    }
}
