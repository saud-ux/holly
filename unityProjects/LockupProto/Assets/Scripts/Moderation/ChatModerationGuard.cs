using System.Collections.Generic;
using UnityEngine;

namespace PCLockdown.Moderation
{
    /// <summary>
    /// Checks chat messages for blocked Arabic/English words. Each account gets its own warnings and is then
    /// banned from the chat (NO hardware ban). The host can unban it anytime. Online, this runs on the host.
    /// </summary>
    public class ChatModerationGuard : MonoBehaviour
    {
        public static ChatModerationGuard Instance { get; private set; }

        [Header("References")]
        [SerializeField] private ProfanityFilter profanityFilter;
        [SerializeField] private PlayerBanManager banManager;

        [Header("Enforcement Settings")]
        [Tooltip("The warning that also bans the account from the chat (Host can unban anytime).")]
        [SerializeField] private int strikesBeforeBan = 2;

        private readonly Dictionary<string, int> strikes = new Dictionary<string, int>();

        private void Awake()
        {
            Instance = this;
            if (profanityFilter == null) profanityFilter = GetComponent<ProfanityFilter>();
            if (banManager == null) banManager = GetComponent<PlayerBanManager>();
        }

        /// <summary>When the message may not be shown, refusal says why in words for its writer.</summary>
        public bool IsAllowed(string accountId, string playerName, string message, out string refusal)
        {
            refusal = "";
            if (banManager.IsPlayerBanned(accountId, out _))
            {
                refusal = "أنت محظور من الشات. الهوست يقدر يفك الحظر.";
                return false;
            }
            if (!profanityFilter.ContainsProfanity(message, out _)) return true;

            strikes.TryGetValue(accountId, out int count);
            count++;
            if (count < strikesBeforeBan)
            {
                strikes[accountId] = count;
                refusal = $"الرسالة فيها كلمة ممنوعة. تحذير {count} من {strikesBeforeBan}.";
                return false;
            }
            strikes.Remove(accountId);
            banManager.BanPlayer(accountId, playerName, "ألفاظ غير لائقة في الشات", "Auto-Mod");
            refusal = "الرسالة فيها كلمة ممنوعة، وانحظرت من الشات.";
            return false;
        }
    }
}
