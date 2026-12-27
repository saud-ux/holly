using System.Collections.Generic;
using UnityEngine;

namespace PCLockdown.Environment
{
    /// <summary>
    /// Security Camera cycling rig for Control Bay surveillance over closed rooms & blind corridors.
    /// </summary>
    public class SecurityCameraRig : MonoBehaviour
    {
        public static SecurityCameraRig Instance { get; private set; }

        [SerializeField] private List<Transform> cameraPoints = new List<Transform>();
        [SerializeField] private List<string> cameraLabels = new List<string>();
        [SerializeField] private int currentIndex = 0;

        public IReadOnlyList<string> CameraLabels => cameraLabels;
        public int CurrentIndex => currentIndex;
        public string CurrentLabel => (cameraLabels.Count > 0 && currentIndex >= 0 && currentIndex < cameraLabels.Count) ? cameraLabels[currentIndex] : "—";
        public Transform CurrentPoint => (cameraPoints.Count > 0 && currentIndex >= 0 && currentIndex < cameraPoints.Count) ? cameraPoints[currentIndex] : null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void AddCameraPoint(Transform point, string label)
        {
            cameraPoints.Add(point);
            cameraLabels.Add(label);
        }

        public void NextCamera()
        {
            if (cameraPoints.Count == 0) return;
            currentIndex = (currentIndex + 1) % cameraPoints.Count;
        }

        public void PrevCamera()
        {
            if (cameraPoints.Count == 0) return;
            currentIndex = (currentIndex - 1 + cameraPoints.Count) % cameraPoints.Count;
        }
    }
}
