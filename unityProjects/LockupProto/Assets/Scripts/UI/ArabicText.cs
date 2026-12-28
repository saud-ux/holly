using System.Collections.Generic;
using System.Text;

namespace PCLockdown.UI
{
    /// <summary>
    /// Turns Arabic into the letter shapes and the order it has on screen, for text drawing that knows neither.
    /// </summary>
    public static class ArabicText
    {
        private const char Lam = 'ل';
        private const char Stretch = 'ـ';
        // Unicode lists the shapes of these letters in this order: alone, end, start, middle
        private const string Letters = "ءآأؤإئابةتثجحخدذرزسشصضطظعغفقكلمنهوىي";
        private const string NeverJoinNext = "ءآأؤإاةدذرزوى";
        private const char FirstShape = '\uFE80';
        // Lam and alef are drawn as one letter. Its shapes come in pairs, in the order of these alefs.
        private const string Alefs = "آأإا";
        private const char FirstLamAlef = '\uFEF5';

        private static readonly Dictionary<char, char> shapes = new Dictionary<char, char>
        {
            // Letters of neighbouring languages that turn up in names
            { 'پ', '\uFB56' }, { 'ڤ', '\uFB6A' }, { 'چ', '\uFB7A' }, { 'گ', '\uFB92' }
        };

        static ArabicText()
        {
            char shape = FirstShape;
            foreach (char letter in Letters)
            {
                shapes[letter] = shape;
                shape += (char)(letter == 'ء' ? 1 : NeverJoinNext.IndexOf(letter) >= 0 ? 2 : 4);
            }
        }

        public static bool Contains(string text)
        {
            foreach (char c in text)
            {
                if (IsArabic(c)) return true;
            }
            return false;
        }

        /// <summary>Works on one line at a time: a long text has to be split before, or its lines come out in the wrong order.</summary>
        public static string ForDisplay(string line) => Order(Connect(line));

        /// <summary>Gives each letter the shape it has next to its neighbours.</summary>
        public static string Connect(string text)
        {
            StringBuilder result = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char letter = text[i];
                if (!shapes.TryGetValue(letter, out char shape))
                {
                    result.Append(letter);
                    continue;
                }

                int next = Neighbour(text, i, 1);
                char after = next < text.Length ? text[next] : ' ';
                int previous = Neighbour(text, i, -1);
                bool joinsPrevious = previous >= 0 && JoinsNext(text[previous]) && JoinsPrevious(letter);

                int alef = letter == Lam ? Alefs.IndexOf(after) : -1;
                if (alef >= 0)
                {
                    result.Append((char)(FirstLamAlef + alef * 2 + (joinsPrevious ? 1 : 0)));
                    result.Append(text, i + 1, next - i - 1);
                    i = next;
                    continue;
                }
                bool joinsNext = JoinsNext(letter) && JoinsPrevious(after);
                result.Append((char)(shape + (joinsNext ? 2 : 0) + (joinsPrevious ? 1 : 0)));
            }
            return result.ToString();
        }

        private static int Neighbour(string text, int index, int step)
        {
            do index += step; while (index >= 0 && index < text.Length && IsMark(text[index]));
            return index;
        }

        private static bool JoinsNext(char c) => c == Stretch || (shapes.ContainsKey(c) && NeverJoinNext.IndexOf(c) < 0);
        private static bool JoinsPrevious(char c) => c == Stretch || (shapes.ContainsKey(c) && c != 'ء');
        private static bool IsMark(char c) => (c >= '\u064B' && c <= '\u065F') || c == '\u0670';
        private static bool IsArabic(char c) =>
            !char.IsDigit(c) && ((c >= '\u0600' && c <= '\u06FF') || (c >= '\uFB50' && c <= '\uFDFF') || (c >= '\uFE70' && c <= '\uFEFC'));

        // A short version of Unicode's rules for mixed directions. Levels: 0 is Latin text, 1 is Arabic, and
        // 2 is Latin or a number inside Arabic. Everything above a level is turned around once for that level.
        private static string Order(string line)
        {
            int[] levels = Levels(line);
            List<string> pieces = new List<string>();
            List<int> pieceLevels = new List<int>();
            for (int i = 0; i < line.Length; i++)
            {
                // Marks stay with the letter they sit on
                if (IsMark(line[i]) && pieces.Count > 0)
                {
                    pieces[pieces.Count - 1] += line[i];
                    continue;
                }
                pieces.Add((levels[i] == 1 ? Mirror(line[i]) : line[i]).ToString());
                pieceLevels.Add(levels[i]);
            }

            for (int level = 2; level >= 1; level--)
            {
                for (int start = 0; start < pieces.Count; start++)
                {
                    int end = start;
                    while (end < pieces.Count && pieceLevels[end] >= level) end++;
                    if (end - start > 1)
                    {
                        pieces.Reverse(start, end - start);
                        pieceLevels.Reverse(start, end - start);
                    }
                    start = end;
                }
            }
            return string.Concat(pieces);
        }

        private static int[] Levels(string line)
        {
            const int Undecided = -1;
            int[] levels = new int[line.Length];
            int lineLevel = StartsArabic(line) ? 1 : 0;
            bool afterArabic = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (IsArabic(c))
                {
                    afterArabic = true;
                    levels[i] = 1;
                }
                else if (char.IsLetter(c))
                {
                    afterArabic = false;
                    levels[i] = lineLevel == 1 ? 2 : 0;
                }
                else if (IsPartOfNumber(line, i))
                {
                    levels[i] = lineLevel == 1 || afterArabic ? 2 : 0;
                }
                else
                {
                    levels[i] = Undecided;
                }
            }

            for (int i = 0; i < line.Length; i++)
            {
                if (levels[i] != Undecided) continue;
                int end = i;
                while (end < line.Length && levels[end] == Undecided) end++;
                int before = i > 0 ? levels[i - 1] : lineLevel;
                int after = end < line.Length ? levels[end] : lineLevel;
                // Between two numbers the Arabic order goes on, as in "8 / 11"
                bool betweenNumbers = before == 2 && after == 2 && char.IsDigit(line[i - 1]) && char.IsDigit(line[end]);
                int level = betweenNumbers ? 1 : System.Math.Min(before, after);
                for (; i < end; i++) levels[i] = level;
                i--;
            }
            return levels;
        }

        /// <summary>The first letter decides which way a line goes.</summary>
        private static bool StartsArabic(string line)
        {
            foreach (char c in line)
            {
                if (char.IsLetter(c)) return IsArabic(c);
            }
            return false;
        }

        private static bool IsPartOfNumber(string line, int i)
        {
            bool digitBefore = i > 0 && char.IsDigit(line[i - 1]);
            bool digitAfter = i + 1 < line.Length && char.IsDigit(line[i + 1]);
            switch (line[i])
            {
                case '.': case ',': case ':': return digitBefore && digitAfter;
                case '-': case '+': return digitAfter && !digitBefore;
                case '%': return digitBefore;
                default: return char.IsDigit(line[i]);
            }
        }

        private static char Mirror(char c)
        {
            const string Pairs = "()[]{}<>«»";
            int index = Pairs.IndexOf(c);
            return index < 0 ? c : Pairs[index ^ 1];
        }
    }
}
