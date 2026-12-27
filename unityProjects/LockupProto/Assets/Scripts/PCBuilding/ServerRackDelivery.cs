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
            hasDeliveredPC = false;
            if (onlineIndicatorLight != null) onlineIndicatorLight.SetActive(false);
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
            Destroy(pc.gameObject);

            if (faulty)
            {
                if (faultSmokeVfx != null) faultSmokeVfx.Play();
                if (bench != null) bench.RestartBuild();
            }
            else
            {
                hasDeliveredPC = true;
                if (onlineIndicatorLight != null) onlineIndicatorLight.SetActive(true);
            }

            GameManager.Instance?.RegisterDeliveredPC(faulty);
        }
    }
}
