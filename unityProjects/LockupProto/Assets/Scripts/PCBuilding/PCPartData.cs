using UnityEngine;

namespace PCLockdown.PCBuilding
{
    [CreateAssetMenu(fileName = "NewPCPart", menuName = "PC Lockdown/PC Part Data")]
    public class PCPartData : ScriptableObject
    {
        public PCPartType partType;
        public string displayName;
        public bool isFaultyByDefault = false;
        public Sprite icon;
        public GameObject visualPrefab;
    }
}
