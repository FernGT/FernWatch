using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace FernWatch
{
    internal static class Lobby
    {
        public static bool InLobby
        {
            get { return NetworkSystem.Instance != null && NetworkSystem.Instance.InRoom; }
        }

        public static async void Disconnect()
        {
            try
            {
                await NetworkSystem.Instance.ReturnToSinglePlayer();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Disconnect failed: " + e);
            }
        }
    }

    [HarmonyPatch(typeof(GorillaGameModes.GameMode), "ReportTag")]
    internal static class MyTags
    {
        private const float WaitSeconds = 2f;
        public static int Count { get; private set; }
        private static readonly Dictionary<NetPlayer, float> Waiting = new Dictionary<NetPlayer, float>();
        private static readonly List<NetPlayer> Done = new List<NetPlayer>();

        private static void Prefix(NetPlayer __0)
        {
            GorillaGameManager game = GorillaGameManager.instance;
            if (__0 != null && game != null && !game.LocalIsTagged(__0))
                Waiting[__0] = Time.unscaledTime;
        }

        public static void Tick()
        {
            if (Waiting.Count == 0)
                return;
            GorillaGameManager game = GorillaGameManager.instance;
            Done.Clear();
            foreach (KeyValuePair<NetPlayer, float> touch in Waiting)
            {
                bool tagged = game != null && Lobby.InLobby && game.LocalIsTagged(touch.Key);
                if (tagged)
                    Count++;
                if (tagged || Time.unscaledTime - touch.Value > WaitSeconds)
                    Done.Add(touch.Key);
            }
            foreach (NetPlayer player in Done)
                Waiting.Remove(player);
        }
    }

    internal static class Fps
    {
        public static int Now { get; private set; }
        private static int frames;
        private static float since;

        public static void Tick()
        {
            frames++;
            float elapsed = Time.unscaledTime - since;
            if (elapsed < 0.5f)
                return;
            Now = Mathf.RoundToInt(frames / elapsed);
            frames = 0;
            since = Time.unscaledTime;
        }
    }

    internal static class LobbyInfo
    {
        private static int tagged, left;
        private static bool meTagged;
        private static VRRig closest;
        private static float meters;

        public static string Code { get { return Lobby.InLobby ? NetworkSystem.Instance.RoomName : "not in a lobby"; } }
        public static string Region
        {
            get
            {
                string region = Lobby.InLobby ? NetworkSystem.Instance.CurrentRegion : null;
                return RegionName(region);
            }
        }

        internal static string RegionName(string region)
        {
            if (string.IsNullOrEmpty(region))
                return "-";
            region = region.Split(new[] { '/' })[0].ToLowerInvariant();
            return region == "us" ? "US east" : region == "usw" ? "US west" : region == "eu" ? "Europe" : region.ToUpperInvariant();
        }

        public static string Players
        {
            get
            {
                int count = Lobby.InLobby ? NetworkSystem.Instance.RoomPlayerCount : 0;
                return count == 0 ? "" : count + (count == 1 ? " player" : " players");
            }
        }
        public static string Master
        {
            get
            {
                if (!Lobby.InLobby || NetworkSystem.Instance.MasterClient == null)
                    return "";
                return "master: " + (NetworkSystem.Instance.IsMasterClient ? "you" : Alerts.NameOf(NetworkSystem.Instance.MasterClient));
            }
        }
        public static string Tags
        {
            get
            {
                if (!Lobby.InLobby)
                    return "";
                return tagged == 0 ? "nobody is tagged" : tagged + " tagged, " + left + " left" + (meTagged ? ", you're tagged" : "");
            }
        }
        public static string Looking { get { return tagged == 0 ? "closest player" : meTagged ? "closest survivor" : "closest tagger"; } }
        public static string Name { get { return closest == null ? "-" : closest.Creator != null ? Alerts.NameOf(closest.Creator) : closest.playerNameVisible; } }
        public static string Distance { get { return closest == null ? "" : meters.ToString(meters < 10f ? "0.0" : "0") + " m"; } }

        public static void Look()
        {
            tagged = left = 0;
            meTagged = false;
            closest = null;
            GorillaTagger me = GorillaTagger.Instance;
            if (!Lobby.InLobby || me == null)
                return;
            GorillaGameManager game = GorillaGameManager.instance;
            if (game != null)
            {
                foreach (NetPlayer player in NetworkSystem.Instance.AllNetPlayers)
                    if (player != null && game.LocalIsTagged(player))
                        tagged++;
                    else if (player != null)
                        left++;
                meTagged = game.LocalIsTagged(NetworkSystem.Instance.LocalPlayer);
            }
            Vector3 from = me.headCollider.transform.position;
            foreach (VRRig rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || rig.isLocal || (tagged > 0 && !IsTarget(game, rig)))
                    continue;
                float far = Vector3.Distance(from, rig.transform.position);
                if (closest != null && far >= meters)
                    continue;
                closest = rig;
                meters = far;
            }
        }

        private static bool IsTarget(GorillaGameManager game, VRRig rig)
        {
            return game != null && rig.Creator != null && game.LocalIsTagged(rig.Creator) != meTagged;
        }

        public static bool Direction(out float degrees)
        {
            degrees = 0f;
            GorillaTagger me = GorillaTagger.Instance;
            if (closest == null || me == null)
                return false;
            Transform head = me.headCollider.transform;
            Vector3 ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up), there = Vector3.ProjectOnPlane(closest.transform.position - head.position, Vector3.up);
            degrees = Vector3.SignedAngle(ahead, there, Vector3.up);
            return true;
        }
    }
}
