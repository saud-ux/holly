using UnityEngine;

namespace PCLockdown.Core
{
    /// <summary>What the whole crew wears. The host picks it for the room.</summary>
    public enum CrewTheme : byte { Everyday, Workshop }

    /// <summary>The figures of every theme, in the order of <see cref="PCPanicConfig.CrewPalette16"/>. Filled by CrewSetup in the Editor.</summary>
    public class CrewCatalog : ScriptableObject
    {
        [SerializeField] private GameObject[] everyday = new GameObject[PCPanicConfig.MaxPlayers];
        [SerializeField] private GameObject[] workshop = new GameObject[PCPanicConfig.MaxPlayers];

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
