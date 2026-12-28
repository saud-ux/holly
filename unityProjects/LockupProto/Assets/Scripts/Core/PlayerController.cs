using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.Core
{
    /// <summary>
    /// Playable character controller supporting First-Person POV (PDF Pages 6-7)
    /// AND instant toggle [V] to Isometric Overview Camera.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5.6f;
        [SerializeField] private float sprintSpeed = 8.4f;
        [SerializeField] private float gravity = -18f;

        [Header("First-Person Look")]
        [SerializeField] private Transform eyePoint;
        [SerializeField] private float maxPitch = 78f;

        [Header("Camera References")]
        [SerializeField] private Camera firstPersonCamera;
        [SerializeField] private Camera isometricCamera;

        private CharacterController cc;
        private float pitch = 0f;
        private float verticalVelocity = 0f;
        private bool isFirstPerson = true;
        private Vector3 lastStandingPlace;

        // Below the surface of the sea
        private const float FallHeight = -3f;

        public bool IsFirstPerson => isFirstPerson;
        public Camera ViewCamera => isFirstPerson ? firstPersonCamera : isometricCamera;

        public void Configure(Transform eye, Camera fpCam, Camera isoCam)
        {
            eyePoint = eye;
            firstPersonCamera = fpCam;
            isometricCamera = isoCam;
            ApplyCameraMode();
        }

        private void Awake()
        {
            cc = GetComponent<CharacterController>();
        }

        private void Start()
        {
            ApplyCameraMode();
        }

        private void Update()
        {
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.MainMenu ||
                 GameManager.Instance.CurrentPhase == GamePhase.Meeting ||
                 GameManager.Instance.CurrentPhase == GamePhase.TechWin ||
                 GameManager.Instance.CurrentPhase == GamePhase.SaboteurWin))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            // Without an overview camera, switching would turn off the only camera and freeze the screen
            if (Input.GetKeyDown(KeyCode.V) && isometricCamera != null)
            {
                isFirstPerson = !isFirstPerson;
                PCPanicConfig.UseFirstPersonView = isFirstPerson;
                ApplyCameraMode();
            }

            if (isFirstPerson && Input.GetMouseButton(1))
            {
                float sens = PCPanicConfig.MouseSensitivity;
                float mx = Input.GetAxis("Mouse X") * sens;
                float my = Input.GetAxis("Mouse Y") * sens;
                transform.Rotate(Vector3.up, mx);
                pitch = Mathf.Clamp(pitch - my, -maxPitch, maxPitch);
                if (eyePoint != null) eyePoint.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Playing && GameManager.Instance.IsLocalPlayerEjected)
            {
                // Ejected players can look around but not walk
                h = 0f;
                v = 0f;
            }
            Vector3 moveDir;
            if (isFirstPerson)
            {
                moveDir = (transform.forward * v + transform.right * h).normalized;
            }
            else
            {
                Camera active = isometricCamera != null ? isometricCamera : Camera.main;
                Vector3 fwd = active != null ? Vector3.ProjectOnPlane(active.transform.forward, Vector3.up).normalized : Vector3.forward;
                Vector3 rgt = active != null ? Vector3.ProjectOnPlane(active.transform.right, Vector3.up).normalized : Vector3.right;
                moveDir = (fwd * v + rgt * h).normalized;
                if (moveDir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir), Time.deltaTime * 10f);
            }

            float spd = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : moveSpeed;
            if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = moveDir * spd + Vector3.up * verticalVelocity;
            cc.Move(velocity * Time.deltaTime);

            if (cc.isGrounded) lastStandingPlace = transform.position;
            else if (transform.position.y < FallHeight)
            {
                // The map keeps everybody out of the sea. This is for whoever gets through anyway.
                verticalVelocity = 0f;
                Teleport(lastStandingPlace + Vector3.up * 0.1f, transform.rotation);
            }
        }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            if (cc != null) cc.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            if (cc != null) cc.enabled = true;
        }

        private void ApplyCameraMode()
        {
            if (firstPersonCamera != null) firstPersonCamera.enabled = isFirstPerson;
            if (isometricCamera != null) isometricCamera.enabled = !isFirstPerson;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
