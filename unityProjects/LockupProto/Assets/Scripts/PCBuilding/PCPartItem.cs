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

        private Rigidbody rb;
        private Collider col;
        private bool isHeld = false;
        private bool isInstalled = false;

        public PCPartData Data => partData;
        public PCPartType PartType => partData != null ? partData.partType : PCPartType.Case;
        public bool IsFaulty => isFaulty;
        public bool IsHeld => isHeld;
        public bool IsInstalled => isInstalled;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            if (partData != null && partData.isFaultyByDefault)
            {
                isFaulty = true;
            }
        }

        public string GetPrompt()
        {
            string label = partData != null ? partData.displayName : PartType.ToString();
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
                rb.isKinematic = true;
                rb.linearVelocity = Vector3.zero;
            }
            if (col != null) col.enabled = false;

            transform.SetParent(hand);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void OnDropped(Vector3 worldPosition)
        {
            isHeld = false;
            isInstalled = false;
            transform.SetParent(null);
            transform.position = worldPosition;

            if (col != null) col.enabled = true;
            if (rb != null) rb.isKinematic = false;
        }

        public void OnInstalled(Transform slotTransform)
        {
            isHeld = false;
            isInstalled = true;
            transform.SetParent(slotTransform);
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
