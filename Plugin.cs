using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace FernWatch
{
    [BepInPlugin("fern.watch", "FernWatch", Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal const string Version = "1.7.0";
        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            Settings.Load();
            try
            {
                new Harmony("fern.watch").PatchAll(typeof(MyTags));
            }
            catch (Exception e)
            {
                Log.LogError("Your tags can't be counted: " + e);
            }
            try
            {
                Harmony computer = new Harmony("fern.watch.computer");
                computer.PatchAll(typeof(ComputerFinder));
                computer.PatchAll(typeof(ComputerKeys));
            }
            catch (Exception e)
            {
                Computer.Works = false;
                Log.LogError("The computer stays normal: " + e);
            }

            GameObject host = new GameObject("FernWatch");
            host.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(host);
            host.AddComponent<Runner>();
            Log.LogInfo("Ready - hold X to touch the watch. Settings file: " + Settings.FilePath);
        }
    }

    internal class Runner : MonoBehaviour
    {
        private bool music = true, tags = true, survival = true, alerts = true, updates = true;
        private float nextSave;

        private void LateUpdate()
        {
            Fps.Tick();
            Run("Music", Music.Tick, ref music);
            Run("Tag count", MyTags.Tick, ref tags);
            Run("Survival timer", Survival.Tick, ref survival);
            Run("Alerts", Alerts.Tick, ref alerts);
            Run("Update check", Updates.Tick, ref updates);
            if (Computer.Works)
                Run("Computer", Computer.Tick, ref Computer.Works);
            else
                Computer.Remove();
            if (StumpTv.Works)
            {
                Run("Stump board", StumpTv.Tick, ref StumpTv.Works);
                if (!StumpTv.Works)
                    StumpTv.Remove();
            }
            if (Watch.Works)
            {
                Run("Watch", Watch.Tick, ref Watch.Works);
                if (!Watch.Works)
                    Watch.Remove();
            }
            if (Shork.Works)
            {
                Run("Shork", Shork.Tick, ref Shork.Works);
                if (!Shork.Works)
                    Shork.Remove();
            }

            if (Time.unscaledTime >= nextSave)
            {
                nextSave = Time.unscaledTime + 2f;
                Settings.Sync();
            }
        }

        private void OnApplicationQuit()
        {
            Settings.Sync();
            Shork.Remove();
            Computer.Remove();
            StumpTv.Remove();
        }

        private static void Run(string name, Action tick, ref bool works)
        {
            if (!works)
                return;
            try
            {
                tick();
            }
            catch (Exception e)
            {
                works = false;
                Plugin.Log.LogError(name + " turned off after an error: " + e);
            }
        }
    }
}
