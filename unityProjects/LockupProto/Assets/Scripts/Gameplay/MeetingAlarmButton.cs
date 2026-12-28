using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.Gameplay
{
    /// <summary>
    /// Place in the center of the sunken circular lounge pit outside to trigger meetings/voting.
    /// </summary>
    public class MeetingAlarmButton : MonoBehaviour, IInteractable
    {
        [SerializeField] private float cooldownSeconds = 30f;

        private static bool IsCoolingDown => GameManager.Instance != null && GameManager.Instance.MeetingCooldown > 0f;

        public string GetPrompt()
        {
            return IsCoolingDown ? "Meeting Button Cooling Down" : "[E] Call Emergency Meeting";
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (IsCoolingDown) return false;
            // Votes are not shared between devices yet
            if (GameManager.Instance != null && GameManager.Instance.IsOnline) return false;
            return GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Playing;
        }

        public void Interact(PlayerInteractor interactor)
        {
            GameManager.Instance?.TriggerEmergencyMeeting(cooldownSeconds);
        }
    }
}
