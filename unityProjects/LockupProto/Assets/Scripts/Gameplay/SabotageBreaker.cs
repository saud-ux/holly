using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.Gameplay
{
    /// <summary>
    /// Place on the electrical panel in the Server Room or Control Bay.
    /// Saboteurs can cut power; Technicians can restore it.
    /// </summary>
    public class SabotageBreaker : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject onlineLight;
        [SerializeField] private GameObject offlineLight;

        private void Start()
        {
            UpdateLights();
            if (GameManager.Instance != null) GameManager.Instance.OnPowerChanged += HandlePowerChanged;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnPowerChanged -= HandlePowerChanged;
        }

        private void HandlePowerChanged(bool online)
        {
            UpdateLights();
        }

        public string GetPrompt()
        {
            bool online = GameManager.Instance == null || GameManager.Instance.PowerOnline;
            return online ? "[E] Trip Power Breaker" : "[E] Restore Power";
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (GameManager.Instance == null) return false;
            if (GameManager.Instance.PowerOnline) return interactor.IsSaboteur;
            return true;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.SetPowerState(!GameManager.Instance.PowerOnline);
        }

        private void UpdateLights()
        {
            bool online = GameManager.Instance == null || GameManager.Instance.PowerOnline;
            if (onlineLight != null) onlineLight.SetActive(online);
            if (offlineLight != null) offlineLight.SetActive(!online);
        }
    }
}
