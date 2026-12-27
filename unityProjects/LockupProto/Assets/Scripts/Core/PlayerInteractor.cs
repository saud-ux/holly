using UnityEngine;

namespace PCLockdown.Core
{
    /// <summary>
    /// Handles picking up, holding, dropping, and interacting with PC parts & stations.
    /// Exposes CurrentPrompt for the First-Person / Isometric HUD (e.g. INSTALL GPU [E]).
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] private float interactRange = 3.0f;
        [SerializeField] private LayerMask interactLayer = ~0;
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private KeyCode dropKey = KeyCode.Q;
        [SerializeField] private Transform handAttachPoint;

        [Header("Role Flag")]
        [SerializeField] private bool isSaboteur = false;

        private PCBuilding.PCPartItem heldItem;
        private IInteractable closestInteractable;

        public PCBuilding.PCPartItem HeldItem => heldItem;
        public bool IsHoldingItem => heldItem != null;
        public bool IsSaboteur => isSaboteur || (GameManager.Instance?.LocalPlayer != null && GameManager.Instance.LocalPlayer.role == PlayerRole.Impostor);
        public Transform HandAttachPoint => handAttachPoint != null ? handAttachPoint : transform;
        public string CurrentPrompt => closestInteractable != null ? closestInteractable.GetPrompt() : "";

        private void Update()
        {
            closestInteractable = FindClosest();

            if (Input.GetKeyDown(interactKey))
            {
                closestInteractable?.Interact(this);
            }

            if (Input.GetKeyDown(dropKey) && heldItem != null)
            {
                DropHeldItem();
            }
        }

        private IInteractable FindClosest()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 0.9f, interactRange, interactLayer);
            IInteractable closest = null;
            float bestDist = float.MaxValue;

            foreach (Collider hit in hits)
            {
                IInteractable interactable = hit.GetComponentInParent<IInteractable>();
                if (interactable == null || !interactable.CanInteract(this)) continue;

                float dist = Vector3.Distance(transform.position, hit.transform.position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    closest = interactable;
                }
            }
            return closest;
        }

        public void TryInteract()
        {
            FindClosest()?.Interact(this);
        }

        public bool PickUp(PCBuilding.PCPartItem item)
        {
            if (heldItem != null || item == null) return false;
            heldItem = item;
            item.OnPickedUp(HandAttachPoint);
            if (item.PartType == PCBuilding.PCPartType.Monitor ||
                item.PartType == PCBuilding.PCPartType.Keyboard ||
                item.PartType == PCBuilding.PCPartType.Mouse)
            {
                TaskManager.Instance?.CompleteTask(TaskId.CollectSetupPeripherals);
            }
            else if (item.PartType != PCBuilding.PCPartType.CompletedPC)
            {
                TaskManager.Instance?.SetProgress(TaskId.CollectPCParts, Mathf.Min(1f, (TaskManager.Instance.GetTask(TaskId.CollectPCParts)?.progress ?? 0f) + 0.125f));
            }
            return true;
        }

        public PCBuilding.PCPartItem ReleaseHeldItem()
        {
            PCBuilding.PCPartItem item = heldItem;
            heldItem = null;
            return item;
        }

        public void DropHeldItem()
        {
            if (heldItem == null) return;
            Vector3 dropPos = transform.position + transform.forward * 1.1f + Vector3.up * 0.5f;
            heldItem.OnDropped(dropPos);
            heldItem = null;
        }
    }
}
