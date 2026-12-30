using System;
using System.Collections.Generic;

namespace FernWatch
{
    internal static class Commands
    {
        public const int Lines = 12;
        private const int Longest = 32;
        private static readonly List<string> Log = new List<string> { "type HELP and press enter" };
        private static string typed = "", joining;

        public static string Screen(bool blink, int most = Lines)
        {
            int skip = Math.Max(0, Log.Count - most);
            return string.Join("\n", Log.GetRange(skip, Log.Count - skip).ToArray()) + "\n> " + typed + (blink ? "_" : "");
        }

        public static void Type(char letter)
        {
            if (typed.Length < Longest && (letter != ' ' || typed.Length > 0 && !typed.EndsWith(" ")))
                typed += letter;
        }

        public static void Erase()
        {
            if (typed.Length > 0)
                typed = typed.Substring(0, typed.Length - 1);
        }

        public static void Enter(string line)
        {
            typed = line;
            Run();
        }

        public static void Run()
        {
            string line = typed.Trim();
            typed = "";
            if (line.Length == 0)
                return;
            Say("> " + line);
            string[] words = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string answer = Do(words[0], words);
            if (answer != null)
                Say(answer);
        }

        public static void Tick()
        {
            if (joining == null)
                return;
            JoinCode.Tick();
            if (Lobby.InLobby && NetworkSystem.Instance.RoomName.EndsWith(joining, StringComparison.OrdinalIgnoreCase))
            {
                JoinCode.Joined();
                Say("joined " + joining);
                joining = null;
            }
            else if (!JoinCode.Joining)
            {
                Say(JoinCode.Note ?? "couldn't join");
                joining = null;
            }
        }

        private static void Say(string text)
        {
            Log.AddRange(text.Split(new[] { '\n' }));
            if (Log.Count > Lines)
                Log.RemoveRange(0, Log.Count - Lines);
        }

        private static string Do(string word, string[] words)
        {
            int[] mix;
            switch (word)
            {
                case "HELP":
                    return "JOIN CODE    LEAVE    FPS\nSETCOLOR 9 0 0  (ur monke, 0 to 9)\nSETBG 0 128 128  (or SETBG LEAVES)\nSETBAR 16 132 208  (the bar on top)\nPLAY  PAUSE  SKIP  BACK  (ur music)\nTIMER    TIMER RESET    TV\nFONT  (the next font)    CLEAR";
                case "CLEAR":
                    Log.Clear();
                    return null;
                case "FPS":
                    return Fps.Now + " fps";
                case "JOIN":
                    return Join(words);
                case "LEAVE":
                    if (!Lobby.InLobby)
                        return "ur not in a lobby";
                    Lobby.Disconnect();
                    return "leaving...";
                case "SETCOLOR":
                    if (!Numbers(words, 9, out mix))
                        return "like this: SETCOLOR 9 0 0";
                    mix.CopyTo(Computer.Mix, 0);
                    return !Computer.MixChanged ? "ur already that color" : Computer.SaveMix() ? "ur monke changed color" : "wait a sec and try again";
                case "SETBG":
                    if (words.Length == 2 && words[1] == Computer.Leaves)
                    {
                        Computer.Background = Computer.Leaves;
                        return "leaves are back";
                    }
                    if (!Numbers(words, 255, out mix))
                        return "like this: SETBG 0 128 128";
                    Computer.Background = Computer.Write(mix[0] / 255f, mix[1] / 255f, mix[2] / 255f);
                    return "new background";
                case "SETBAR":
                    if (!Numbers(words, 255, out mix))
                        return "like this: SETBAR 16 132 208";
                    Computer.Bar = Computer.Write(mix[0] / 255f, mix[1] / 255f, mix[2] / 255f);
                    return "new bar color";
                case "FONT":
                    Computer.Font = words.Length > 1 && Array.IndexOf(Fonts.Names, words[1]) >= 0 ? words[1] : Fonts.Next(Computer.Font, 1);
                    return "font: " + Computer.Font;
                case "PLAY":
                case "PAUSE":
                    if (Music.Song == null)
                        return "nothing is playing on ur pc";
                    if (Music.Song.Playing != (word == "PLAY"))
                        Music.Press(1);
                    return word == "PLAY" ? "playing" : "paused";
                case "SKIP":
                case "BACK":
                    if (Music.Song == null)
                        return "nothing is playing on ur pc";
                    Music.Press(word == "SKIP" ? 2 : 0);
                    return "okay";
                case "TIMER":
                    if (words.Length > 1 && words[1] == "RESET")
                        WatchTimer.Reset();
                    else
                        WatchTimer.StartOrPause();
                    return "timer " + (WatchTimer.Running ? "running" : "stopped") + " at " + Music.Clock(WatchTimer.Seconds);
                case "TV":
                    if (!PortableTv.Out)
                        return "the little tv is on its desk";
                    PortableTv.Home();
                    return "the little tv is back on its desk";
                default:
                    return "i don't know " + word + ", try HELP";
            }
        }

        private static string Join(string[] words)
        {
            if (words.Length != 2 || words[1].Length > JoinCode.Longest)
                return "like this: JOIN FERN123";
            if (Lobby.InLobby)
                return "LEAVE this lobby first";
            if (JoinCode.Joining)
                return "already joining one";
            JoinCode.Open();
            JoinCode.Text = words[1];
            JoinCode.Join();
            if (!JoinCode.Joining)
                return JoinCode.Note;
            joining = words[1];
            return "joining " + joining + "...";
        }

        internal static bool Numbers(string[] words, int most, out int[] mix)
        {
            mix = new int[3];
            if (words.Length != 4)
                return false;
            for (int i = 0; i < 3; i++)
                if (!int.TryParse(words[i + 1], out mix[i]) || mix[i] < 0 || mix[i] > most)
                    return false;
            return true;
        }
    }
}
