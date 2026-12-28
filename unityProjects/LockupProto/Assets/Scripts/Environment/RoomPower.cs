using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.Environment
{
    /// <summary>Turns the lamps and screens of one room off when the power is cut, and leaves a dim red lamp on.</summary>
    public class RoomPower : MonoBehaviour
    {
        [SerializeField] private List<Light> lamps = new List<Light>();
        [SerializeField] private List<Renderer> glowing = new List<Renderer>();
        [SerializeField] private Material dark;
        [SerializeField] private Light emergencyLamp;

        private readonly List<Material[]> lit = new List<Material[]>();

        public void Configure(List<Light> roomLamps, List<Renderer> roomGlow, Material darkMaterial, Light emergency)
        {
            lamps = roomLamps;
            glowing = roomGlow;
            dark = darkMaterial;
            emergencyLamp = emergency;
            emergencyLamp.enabled = false;
        }

        private void Start()
        {
            foreach (Renderer r in glowing) lit.Add(r.sharedMaterials);
            GameManager.Instance.OnPowerChanged += Show;
            Show(GameManager.Instance.PowerOnline);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnPowerChanged -= Show;
        }

        private void Show(bool isPowered)
        {
            foreach (Light lamp in lamps) lamp.enabled = isPowered;
            emergencyLamp.enabled = !isPowered;
            for (int i = 0; i < glowing.Count; i++)
                glowing[i].sharedMaterials = isPowered ? lit[i] : lit[i].Select(_ => dark).ToArray();
        }
    }
}
