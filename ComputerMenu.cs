using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using KeyCap = GorillaNetworking.GorillaKeyboardBindings;

namespace FernWatch
{
    internal class Choice
    {
        public string Label;
        public bool On = true;
        public Action Press;

        public Choice(string label, Action press)
        {
            Label = label;
            Press = press;
        }
    }

    internal static class ComputerMenu
    {
        public const string Start = "Start";
        public const int Most = 7, Slots = 5;
        public static readonly string[] Bar = { "File", "View", "Music", "Help" };
        private static readonly Regex Tags = new Regex("<[^>]*>"), Colored = new Regex("<color=([^>]*)>", RegexOptions.IgnoreCase);
        private static readonly Regex Option = new Regex(@"OPTION\s*([1-4])(?:\s*(?:=|:|FOR|TO)\s*([^.,:\n]+))?", RegexOptions.IgnoreCase);
        private static readonly Regex Filler = new Regex(@"^(?:use|enable|turn)\s+|\s+from the current room$|\s+= *$", RegexOptions.IgnoreCase);

        public static List<Choice> Items(string name)
        {
            List<Choice> items = new List<Choice>();
            if (name == Start)
            {
                for (int i = 0; i < Computer.Names.Length; i++)
                {
                    int place = i;
                    items.Add(new Choice(Nice(Computer.Names[i]), () => Computer.Jump(Computer.GameCount + place)));
                }
                items.Add(new Choice("Show desktop", () => Computer.Away = true));
                items.Add(Leave());
            }
            else if (name == "File")
            {
                items.Add(Leave());
                items.Add(new Choice("Close", () => Computer.Away = true));
            }
            else if (name == "View")
            {
                items.Add(new Choice("Next wallpaper", () => Computer.Background = After(Computer.Backgrounds, Computer.Background)));
                items.Add(new Choice("Next bar color", () => Computer.Bar = After(Computer.Bars, Computer.Bar)));
                items.Add(new Choice("Next font", () => Computer.Font = Fonts.Next(Computer.Font, 1)));
                items.Add(new Choice("My picture: " + (Computer.Picture ? "on" : "off"), Computer.FlipPicture));
            }
            else if (name == "Music")
            {
                bool song = Music.Song != null;
                items.Add(new Choice(song && Music.Song.Playing ? "Pause" : "Play", () => Music.Press(1)) { On = song });
                items.Add(new Choice("Next song", () => Music.Press(2)) { On = song });
                items.Add(new Choice("Last song", () => Music.Press(0)) { On = song });
            }
            else if (name == "Help")
            {
                items.Add(new Choice("All commands", ShowHelp));
                items.Add(new Choice("About", () => Computer.Jump(Computer.GameCount + Computer.Details)));
            }
            return items;
        }

        private static Choice Leave()
        {
            return new Choice("Leave lobby", Lobby.Disconnect) { On = Lobby.InLobby };
        }

        private static void ShowHelp()
        {
            Computer.Jump(Computer.GameCount + Computer.Type);
            Commands.Enter("HELP");
        }

        public static string After(string[] all, string now)
        {
            return all[(Array.IndexOf(all, now) + 1) % all.Length];
        }

        public static List<Choice> Typing()
        {
            return new List<Choice>
            {
                new Choice("Run", () => Computer.Send(KeyCap.enter)),
                new Choice("Space", () => Computer.Send(KeyCap.option3)),
                new Choice("Erase", () => Computer.Send(KeyCap.delete)),
                new Choice("Help", () => Commands.Enter("HELP")),
                new Choice("Clear", () => Commands.Enter("CLEAR"))
            };
        }

        public static List<Choice> Read(string text)
        {
            string plain = Tags.Replace(text ?? "", "");
            List<Choice> found = new List<Choice>();
            string[] labels = new string[5];
            foreach (Match match in Option.Matches(plain))
            {
                int number = match.Groups[1].Value[0] - '0';
                string label = match.Groups[2].Value.Trim();
                while (Filler.IsMatch(label))
                    label = Filler.Replace(label, "").Trim();
                if (string.IsNullOrEmpty(labels[number]))
                    labels[number] = label;
            }
            bool enter = Regex.IsMatch(plain, @"\bENTER\b", RegexOptions.IgnoreCase);
            bool any = enter || Array.Exists(labels, label => label != null);
            if (enter || !any)
                found.Add(new Choice(Regex.IsMatch(plain, @"\bENTER TO JOIN\b", RegexOptions.IgnoreCase) ? "Join" : "Enter", () => Computer.Send(KeyCap.enter)));
            for (int i = 1; i <= 4; i++)
            {
                if (any ? labels[i] == null : i == 4)
                    continue;
                KeyCap key = i == 4 ? KeyCap.option4 : KeyCap.option1 + (i - 1);
                found.Add(new Choice(string.IsNullOrEmpty(labels[i]) ? "Option " + i : Nice(labels[i]), () => Computer.Send(key)));
            }
            return found;
        }

        public static string Nice(string name)
        {
            name = name.Trim();
            return name.Length < 2 ? name : char.ToUpperInvariant(name[0]) + name.Substring(1).ToLowerInvariant();
        }

        public static string Readable(string text, bool tight = false)
        {
            text = text ?? "";
            if (tight)
                text = Regex.Replace(text, @"\s*\n\s*", "\n");
            return Colored.Replace(text, match => match.Groups[1].Value.Trim('"').ToLowerInvariant() == "red" ? "<color=#A00000>" : "<color=#000090>");
        }
    }
}
