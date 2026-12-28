using UnityEngine;

namespace FernWatch
{
    internal static class WatchTimer
    {
        private static float kept, since;
        public static bool Running { get; private set; }
        public static float Seconds { get { return kept + (Running ? Time.realtimeSinceStartup - since : 0f); } }

        public static void StartOrPause()
        {
            kept = Seconds;
            since = Time.realtimeSinceStartup;
            Running = !Running;
        }

        public static void Reset()
        {
            kept = 0f;
            Running = false;
        }
    }

    internal static class Survival
    {
        public static float Best;
        public static float Current { get; private set; }
        public static float Last { get; private set; }
        private static bool running;
        private static float started, nextLook;

        public static void Tick()
        {
            if (Time.unscaledTime < nextLook)
                return;
            nextLook = Time.unscaledTime + 0.1f;
            GorillaGameManager game = GorillaGameManager.instance;
            NetworkSystem net = NetworkSystem.Instance;
            bool playing = game != null && Lobby.InLobby && net.LocalPlayer != null;
            bool someone = false;
            if (playing)
                foreach (NetPlayer player in net.AllNetPlayers)
                    someone |= player != null && game.LocalIsTagged(player);
            Step(playing, someone, playing && game.LocalIsTagged(net.LocalPlayer), Time.realtimeSinceStartup);
        }

        internal static void Step(bool playing, bool someoneTagged, bool meTagged, float now)
        {
            bool surviving = playing && someoneTagged && !meTagged;
            if (surviving && !running)
                started = now;
            if (surviving)
                Current = now - started;
            else if (running && playing)
            {
                Last = Current = now - started;
                Best = Mathf.Max(Best, Last);
            }
            else if (!playing)
                Current = 0f;
            running = surviving;
        }
    }
}
