using System;
using UnityEngine;

namespace FernWatch
{
    internal static class Music
    {
        public static readonly Color32 Led = new Color32(0, 232, 0, 255), Soft = new Color32(200, 200, 200, 255);
        public static Song Song { get; private set; }
        public static Texture2D Cover { get; private set; }
        private static byte[] shown;
        private static string problem;

        public static void Tick()
        {
            Media.Run(Watch.Works);
            Song = Media.Current;
            if (Media.Problem != problem)
            {
                problem = Media.Problem;
                Plugin.Log.LogWarning("Music: " + problem);
            }

            byte[] cover = Song == null ? null : Song.Cover;
            if (cover == shown)
                return;
            shown = cover;
            if (Cover != null)
                UnityEngine.Object.Destroy(Cover);
            Cover = null;
            if (cover == null)
                return;
            Texture2D picture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            picture.ignoreMipmapLimit = true;
            if (ImageConversion.LoadImage(picture, cover))
            {
                picture.wrapMode = TextureWrapMode.Clamp;
                Cover = picture;
            }
            else
                UnityEngine.Object.Destroy(picture);
        }

        public static Rect Middle(Texture picture)
        {
            float width = Mathf.Min(1f, (float)picture.height / picture.width), height = Mathf.Min(1f, (float)picture.width / picture.height);
            return new Rect((1f - width) / 2f, (1f - height) / 2f, width, height);
        }

        public static float Part { get { return Song == null || Song.Length <= 0.0 ? 0f : (float)(Song.Now / Song.Length); } }
        public static string Title { get { return Song == null ? "nothing playing" : Song.Title; } }
        public static string Artist { get { return Song == null ? "play something on your pc" : Song.Artist; } }

        public static string Left { get { return Song == null || Song.Length <= 0.0 ? "-:--" : "-" + Clock(Math.Max(0.0, Song.Length - Song.Now)); } }

        public static string Clock(double seconds)
        {
            int all = (int)seconds, hours = all / 3600;
            return (hours > 0 ? hours + ":" + (all / 60 % 60).ToString("00") : (all / 60).ToString()) + ":" + (all % 60).ToString("00");
        }

        public static void Press(int button)
        {
            if (Song == null)
                return;
            if (button == 0) Media.Previous();
            else if (button == 1) Media.PlayPause();
            else Media.Next();
        }

        public static string Icon(int button)
        {
            return button == 0 ? "back" : button == 2 ? "skip" : Song != null && Song.Playing ? "pause" : "play";
        }
    }
}
