using UnityEngine;

namespace PCLockdown.Environment
{
    /// <summary>
    /// Smoothly rotates GPU, AIO cooler, and PC case fans.
    /// </summary>
    public class SpinFan : MonoBehaviour
    {
        [SerializeField] private Vector3 localAxis = Vector3.forward;
        [SerializeField] private float degreesPerSecond = 540f;

        private void Update()
        {
            transform.Rotate(localAxis, degreesPerSecond * Time.deltaTime, Space.Self);
        }

        public void Configure(Vector3 axis, float speed)
        {
            localAxis = axis;
            degreesPerSecond = speed;
        }
    }
}
