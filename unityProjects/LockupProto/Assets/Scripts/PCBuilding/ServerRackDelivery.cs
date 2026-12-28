using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.PCBuilding
{
    /// <summary>
    /// Place on server racks in the Server Room. Players deliver CompletedPC units here.
    /// </summary>
    public class ServerRackDelivery : MonoBehaviour, IInteractable
    {
        [SerializeField] private ParticleSystem faultSmokeVfx;
        [SerializeField] private GameObject onlineIndicatorLight;

        private bool hasDeliveredPC = false;

        public bool HasDeliveredPC => hasDeliveredPC;

        private void Awake()
        {
            GameManager.OnMatchReset += ResetRack;
        }

        private void OnDestroy()
        {
            GameManager.OnMatchReset -= ResetRack;
        }

        private void ResetRack()
        {
            ShowDelivered(false);
        }

        public void ShowDelivered(bool delivered)
        {
            hasDeliveredPC = delivered;
            if (onlineIndicatorLight != null) onlineIndicatorLight.SetActive(delivered);
        }

        public string GetPrompt()
        {
            if (hasDeliveredPC) return "Server Slot Occupied";
            if (GameManager.Instance != null && !GameManager.Instance.PowerOnline)
                return "Power Offline — Fix Breaker First";
            return "[E] Install Completed PC";
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (hasDeliveredPC) return false;
            if (GameManager.Instance != null && !GameManager.Instance.PowerOnline) return false;
            return interactor.IsHoldingItem && interactor.HeldItem.PartType == PCPartType.CompletedPC;
        }

        public void Interact(PlayerInteractor interactor)
        {
            PCPartItem pc = interactor.ReleaseHeldItem();
            if (pc == null) return;

            bool faulty = pc.IsFaulty;
            PCWorkbench bench = pc.SourceBench;
            bench.RemoveCompletedPC();

            if (faulty)
            {
                if (faultSmokeVfx != null) faultSmokeVfx.Play();
                bench.RestartBuild();
            }
            else
            {
                ShowDelivered(true);
            }

            GameManager.Instance?.RegisterDeliveredPC(faulty);
        }
    }
}
