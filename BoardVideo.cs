using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;
using UnityEngine.Video;

namespace FernWatch
{
    internal class BoardVideo
    {
        private static readonly string[] Kinds = { ".mp4", ".m4v", ".mov", ".webm", ".wmv", ".avi", ".mkv", ".mpg", ".mpeg", ".ts", ".mts", ".m2ts", ".3gp", ".3g2", ".f4v", ".asf" };
        private const int Biggest = 1920;

        public static string Folder { get { return Path.Combine(Paths.GameRootPath, "FernWatch", "videos"); } }

        private enum Version { Original, Quick, Full }

        private static string Home { get { return Path.Combine(Paths.GameRootPath, "FernWatch"); } }

        public float Volume = 0.5f;
        public bool Muted;
        public bool Playing { get; private set; }
        public bool Started { get; private set; }
        public RenderTexture Picture { get; private set; }
        public float Shape { get; private set; }
        public string Current { get { return current; } }
        public int Count { get { return files.Length; } }
        public bool Ready { get { return player != null; } }
        public bool Loop { get; private set; }

        private string[] files = new string[0];
        private string folder, current, problem;
        private bool folders, tidied;
        private VideoFixer fixer;
        private Version version;
        private bool ready, running;
        private float nextLook;
        private VideoPlayer player;
        private AudioSource sound;

        public void Open(float hearFrom, float hearTo)
        {
            Close();
            if (fixer == null)
                fixer = new VideoFixer(Path.Combine(Home, "converted"));
            if (!tidied)
                Tidy();
            GameObject host = new GameObject("Fern Stump TV");
            UnityEngine.Object.DontDestroyOnLoad(host);
            sound = host.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 1f;
            sound.dopplerLevel = 0f;
            sound.rolloffMode = AudioRolloffMode.Linear;
            sound.minDistance = hearFrom;
            sound.maxDistance = hearTo;

            player = host.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = Loop;
            player.skipOnDrop = true;
            player.source = VideoSource.Url;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.aspectRatio = VideoAspectRatio.Stretch;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            player.controlledAudioTrackCount = 1;
            player.EnableAudioTrack(0, true);
            player.SetTargetAudioSource(0, sound);
            player.prepareCompleted += Prepared;
            player.loopPointReached += Ended;
            player.errorReceived += Failed;
            Look();
        }

        public void Close()
        {
            Stop();
            if (player != null)
                UnityEngine.Object.Destroy(player.gameObject);
            player = null;
            sound = null;
        }

        public void Look()
        {
            nextLook = Time.unscaledTime + 3f;
            try
            {
                Directory.CreateDirectory(Folder);
                if (folder == null || !Directory.Exists(folder))
                    folder = Folder;
                files = Videos(Directory.GetFiles(folder));
                folders = VideoShelf.Folders(Folder).Length > 0;
            }
            catch (Exception e)
            {
                files = new string[0];
                Plugin.Log.LogWarning("Could not look for videos: " + e.Message);
            }
            if (!Started && Array.IndexOf(files, current) < 0)
            {
                current = files.Length > 0 ? files[0] : null;
                problem = null;
            }
        }

        internal static string[] Videos(string[] all)
        {
            List<string> found = new List<string>();
            foreach (string file in all)
                if (Array.IndexOf(Kinds, Path.GetExtension(file).ToLowerInvariant()) >= 0)
                    found.Add(file);
            found.Sort(StringComparer.OrdinalIgnoreCase);
            return found.ToArray();
        }

        public void Tick(bool watching)
        {
            if (player == null)
                return;
            Fix();
            sound.volume = Volume;
            sound.mute = Muted;
            if (watching && !Started && Time.unscaledTime >= nextLook)
                Look();
            bool wanted = watching && ready && Playing;
            if (wanted == running)
                return;
            running = wanted;
            if (wanted)
                player.Play();
            else
                player.Pause();
        }

        public void MoveTo(Vector3 at)
        {
            if (sound != null)
                sound.transform.position = at;
        }

        public void Repeat()
        {
            Loop = !Loop;
            if (player != null)
                player.isLooping = Loop;
        }

        public void Choose(string path)
        {
            Stop();
            folder = Path.GetDirectoryName(path);
            Look();
            current = path;
            PlayPause();
        }

        public void PlayPause()
        {
            if (Started)
            {
                Playing = !Playing;
                return;
            }
            if (current == null)
                return;
            problem = null;
            Started = Playing = true;
            string full = fixer.Made(current, true), quick = full != null ? null : fixer.Made(current, false);
            Load(full ?? quick ?? current, full != null ? Version.Full : quick != null ? Version.Quick : Version.Original);
        }

        private void Load(string path, Version which)
        {
            version = which;
            player.url = path;
            player.Prepare();
        }

        private void Tidy()
        {
            tidied = true;
            try
            {
                fixer.Tidy();
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Could not tidy the converted videos: " + e.Message);
            }
        }

