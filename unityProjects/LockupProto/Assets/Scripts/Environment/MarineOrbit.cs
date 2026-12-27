using UnityEngine;

namespace PCLockdown.Environment
{
    /// <summary>
    /// Smoothly moves the shark (or fish/dolphins) in a gentle circular orbit around the ocean platform.
    /// </summary>
    public class MarineOrbit : MonoBehaviour
    {
        [SerializeField] private Transform orbitCenter;
        [SerializeField] private float radius = 18f;
        [SerializeField] private float orbitSpeed = 0.25f;
        [SerializeField] private float bobAmplitude = 0.35f;
        [SerializeField] private float bobFrequency = 1.4f;
        [SerializeField] private float startAngleDeg = 0f;

        private float angle;
        private float baseY;

        private void Start()
        {
            angle = startAngleDeg * Mathf.Deg2Rad;
            baseY = transform.position.y;
        }

        private void Update()
        {
            Vector3 center = orbitCenter != null ? orbitCenter.position : Vector3.zero;
            angle += orbitSpeed * Time.deltaTime;

            float x = center.x + Mathf.Cos(angle) * radius;
            float z = center.z + Mathf.Sin(angle) * radius;
            float y = baseY + Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;

            Vector3 nextPos = new Vector3(x, y, z);
            Vector3 moveDir = nextPos - transform.position;
            transform.position = nextPos;

            if (moveDir.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(moveDir.normalized, Vector3.up);
            }
        }
    }
}
