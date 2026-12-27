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
        private float nextAllowedTime = 0f;

        public string GetPrompt()
        {
            return Time.time < nextAllowedTime ? "Meeting Button Cooling Down" : "[E] Call Emergency Meeting";
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (Time.time < nextAllowedTime) return false;
            return GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Playing;
        }

        public void Interact(PlayerInteractor interactor)
        {
            nextAllowedTime = Time.time + cooldownSeconds;
            GameManager.Instance?.TriggerEmergencyMeeting();
        }
    }
}
