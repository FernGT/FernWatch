using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace FernWatch
{
    internal static class Settings
    {
        public static string FilePath { get; private set; }

        private static ConfigFile file;
        private static readonly List<Action> Reads = new List<Action>();
        private static readonly List<Func<bool>> Updates = new List<Func<bool>>();
        private static DateTime seen;

        public static void Load()
        {
            string folder = Path.Combine(Paths.GameRootPath, "FernWatch");
            Directory.CreateDirectory(folder);
            FilePath = Path.Combine(folder, "config.cfg");

            file = new ConfigFile(FilePath, true);
            file.SaveOnConfigSet = false;
            Reads.Clear();
            Updates.Clear();
            Add("Watch", "Wrist", Wrist.Left, "Which wrist the watch is on.", null, () => Watch.Wrist, v => Watch.Wrist = v);
            Add("Watch", "Size", 100f, "Watch size in percent.", new AcceptableValueRange<float>(Watch.MinSize, Watch.MaxSize), () => Watch.Size, v => Watch.Size = v);
            Add("Help", "Understood", false, "True once you tapped got it on the first use page. Set it to false to see that page again.", null, () => Watch.Understood, v => Watch.Understood = v);
            Add("Alerts", "Enabled", true, "Show alerts above the watch.", null, () => Alerts.Enabled, v => Alerts.Enabled = v);
            Add("Alerts", "Buzz", true, "A small buzz on that hand with every alert.", null, () => Alerts.Buzz, v => Alerts.Buzz = v);
            Add("Alerts", "Seconds", 4f, "How long each one stays.", new AcceptableValueRange<float>(Alerts.MinSeconds, Alerts.MaxSeconds), () => Alerts.Seconds, v => Alerts.Seconds = v);
            Add("Alerts", "JoinsAndLeaves", true, "When someone joins or leaves.", null, () => Alerts.Players, v => Alerts.Players = v);
            Add("Alerts", "MyLobby", true, "When you join or leave a lobby.", null, () => Alerts.MyLobby, v => Alerts.MyLobby = v);
            Add("Alerts", "LobbyMaster", true, "When you or someone else becomes lobby master.", null, () => Alerts.Master, v => Alerts.Master = v);
            Add("Alerts", "GettingTagged", true, "When you get tagged or stop being tagged.", null, () => Alerts.Tagged, v => Alerts.Tagged = v);
            Add("Shork", "Enabled", true, "The shark on top of the computers.", null, () => Shork.Enabled, v => Shork.Enabled = v);
            Add("Board", "Enabled", true, "Put the Fern board over the message of the day in the stump. Videos for it go in FernWatch\\videos.", null, () => StumpTv.Enabled, v => StumpTv.Enabled = v);
            Add("Computer", "Enabled", true, "Put the Fern screen on every computer in the game.", null, () => Computer.Enabled, v => Computer.Enabled = v);
            Add("Computer", "Wallpaper", Computer.Backgrounds[0], "LEAVES or a color like #008080.", null, () => Computer.Background, v => Computer.Background = v);
            Add("Computer", "Bar", Computer.Bars[0], "Color of the bar on top of the window, like #1084D0.", null, () => Computer.Bar, v => Computer.Bar = v);
            Add("Computer", "Font", Fonts.Names[0], "Font of the screen: " + string.Join(", ", Fonts.Names) + ".", null, () => Computer.Font, v => Computer.Font = Array.IndexOf(Fonts.Names, v) >= 0 ? v : Fonts.Names[0]);
            Add("Computer", "Picture", false, "Use FernWatch\\screen.png or screen.jpg as the background.", null, () => Computer.Picture, v => Computer.Picture = v);
            Add("Records", "LongestSurvival", 0f, "Your best time without being tagged, in seconds.", null, () => Survival.Best, v => Survival.Best = Mathf.Max(Survival.Best, v));
            file.Save();
            seen = File.GetLastWriteTimeUtc(FilePath);
        }

        public static void Sync()
        {
            try
            {
                if (File.Exists(FilePath) && File.GetLastWriteTimeUtc(FilePath) != seen)
                {
                    seen = File.GetLastWriteTimeUtc(FilePath);
                    file.Reload();
                    foreach (Action read in Reads)
                        read();
                }
                bool changed = false;
                foreach (Func<bool> update in Updates)
                    changed |= update();
                if (!changed)
                    return;
                file.Save();
                seen = File.GetLastWriteTimeUtc(FilePath);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Settings file: " + e.Message);
            }
        }

        private static void Add<T>(string section, string key, T normal, string about, AcceptableValueBase range, Func<T> get, Action<T> set)
        {
            ConfigEntry<T> entry = file.Bind(section, key, normal, new ConfigDescription(about, range));
            Action read = () => set(entry.Value);
            read();
            Reads.Add(read);
            Updates.Add(delegate
            {
                if (entry.Value.Equals(get()))
                    return false;
                entry.Value = get();
                return true;
            });
        }
    }
}
