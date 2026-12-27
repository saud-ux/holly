using UnityEngine;

namespace PCLockdown.PCBuilding
{
    /// <summary>
    /// One specific slot inside a PC workbench (e.g., CPU socket, RAM slot, GPU slot).
    /// </summary>
    public class AssemblySlot : MonoBehaviour
    {
        [SerializeField] private PCPartType requiredType;
        [SerializeField] private Transform snapPoint;

        private PCPartItem installedPart;

        public PCPartType RequiredType => requiredType;
        public PCPartItem InstalledPart => installedPart;
        public bool IsFilled => installedPart != null;
        public bool IsFaulty => installedPart != null && installedPart.IsFaulty;

        public bool TryInstall(PCPartItem part)
        {
            if (IsFilled || part == null || part.PartType != requiredType) return false;
            installedPart = part;
            part.OnInstalled(snapPoint != null ? snapPoint : transform);
            return true;
        }

        public PCPartItem RemovePart()
        {
            if (!IsFilled) return null;
            PCPartItem part = installedPart;
            installedPart = null;
            return part;
        }
    }
}