        private void Fix()
        {
            string path;
            if (!fixer.Busy || !fixer.Finished(out path))
                return;
            if (path != null)
            {
                if (version == Version.Full)
                    fixer.Forget(current);
                Load(path, version);
            }
            else if (version == Version.Quick)
                Convert(Version.Full);
            else
                GiveUp("couldn't convert " + Path.GetFileName(current) + "\nthe file might be broken");
        }

        private bool Convert(Version wanted)
        {
            string tool = VideoFixer.Find(Home);
            if (tool == null)
                return false;
            try
            {
                version = wanted;
                fixer.Start(tool, current, wanted == Version.Full);
                Plugin.Log.LogInfo("Converting " + current + " (" + wanted + ")");
                return true;
            }
            catch (Exception e)
            {
                fixer.Cancel();
                Plugin.Log.LogWarning("Could not convert " + current + ": " + e.Message);
                GiveUp("couldn't convert " + Path.GetFileName(current));
                return true;
            }
        }

        private void GiveUp(string why)
        {
            Stop();
            problem = why;
        }

        public void Stop()
        {
            if (player != null)
            {
                player.Stop();
                player.targetTexture = null;
            }
            if (fixer != null)
                fixer.Cancel();
            Started = Playing = ready = running = false;
            if (Picture != null)
            {
                Picture.Release();
                UnityEngine.Object.Destroy(Picture);
            }
            Picture = null;
        }

        public void Step(int way)
        {
            if (files.Length == 0)
                return;
            bool goOn = Playing;
            Stop();
            problem = null;
            current = files[Next(Array.IndexOf(files, current), way, files.Length)];
            if (goOn)
                PlayPause();
        }

        internal static int Next(int at, int way, int count)
        {
            return at < 0 ? 0 : (at + way + count) % count;
        }

        public void Louder(int way)
        {
            Volume = Mathf.Clamp01(Mathf.Round(Volume * 10f + way) / 10f);
            if (way > 0)
                Muted = false;
        }

        private void Prepared(VideoPlayer source)
        {
            if (!Started || fixer.Busy)
                return;
            if (version == Version.Original && source.audioTrackCount == 0 && Convert(Version.Quick))
                return;
            float wide = Mathf.Max(1f, source.width), tall = Mathf.Max(1f, source.height);
            float stretch = source.pixelAspectRatioNumerator > 0 && source.pixelAspectRatioDenominator > 0
                ? (float)source.pixelAspectRatioNumerator / source.pixelAspectRatioDenominator : 1f;
            Shape = wide * stretch / tall;
            float scale = Mathf.Min(1f, Biggest / Mathf.Max(wide, tall));
            Picture = new RenderTexture(Mathf.Max(1, Mathf.RoundToInt(wide * scale)), Mathf.Max(1, Mathf.RoundToInt(tall * scale)), 0);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = Picture;
            GL.Clear(false, true, Color.black);
            RenderTexture.active = before;
            source.targetTexture = Picture;
            ready = true;
        }

        private void Ended(VideoPlayer source)
        {
            if (!Loop)
                Stop();
        }

        private void Failed(VideoPlayer source, string why)
        {
            if (!Started || fixer.Busy)
                return;
            Plugin.Log.LogInfo("Could not play " + source.url + ": " + why);
            if (version == Version.Full)
            {
                GiveUp("can't play " + Path.GetFileName(current) + "\nthe file might be broken");
                return;
            }
            Version next = version == Version.Original ? Version.Quick : Version.Full;
            Playing = true;
            ready = running = false;
            if (!Convert(next))
                GiveUp("can't play " + Path.GetFileName(current) + "\nput ffmpeg.exe in Gorilla Tag\\FernWatch\nand i can fix it for u");
        }

        public string Message
        {
            get
            {
                if (Picture != null)
                    return "";
                if (problem != null)
                    return problem;
                if (current == null && folders)
                    return "open the list and\npick a video";
                if (current == null)
                    return "no videos yet!\nput some in Gorilla Tag\\FernWatch\\videos";
                if (fixer != null && fixer.Busy)
                    return "fixing " + Path.GetFileNameWithoutExtension(current) + "\nso it can play here\n" + fixer.Percent + "%";
                return Path.GetFileNameWithoutExtension(current) + (Started ? "\nloading..." : "\npress play");
            }
        }

        public string Status
        {
            get
            {
                if (!Started)
                    return current != null ? "stopped" : folders ? "pick one" : "no videos";
                if (fixer.Busy)
                    return fixer.Percent + "%";
                return !ready ? "loading..." : Left(player.length - player.time) + " left";
            }
        }

        internal static string Left(double seconds)
        {
            int left = Math.Max(0, (int)Math.Ceiling(seconds));
            return left >= 3600 ? string.Format("{0}:{1:00}:{2:00}", left / 3600, left / 60 % 60, left % 60) : string.Format("{0}:{1:00}", left / 60, left % 60);
        }
    }
}
