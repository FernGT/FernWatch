using System;
using System.Collections.Generic;
using TMPro;

namespace FernWatch
{
    internal static class Fonts
    {
        public const string Game = "GAME";
        public static readonly string[] Names = { "WINDOWS", "HANDWRITTEN", "CODE", "TYPEWRITER", "COMIC", "CHUNKY", "FANCY", "PLAIN", Game };
        private static readonly string[] Families = { "Tahoma", "Segoe Print", "Consolas", "Courier New", "Comic Sans MS", "Impact", "Georgia" };
        private static readonly string[] Styles = { "Regular", "Bold", "Bold", "Bold", "Bold", "Regular", "Bold Italic" };
        private static readonly Dictionary<string, TMP_FontAsset> Made = new Dictionary<string, TMP_FontAsset>();

        public static string Next(string name, int way)
        {
            return Names[(Math.Max(0, Array.IndexOf(Names, name)) + way + Names.Length) % Names.Length];
        }

        public static TMP_FontAsset Get(string name, TMP_FontAsset game)
        {
            if (name == Game && game != null)
                return game;
            TMP_FontAsset font;
            if (!Made.TryGetValue(name, out font) || font == null)
                Made[name] = font = Make(Array.IndexOf(Names, name));
            return font != null ? font : game;
        }

        private static TMP_FontAsset Make(int which)
        {
            TMP_FontAsset normal = Watch.Letters();
            if (which < 0 || which >= Families.Length)
                return normal;
            try
            {
                TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(Families[which], Styles[which], 72);
                if (font == null)
                    return normal;
                if (normal != null)
                {
                    font.fallbackFontAssetTable = new List<TMP_FontAsset> { normal };
                    if (normal.fallbackFontAssetTable != null)
                        font.fallbackFontAssetTable.AddRange(normal.fallbackFontAssetTable);
                }
                return font;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Couldn't load the font " + Families[which] + ": " + e.Message);
                return normal;
            }
        }
    }
}
