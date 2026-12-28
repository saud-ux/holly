using System.Collections.Generic;
using UnityEngine;

namespace PCLockdown.UI
{
    /// <summary>
    /// Takes the place of Unity's GUI class in our screens so that Arabic can be read. OnGUI knows Arabic only inside the
    /// Editor: a built game draws the letters unconnected and from left to right. Not needed once the screens use UI Toolkit.
    /// </summary>
    public static class ArabicGUI
    {
        private const int MaxRemembered = 400;

        // Working this out for every text on every frame would be slow
        private static readonly Dictionary<(string text, GUIStyle style, int width), string> remembered =
            new Dictionary<(string text, GUIStyle style, int width), string>();
        private static GUIStyle typedStyle;

        public static GUISkin skin => GUI.skin;
        public static bool enabled { get => GUI.enabled; set => GUI.enabled = value; }
        public static Color color { get => GUI.color; set => GUI.color = value; }
        public static Color backgroundColor { get => GUI.backgroundColor; set => GUI.backgroundColor = value; }

        public static void Label(Rect rect, string text) => Label(rect, text, skin.label);
        public static void Label(Rect rect, string text, GUIStyle style) => GUI.Label(rect, Readable(text, style, rect.width), style);
        public static bool Button(Rect rect, string text) => Button(rect, text, skin.button);
        public static bool Button(Rect rect, string text, GUIStyle style) => GUI.Button(rect, Readable(text, style, rect.width), style);
        public static void Box(Rect rect, string text) => Box(rect, text, skin.box);
        public static void Box(Rect rect, string text, GUIStyle style) => GUI.Box(rect, Readable(text, style, rect.width), style);

        public static void DrawTexture(Rect rect, Texture texture) => GUI.DrawTexture(rect, texture);
        public static float HorizontalSlider(Rect rect, float value, float left, float right) => GUI.HorizontalSlider(rect, value, left, right);
        public static Vector2 BeginScrollView(Rect rect, Vector2 position, Rect content) => GUI.BeginScrollView(rect, position, content);
        public static void EndScrollView() => GUI.EndScrollView();
        public static void SetNextControlName(string name) => GUI.SetNextControlName(name);
        public static string GetNameOfFocusedControl() => GUI.GetNameOfFocusedControl();

        public static float WidthOf(string text, GUIStyle style)
        {
            return style.CalcSize(new GUIContent(Readable(text, style, float.MaxValue))).x;
        }

        public static float HeightOf(string text, GUIStyle style, float width)
        {
            return style.CalcHeight(new GUIContent(Readable(text, style, width)), width);
        }

        public static string TextField(Rect rect, string text, int maxLength)
        {
            string shown = Readable(text, skin.textField, float.MaxValue);
            if (shown == text) return GUI.TextField(rect, text, maxLength);

            // The field keeps the text in the order it was typed. We hide that and draw the readable one on top.
            Color textColor = GUI.contentColor;
            Color cursorColor = skin.settings.cursorColor;
            GUI.contentColor = Color.clear;
            skin.settings.cursorColor = Color.clear;
            string typed = GUI.TextField(rect, text, maxLength);
            GUI.contentColor = textColor;
            skin.settings.cursorColor = cursorColor;
            if (typedStyle == null)
            {
                typedStyle = new GUIStyle(skin.label)
                {
                    wordWrap = false, clipping = TextClipping.Clip, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(8, 8, 0, 0)
                };
            }
            GUI.Label(rect, shown, typedStyle);
            return typed;
        }

        private static string Readable(string text, GUIStyle style, float width)
        {
            if (Application.isEditor || string.IsNullOrEmpty(text) || !ArabicText.Contains(text)) return text;

            var key = (text, style, style.wordWrap ? Mathf.FloorToInt(Mathf.Min(width, 100000f)) : 0);
            if (remembered.TryGetValue(key, out string readable)) return readable;

            List<string> lines = new List<string>();
            foreach (string line in text.Split('\n')) AddLines(lines, line, style, style.wordWrap ? width : float.MaxValue);
            readable = string.Join("\n", lines);
            if (remembered.Count >= MaxRemembered) remembered.Clear();
            remembered[key] = readable;
            return readable;
        }

        // Unity would put the end of an Arabic sentence on the first line, so the lines are made here
        private static void AddLines(List<string> lines, string text, GUIStyle style, float width)
        {
            string line = "";
            foreach (string word in text.Split(' '))
            {
                string longer = line.Length == 0 ? word : line + " " + word;
                bool fits = line.Length == 0 || style.CalcSize(new GUIContent(ArabicText.Connect(longer))).x < width;
                if (fits)
                {
                    line = longer;
                    continue;
                }
                lines.Add(ArabicText.ForDisplay(line));
                line = word;
            }
            lines.Add(ArabicText.ForDisplay(line));
        }
    }
}
