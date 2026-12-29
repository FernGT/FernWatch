using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace FernWatch
{
    internal static class News
    {
        private const string Latest = "https://api.github.com/repos/FernGT/FernWatch/releases/latest";
        private const float Again = 900f;

        public static string Text = "loading...";
        private static UnityWebRequest request;
        private static bool loaded;
        private static float nextAsk;

#pragma warning disable 0649
        [Serializable]
        private class Release
        {
            public string tag_name, body;
        }
#pragma warning restore 0649

        public static void Tick()
        {
            if (request == null)
            {
                if (Time.unscaledTime < nextAsk)
                    return;
                nextAsk = Time.unscaledTime + Again;
                request = UnityWebRequest.Get(Latest);
                request.timeout = 20;
                request.SendWebRequest();
                return;
            }
            if (!request.isDone)
                return;
            UnityWebRequest done = request;
            request = null;
            try
            {
                if (done.result != UnityWebRequest.Result.Success)
                    throw new IOException(done.error);
                Release release = JsonUtility.FromJson<Release>(done.downloadHandler.text);
                Text = "fernwatch " + release.tag_name.TrimStart('v') + "\n\n" + Plain(release.body);
                loaded = true;
            }
            catch (Exception e)
            {
                if (!loaded)
                    Text = "couldn't load the update notes.\ni'll try again in a bit";
                Plugin.Log.LogInfo("Couldn't load the update notes: " + e.Message);
            }
            finally
            {
                done.Dispose();
            }
        }

        internal static string Plain(string body)
        {
            List<string> lines = new List<string>();
            foreach (string raw in (body ?? "").Replace("\r", "").Split(new[] { '\n' }))
            {
                string line = raw.Trim();
                if (line.StartsWith("to update", StringComparison.OrdinalIgnoreCase) || line.StartsWith("<") || line.StartsWith("!["))
                    continue;
                line = Regex.Replace(line, @"^#+\s*", "");
                line = Regex.Replace(line, @"^[-*]\s+", "\u2022 ");
                line = Regex.Replace(line, @"\[([^\]]*)\]\([^)]*\)", "$1");
                line = Regex.Replace(line, @"\*\*|`|[\uD800-\uDFFF]", "");
                if (line.Length > 0 || lines.Count > 0 && lines[lines.Count - 1].Length > 0)
                    lines.Add(line);
            }
            return string.Join("\n", lines.ToArray()).Trim();
        }
    }
}
