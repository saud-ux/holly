using UnityEngine;

namespace PCLockdown.CameraControl
{
    /// <summary>
    /// Diorama / Isometric camera controller with smooth pan, zoom, and optional target follow.
    /// Leave 'followTarget' empty while building/testing the map, then assign your player later.
    /// </summary>
    public class IsometricCameraController : MonoBehaviour
    {
        [Header("Follow (Optional)")]
        [SerializeField] private Transform followTarget;
        [SerializeField] private Vector3 followOffset = new Vector3(-18f, 18f, -18f);
        [SerializeField] private float followSmoothness = 6f;

        [Header("Free Pan & Zoom")]
        [SerializeField] private float panSpeed = 16f;
        [SerializeField] private float zoomSpeed = 8f;
        [SerializeField] private float minOrthoSize = 6f;
        [SerializeField] private float maxOrthoSize = 26f;

        private Camera cam;

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (followTarget != null)
            {
                Vector3 desired = followTarget.position + followOffset;
                transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * followSmoothness);
            }
            else
            {
                float h = Input.GetAxisRaw("Horizontal");
                float v = Input.GetAxisRaw("Vertical");
                Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
                transform.position += (forward * v + right * h) * (panSpeed * Time.deltaTime);
            }

            if (cam != null && cam.orthographic)
            {
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.001f)
                {
                    cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - scroll * zoomSpeed, minOrthoSize, maxOrthoSize);
                }
            }
        }

        public void SetFollowTarget(Transform target)
        {
            followTarget = target;
        }
    }
}
