using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PCLockdown.Moderation
{
    /// <summary>
    /// Normalizes Arabic & English chat messages (removes diacritics, tatweel, extra spaces, repeated letters)
    /// and checks them against a configurable blocked-words list.
    /// Populate 'blockedWords' in the Inspector or load from a secure server-side list.
    /// </summary>
    public class ProfanityFilter : MonoBehaviour
    {
        [Header("Blocked Words List (Populate in Inspector or Backend)")]
        [SerializeField] private List<string> blockedWords = new List<string>
        {
            "badword_example",
            "كلمة_ممنوعة_تجريبية"
        };

        private static readonly Regex ArabicDiacritics = new Regex(@"[\u0617-\u061A\u064B-\u0652\u0640]", RegexOptions.Compiled);
        private static readonly Regex NonLetters = new Regex(@"[^a-zA-Z0-9\u0621-\u064A\s]", RegexOptions.Compiled);

        public bool ContainsProfanity(string message, out string matchedWord)
        {
            matchedWord = string.Empty;
            if (string.IsNullOrWhiteSpace(message)) return false;

            string normalized = Normalize(message);
            string compact = normalized.Replace(" ", "");

            foreach (string rawWord in blockedWords)
            {
                if (string.IsNullOrWhiteSpace(rawWord)) continue;
                string word = Normalize(rawWord);
                string wordCompact = word.Replace(" ", "");

                if (normalized.Contains(word) || compact.Contains(wordCompact))
                {
                    matchedWord = rawWord;
                    return true;
                }
            }

            return false;
        }

        public void SetBlockedWords(IEnumerable<string> words)
        {
            blockedWords.Clear();
            blockedWords.AddRange(words);
        }

        private string Normalize(string input)
        {
            string s = input.ToLowerInvariant();
            s = ArabicDiacritics.Replace(s, "");
            s = s.Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا')
                 .Replace('ة', 'ه').Replace('ى', 'ي');
            s = NonLetters.Replace(s, " ");
            s = CollapseRepeatedChars(s);
            return s.Trim();
        }

        private string CollapseRepeatedChars(string input)
        {
            if (input.Length == 0) return input;
            StringBuilder sb = new StringBuilder(input.Length);
            char prev = input[0];
            sb.Append(prev);

            for (int i = 1; i < input.Length; i++)
            {
                char c = input[i];
                if (c != prev || char.IsWhiteSpace(c))
                {
                    sb.Append(c);
                    prev = c;
                }
            }
            return sb.ToString();
        }
    }
}
