using System;
using System.Collections.Generic;
using System.IO;

namespace FernWatch
{
    internal class VideoShelf
    {
        private readonly string top;
        private string place;
        private string[] folders = new string[0], files = new string[0];

        public VideoShelf(string top)
        {
            this.top = place = top;
        }

        public bool Top { get { return place == top; } }
        public string Title { get { return Path.GetFileName(place); } }
        public int Count { get { return folders.Length + files.Length; } }

        public void Go(string where)
        {
            place = where != null && Directory.Exists(where) ? where : top;
            try
            {
                files = BoardVideo.Videos(Directory.GetFiles(place));
                folders = Folders(place);
            }
            catch (Exception e)
            {
                files = folders = new string[0];
                if (Plugin.Log != null)
                    Plugin.Log.LogWarning("Could not open " + place + ": " + e.Message);
            }
        }

        public string Up()
        {
            string from = place;
            if (!Top)
                Go(Path.GetDirectoryName(place));
            return from;
        }

        public bool IsFolder(int at)
        {
            return at >= 0 && at < folders.Length;
        }

        public string PathOf(int at)
        {
            return at < 0 || at >= Count ? null : at < folders.Length ? folders[at] : files[at - folders.Length];
        }

        public string Name(int at)
        {
            string path = PathOf(at);
            return path == null ? "" : IsFolder(at) ? Path.GetFileName(path) : Path.GetFileNameWithoutExtension(path);
        }

        public int Find(string path)
        {
            int at = Array.IndexOf(folders, path), file = Array.IndexOf(files, path);
            return at >= 0 ? at : file >= 0 ? folders.Length + file : 0;
        }

        public bool Holds(int at, string path)
        {
            string here = PathOf(at);
            return here != null && path != null && (IsFolder(at) ? path.StartsWith(here + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) : path == here);
        }

        internal static string[] Folders(string where)
        {
            List<string> found = new List<string>();
            foreach (string folder in Directory.GetDirectories(where))
                if ((File.GetAttributes(folder) & (FileAttributes.Hidden | FileAttributes.System)) == 0)
                    found.Add(folder);
            found.Sort(StringComparer.OrdinalIgnoreCase);
            return found.ToArray();
        }
    }
}
