using System.Collections.Generic;
using UnityEngine;

namespace FernWatch
{
    internal class Alert
    {
        public string Text;
        public Color Color;
    }

    internal static class Alerts
    {
        public static bool Enabled = true, Buzz = true, Players = true, MyLobby = true, Master = true, Tagged = true;
        public const float MinSeconds = 1f, MaxSeconds = 10f;
        public static float Seconds = 4f;

        private const float Hurry = 1.5f;
        private const int MostWaiting = 6;
        private static readonly Color Green = new Color(0f, 0.9f, 0f), Red = new Color(1f, 0.25f, 0.2f),
            Yellow = new Color(1f, 0.85f, 0f), Orange = new Color(1f, 0.54f, 0f);

        private static readonly List<Alert> Waiting = new List<Alert>();
        private static float shownAt;
        public static Alert Now { get; private set; }

        public static void Tick()
        {
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + 0.25f;
                Look();
            }
            Step(Time.unscaledTime);
        }

        internal static void Step(float now)
        {
            if (!Enabled)
            {
                Waiting.Clear();
                Now = null;
                return;
            }
            if (Now != null && now - shownAt < (Waiting.Count > 0 ? Mathf.Min(Hurry, Seconds) : Seconds))
                return;
            Now = null;
            if (Waiting.Count == 0)
                return;
            Now = Waiting[0];
            Waiting.RemoveAt(0);
            shownAt = now;
        }

        internal static void Show(bool wanted, string text, Color color)
        {
            if (!Enabled || !wanted)
                return;
            if (Waiting.Count == MostWaiting)
                Waiting.RemoveAt(0);
            Waiting.Add(new Alert { Text = text, Color = color });
        }

        private static readonly Dictionary<int, string> Names = new Dictionary<int, string>();
        private static readonly HashSet<int> Here = new HashSet<int>();
        private static readonly List<int> Gone = new List<int>();
        private static string room;
        private static bool ready, wasTagged;
        private static int master;
        private static float nextLook;

        private static void Look()
        {
            NetworkSystem net = NetworkSystem.Instance;
            string now = net != null && net.InRoom ? net.RoomName : null;
            if (now != room)
            {
                if (room != null && ready)
                    Show(MyLobby, "you left " + room, Red);
                room = now;
                ready = false;
                nextLook = Time.unscaledTime + 1f;
                return;
            }
            if (room == null || net.LocalPlayer == null)
                return;

            GorillaGameManager game = GorillaGameManager.instance;
            bool tagged = game != null && game.LocalIsTagged(net.LocalPlayer);
            int newMaster = net.MasterClient != null ? net.MasterClient.ActorNumber : master;

            if (!ready)
            {
                Names.Clear();
                foreach (NetPlayer player in net.PlayerListOthers)
                    if (player != null)
                        Names[player.ActorNumber] = NameOf(player);
                int count = Names.Count + 1;
                Show(MyLobby, "you joined " + room + " (" + count + (count == 1 ? " player)" : " players)"), Yellow);
                if (net.IsMasterClient)
                    Show(Master, "you're the lobby master", Orange);
                master = newMaster;
                wasTagged = tagged;
                ready = true;
                return;
            }

            Here.Clear();
            foreach (NetPlayer player in net.PlayerListOthers)
            {
                if (player == null)
                    continue;
                int id = player.ActorNumber;
                Here.Add(id);
                if (!Names.ContainsKey(id))
                    Show(Players, NameOf(player) + " joined", Green);
                Names[id] = NameOf(player);
            }
            Gone.Clear();
            foreach (int id in Names.Keys)
                if (!Here.Contains(id))
                    Gone.Add(id);
            foreach (int id in Gone)
            {
                Show(Players, Names[id] + " left", Red);
                Names.Remove(id);
            }

            if (newMaster != master)
            {
                master = newMaster;
                string name;
                if (net.IsMasterClient)
                    Show(Master, "you're the lobby master now!", Orange);
                else if (Names.TryGetValue(master, out name))
                    Show(Master, name + " is the lobby master now", Orange);
            }

            if (tagged != wasTagged && game != null)
            {
                wasTagged = tagged;
                Show(Tagged, tagged ? "you got tagged" : "you're not tagged anymore", tagged ? Orange : Green);
            }
        }

        internal static string NameOf(NetPlayer player)
        {
            string name = player.SanitizedNickName;
            if (string.IsNullOrEmpty(name))
                name = player.NickName;
            if (string.IsNullOrEmpty(name))
                return "someone";
            return name.Length > 14 ? name.Substring(0, 14) : name;
        }
    }
}
