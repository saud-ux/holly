using UnityEngine;
using UnityEngine.Events;

namespace PCLockdown.Moderation
{
    /// <summary>
    /// Filters offensive Arabic/English chat messages and applies warnings before
    /// issuing a reversible Player/Account ban (NO hardware ban). Host/Admin can unban anytime.
    /// </summary>
    public class ChatModerationGuard : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ProfanityFilter profanityFilter;
        [SerializeField] private PlayerBanManager banManager;

        [Header("Enforcement Settings")]
        [Tooltip("Number of warnings before a reversible account ban is applied (Host can unban anytime).")]
        [SerializeField] private int strikesBeforeBan = 2;

        [Header("Events")]
        public UnityEvent<string> OnMessageApproved;
        public UnityEvent<string> OnMessageBlocked;

        private int currentStrikes = 0;

        private void Awake()
        {
            if (profanityFilter == null) profanityFilter = GetComponent<ProfanityFilter>();
            if (banManager == null) banManager = GetComponent<PlayerBanManager>();
            if (banManager == null) banManager = PlayerBanManager.Instance;
        }

        public bool ValidateAndSendMessage(string message)
        {
            return ValidateAndSendMessageForPlayer("local_host", "أنت (Host)", message);
        }

        public bool ValidateAndSendMessageForPlayer(string playerId, string playerName, string message)
        {
            if (banManager == null) banManager = PlayerBanManager.Instance;

            if (banManager != null && banManager.IsPlayerBanned(playerId, out PlayerBanRecord rec))
            {
                OnMessageBlocked?.Invoke($"اللاعب {playerName} محظور حالياً (السبب: {rec.reason}). يمكنك فك الحظر من لوحة Admin / Bans.");
                return false;
            }

            if (profanityFilter != null && profanityFilter.ContainsProfanity(message, out _))
            {
                currentStrikes++;
                OnMessageBlocked?.Invoke($"تم حظر الرسالة (تحذير {currentStrikes}/{strikesBeforeBan}).");

                if (currentStrikes >= strikesBeforeBan && banManager != null)
                {
                    banManager.BanPlayer(playerId, playerName, "ألفاظ غير لائقة في الشات", "Auto-Mod");
                    currentStrikes = 0;
                }
                return false;
            }

            OnMessageApproved?.Invoke(message);
            return true;
        }

        public void ResetStrikes()
        {
            currentStrikes = 0;
        }
    }
}
