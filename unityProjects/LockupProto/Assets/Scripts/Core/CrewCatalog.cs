using UnityEngine;

namespace PCLockdown.Core
{
    /// <summary>What the whole crew wears. The host picks it for the room.</summary>
    public enum CrewTheme : byte { Everyday, Workshop }

    /// <summary>What kind of figures the crew are. The host picks it for the room.</summary>
    public enum CrewStyle : byte { Rocketbox, MakeHuman, Cartoon }

    /// <summary>The figures of every theme, in the order of <see cref="PCPanicConfig.CrewPalette16"/>. Filled by CrewSetup in the Editor.</summary>
    public class CrewCatalog : ScriptableObject
    {
        /// <summary>
        /// Where the lifelike figures are, inside a Resources folder. Their pictures are large, so they are not
        /// listed here: only the sixteen being worn are loaded.
        /// </summary>
        public const string LifelikeFolder = "Crew";

        [SerializeField] private GameObject[] everyday = new GameObject[PCPanicConfig.MaxPlayers];
        [SerializeField] private GameObject[] workshop = new GameObject[PCPanicConfig.MaxPlayers];

        public static string LifelikeName(CrewStyle style, CrewTheme theme, int character)
        {
            return $"{(style == CrewStyle.MakeHuman ? "Human" : "Rocket")}{theme}{character:00}";
        }

        /// <summary>A cartoon figure.</summary>
        public GameObject FigureOf(CrewTheme theme, int character)
        {
            return (theme == CrewTheme.Workshop ? workshop : everyday)[character];
        }

        public void Fill(GameObject[] everydayFigures, GameObject[] workshopFigures)
        {
            everyday = everydayFigures;
            workshop = workshopFigures;
        }
    }
}
