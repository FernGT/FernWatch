using System.Collections.Generic;
using System.Reflection;
using GorillaNetworking;
using GorillaTag;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace FernWatch
{
    internal class ComputerKeyboard
    {
        private class Cap
        {
            public GorillaKeyboardButton Key;
            public ButtonColorSettings Colors;
            public TMP_Text Label;
            public TMP_FontAsset Font;
            public Color Ink;
            public bool Fitted, Own;
            public float Size, Least, Most;
        }

        private static readonly Color Beige = new Color(0.84f, 0.81f, 0.73f), Ink = new Color(0.12f, 0.12f, 0.12f), Marked = new Color(0f, 0f, 0.65f);
        private static readonly MethodInfo Dye = AccessTools.Method(typeof(GorillaKeyboardButton), "SetButtonColor");
        private readonly List<Cap> caps = new List<Cap>();
        private readonly ButtonColorSettings colors;
        private string shown;

        public ComputerKeyboard(GorillaComputerTerminal terminal)
        {
            colors = ScriptableObject.CreateInstance<ButtonColorSettings>();
            colors.PressedTime = 0.1f;
            foreach (GorillaKeyboardButton key in terminal.GetComponentsInChildren<GorillaKeyboardButton>(true))
            {
                TMP_Text label = key.ButtonText != null ? key.ButtonText : key.GetComponentInChildren<TextMeshPro>(true);
                if (key.ButtonColorSettings == null || label == null)
                    continue;
                caps.Add(new Cap
                {
                    Key = key, Colors = key.ButtonColorSettings, Label = label, Font = label.font, Ink = label.color,
                    Own = !Simple(label.text), Fitted = label.enableAutoSizing, Size = label.fontSize, Least = label.fontSizeMin, Most = label.fontSizeMax
                });
                colors.PressedTime = key.ButtonColorSettings.PressedTime;
                key.ButtonColorSettings = colors;
            }
        }

        public void Refresh(Color bar)
        {
            string look = Computer.Bar + Computer.Font;
            bool changed = look != shown;
            shown = look;
            colors.UnpressedColor = Beige;
            colors.PressedColor = bar;
            foreach (Cap cap in caps)
            {
                if (cap.Key == null || cap.Label == null)
                    continue;
                if (changed)
                {
                    bool game = cap.Own || Computer.Font == Fonts.Game;
                    cap.Label.font = game ? cap.Font : Fonts.Get(Computer.Font, cap.Font);
                    cap.Label.enableAutoSizing = !game || cap.Fitted;
                    if (!game)
                    {
                        cap.Label.fontSizeMax = cap.Fitted ? cap.Most : cap.Size;
                        cap.Label.fontSizeMin = cap.Label.fontSizeMax * 0.3f;
                    }
                    else
                        Resize(cap);
                    Paint(cap);
                }
                Color marked;
                Color ink = Computer.Game.TryGetKeyLabelColor(cap.Key.Binding, out marked) ? Marked : GorillaComputer.GetFunctionKeyColor(cap.Key.Binding).HasValue ? cap.Label.color : Ink;
                if (cap.Label.color != ink)
                    cap.Label.color = ink;
            }
        }

        public void Remove()
        {
            foreach (Cap cap in caps)
            {
                if (cap.Key == null || cap.Label == null)
                    continue;
                cap.Key.ButtonColorSettings = cap.Colors;
                cap.Label.font = cap.Font;
                cap.Label.color = cap.Ink;
                cap.Label.enableAutoSizing = cap.Fitted;
                Resize(cap);
                Paint(cap);
            }
            caps.Clear();
            Object.Destroy(colors);
        }

        internal static bool Simple(string text)
        {
            if (string.IsNullOrEmpty(text))
                return false;
            foreach (char letter in text)
                if (letter == '<' || letter > 126 && "\u25B2\u25BC\u25C4\u25BA\u2190\u2192\u2191\u2193".IndexOf(letter) < 0)
                    return false;
            return true;
        }

        private static void Resize(Cap cap)
        {
            cap.Label.fontSizeMin = cap.Least;
            cap.Label.fontSizeMax = cap.Most;
            if (!cap.Fitted)
                cap.Label.fontSize = cap.Size;
        }

        private static void Paint(Cap cap)
        {
            if (Dye != null)
                Dye.Invoke(cap.Key, new object[] { false });
        }
    }
}
