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
        [SerializeField] private KeyCode sabotagePartKey = KeyCode.F;
        [SerializeField] private Transform handAttachPoint;

        [Header("Role Flag")]
        [SerializeField] private bool isSaboteur = false;

        private PCBuilding.PCPartItem heldItem;
        private IInteractable closestInteractable;
        private string blockedReason = "";

        public PCBuilding.PCPartItem HeldItem => heldItem;
        public bool IsHoldingItem => heldItem != null;
        public bool IsSaboteur => isSaboteur || (GameManager.Instance?.LocalPlayer != null && GameManager.Instance.LocalPlayer.role == PlayerRole.Impostor);
        public Transform HandAttachPoint => handAttachPoint != null ? handAttachPoint : transform;
        public string CurrentPrompt
        {
            get
            {
                string prompt = closestInteractable != null ? closestInteractable.GetPrompt() : blockedReason;
                string sabotage = SabotagePrompt;
                if (sabotage.Length == 0) return prompt;
                return string.IsNullOrEmpty(prompt) ? sabotage : $"{prompt}   |   {sabotage}";
            }
        }

        private bool CanSabotageHeldPart => IsSaboteur && heldItem != null && TaskManager.IsBuildPart(heldItem.PartType);

        private string SabotagePrompt
        {
            get
            {
                if (!CanSabotageHeldPart) return "";
                return heldItem.IsFaulty ? "القطعة مخرّبة" : $"[{sabotagePartKey}] خرّب القطعة";
            }
        }

        private void Awake()
        {
            GameManager.OnMatchReset += ForgetHeldItem;
        }

        private void OnDestroy()
        {
            GameManager.OnMatchReset -= ForgetHeldItem;
        }

        // The part puts itself back; only the hand has to be emptied.
        private void ForgetHeldItem()
        {
            heldItem = null;
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && (gm.CurrentPhase != GamePhase.Playing || gm.IsLocalPlayerEjected))
            {
                closestInteractable = null;
                blockedReason = "";
                if (gm.IsLocalPlayerEjected) DropHeldItem();
                return;
            }

            closestInteractable = FindClosest();

            if (Input.GetKeyDown(sabotagePartKey) && CanSabotageHeldPart)
            {
                heldItem.SetFaulty(true);
            }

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
            float bestBlockedDist = float.MaxValue;
            blockedReason = "";

            foreach (Collider hit in hits)
            {
                IInteractable interactable = hit.GetComponentInParent<IInteractable>();
                if (interactable == null) continue;

                float dist = Vector3.Distance(transform.position, hit.transform.position);
                if (!interactable.CanInteract(this))
                {
                    if (dist < bestBlockedDist && interactable is Gameplay.TaskStation station)
                    {
                        bestBlockedDist = dist;
                        blockedReason = station.GetPrompt();
                    }
                    continue;
                }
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
            TaskManager.Instance?.RegisterCollectedPart(item.PartType);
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
