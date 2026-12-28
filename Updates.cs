using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace FernWatch
{
    internal static class Updates
    {
        private const string Repo = "https://github.com/FernGT/FernWatch", Latest = "https://api.github.com/repos/FernGT/FernWatch/releases/latest";

        public static string Found { get; private set; }
        public static bool Asking { get { return Found != null && !answered; } }

        private static UnityWebRequest request;
        private static bool done, answered;

        public static void Tick()
        {
            if (done)
                return;
            if (request == null)
            {
                request = UnityWebRequest.Get(Latest);
                request.timeout = 20;
                request.SendWebRequest();
                return;
            }
            if (!request.isDone)
                return;
            done = true;
            if (request.result == UnityWebRequest.Result.Success)
                Check(request.downloadHandler.text);
            else
                Plugin.Log.LogInfo("Couldn't check for a new version: " + request.error);
            request.Dispose();
        }

        public static void Yes()
        {
            answered = true;
            Application.OpenURL(Repo);
            Application.Quit();
        }

        public static void No()
        {
            answered = true;
        }

        private static void Check(string release)
        {
            string version = VersionIn(release);
            if (version == null || !Newer(version, Plugin.Version))
                return;
            Found = version;
            Plugin.Log.LogInfo("Version " + version + " is out, this is " + Plugin.Version);
        }

        private static string VersionIn(string release)
        {
            Match match = Regex.Match(release ?? "", "\"tag_name\"\\s*:\\s*\"v?(\\d+(?:\\.\\d+){1,3})\"");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static bool Newer(string theirs, string mine)
        {
            Version a, b;
            return System.Version.TryParse(theirs, out a) && System.Version.TryParse(mine, out b) && a > b;
        }
    }
}
