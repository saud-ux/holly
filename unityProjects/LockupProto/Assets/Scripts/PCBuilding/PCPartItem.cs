using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.PCBuilding
{
    /// <summary>
    /// Represents a physical PC part (or a CompletedPC crate) lying in the world or held by a player.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PCPartItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private PCPartData partData;
        [SerializeField] private bool isFaulty = false;

        // Held items sit low and to the right, shrunk to fit, so they don't cover the first-person view
        private static readonly Vector3 HeldOffset = new Vector3(0.30f, 0.12f, 0.35f);
        private const float MaxHeldSize = 0.28f;

        private Rigidbody rb;
        private Collider col;
        private bool isHeld = false;
        private bool isInstalled = false;
        private bool isCompletedPC = false;

        // Starting state, restored when a match starts
        private Transform homeParent;
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private Vector3 homeScale;
        private float homeSize;
        private bool homeKinematic;
        private bool homeFaulty;

        public PCPartData Data => partData;
        public PCPartType PartType => isCompletedPC ? PCPartType.CompletedPC : partData != null ? partData.partType : PCPartType.Case;
        public bool IsFaulty => isFaulty;
        public bool IsHeld => isHeld;
        public bool IsInstalled => isInstalled;
        /// <summary>Bench that produced this PC (completed PCs only).</summary>
        public PCWorkbench SourceBench { get; private set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            if (partData != null && partData.isFaultyByDefault)
            {
                isFaulty = true;
            }

            homeParent = transform.parent;
            homePosition = transform.position;
            homeRotation = transform.rotation;
            homeScale = transform.localScale;
            homeSize = MeasureLargestSide();
            homeKinematic = rb != null && rb.isKinematic;
            homeFaulty = isFaulty;
            GameManager.OnMatchReset += ResetToStart;
        }

        private void OnDestroy()
        {
            GameManager.OnMatchReset -= ResetToStart;
        }

        private float MeasureLargestSide()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return 0f;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
            return Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        }

        /// <summary>Puts the part back where the scene placed it, repaired and free. Completed PCs are removed.</summary>
        public void ResetToStart()
        {
            if (isCompletedPC)
            {
                Destroy(gameObject);
                return;
            }

            isHeld = false;
            isInstalled = false;
            isFaulty = homeFaulty;
            transform.SetParent(homeParent);
            transform.SetPositionAndRotation(homePosition, homeRotation);
            transform.localScale = homeScale;
            gameObject.SetActive(true);
            if (col != null) col.enabled = true;
            if (rb != null)
            {
                rb.isKinematic = homeKinematic;
                if (!homeKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }
        }

        /// <summary>Turns this object into a finished PC that rests in place until someone picks it up.</summary>
        public void MakeCompletedPC(PCWorkbench bench, bool faulty)
        {
            isCompletedPC = true;
            SourceBench = bench;
            isFaulty = faulty;
            isHeld = false;
            isInstalled = false;
            if (col != null) col.enabled = true;
            if (rb != null) rb.isKinematic = true;
        }

        public string GetPrompt()
        {
            string label = isCompletedPC ? "Completed PC" : partData != null ? partData.displayName : PartType.ToString();
            return $"[E] Pick up {label}";
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return !isHeld && !isInstalled && !interactor.IsHoldingItem;
        }

        public void Interact(PlayerInteractor interactor)
        {
            interactor.PickUp(this);
        }

        public void OnPickedUp(Transform hand)
        {
            isHeld = true;
            if (rb != null)
            {
                // Unity rejects a velocity change once the body is kinematic
                if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
            if (col != null) col.enabled = false;

            transform.SetParent(hand);
            transform.localPosition = HeldOffset;
            transform.localRotation = Quaternion.identity;
            transform.localScale = homeSize > MaxHeldSize ? homeScale * (MaxHeldSize / homeSize) : homeScale;
        }

        public void OnDropped(Vector3 worldPosition)
        {
            isHeld = false;
            isInstalled = false;
            transform.SetParent(null);
            transform.localScale = homeScale;
            transform.position = worldPosition;

            if (col != null) col.enabled = true;
            if (rb != null) rb.isKinematic = false;
        }

        /// <summary>Shows the part where the host has it. The host alone simulates its fall.</summary>
        public void ShowAt(Vector3 position, Quaternion rotation)
        {
            isHeld = false;
            isInstalled = false;
            gameObject.SetActive(true);
            transform.SetParent(null);
            transform.localScale = homeScale;
            transform.SetPositionAndRotation(position, rotation);
            if (col != null) col.enabled = true;
            if (rb != null) rb.isKinematic = true;
        }

        public void OnInstalled(Transform slotTransform)
        {
            isHeld = false;
            isInstalled = true;
            transform.SetParent(slotTransform);
            transform.localScale = homeScale;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            if (rb != null) rb.isKinematic = true;
            if (col != null) col.enabled = false;
        }

        public void SetFaulty(bool faulty)
        {
            isFaulty = faulty;
        }
    }
}
