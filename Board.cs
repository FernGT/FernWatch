using System;
using System.Collections.Generic;
using UnityEngine;

namespace FernWatch
{
    internal class Person
    {
        public NetPlayer Player;
        public int Id;
        public string UserId, Name, Note;
        public Color Color, Paint;
        public bool Me;
    }

    internal static class Board
    {
        public const int PerPage = 10;
        public static readonly List<Person> People = new List<Person>();
        public static Person Target { get; private set; }
        public static int Part { get; private set; }

        private static readonly Color Orange = new Color(1f, 0.54f, 0f), Yellow = new Color(1f, 0.85f, 0f);
        private static readonly HashSet<string> Sent = new HashSet<string>();
        private static readonly Dictionary<string, float> SentAt = new Dictionary<string, float>();
        private const float NoteSeconds = 10f;
        private static string room;

        public static int Parts { get { return PartsFor(People.Count); } }

        internal static int PartsFor(int people)
        {
            return Mathf.Max(1, (people + PerPage - 1) / PerPage);
        }

        public static void Open()
        {
            Part = 0;
            Target = null;
            Look();
        }

        public static void Next()
        {
            Part = (Part + 1) % Parts;
        }

        public static Person At(int place)
        {
            int index = Part * PerPage + place;
            return index < People.Count ? People[index] : null;
        }

        public static void Pick(Person person)
        {
            Target = person;
        }

        public static bool TargetHere()
        {
            if (Target == null || !Lobby.InLobby)
                return false;
            foreach (NetPlayer player in NetworkSystem.Instance.PlayerListOthers)
                if (player != null && player.ActorNumber == Target.Id && player.UserId == Target.UserId)
                    return true;
            return false;
        }

        public static void Look()
        {
            People.Clear();
            if (!Lobby.InLobby)
                return;
            NetworkSystem net = NetworkSystem.Instance;
            if (net.RoomName != room)
            {
                room = net.RoomName;
                Sent.Clear();
                SentAt.Clear();
            }
            GorillaGameManager game = GorillaGameManager.instance;
            NetPlayer me = net.LocalPlayer, master = net.MasterClient;
            foreach (NetPlayer player in net.AllNetPlayers)
            {
                if (player == null)
                    continue;
                bool mine = me != null && player.ActorNumber == me.ActorNumber, tagged = game != null && game.LocalIsTagged(player);
                VRRig rig = RigOf(player, mine);
                Person person = new Person { Player = player, Id = player.ActorNumber, UserId = player.UserId, Me = mine };
                person.Name = mine ? "you" : Alerts.NameOf(player);
                person.Color = rig == null ? Color.gray : rig.playerColor;
                person.Paint = tagged ? Orange : Color.white;
                person.Note = !mine && JustReported(person.UserId, Time.unscaledTime) ? "reported" : master != null && master.ActorNumber == person.Id ? "master" : tagged ? "tagged" : "";
                People.Add(person);
            }
            People.Sort((a, b) => a.Id.CompareTo(b.Id));
            Part = Mathf.Min(Part, Parts - 1);
        }

        public static Color NotePaint(Person person)
        {
            return person.Note == "master" ? Yellow : person.Note == "tagged" ? Orange : (Color)Music.Soft;
        }

        private static VRRig RigOf(NetPlayer player, bool mine)
        {
            if (mine)
                return VRRig.LocalRig;
            foreach (VRRig rig in VRRigCache.ActiveRigs)
                if (rig != null && !rig.isLocal && rig.Creator != null && rig.Creator.ActorNumber == player.ActorNumber)
                    return rig;
            return null;
        }

        internal static bool JustReported(string userId, float now)
        {
            float at;
            return userId != null && SentAt.TryGetValue(userId, out at) && now - at < NoteSeconds;
        }

        public static bool Reported(Person person, GorillaPlayerLineButton.ButtonType reason)
        {
            if (person == null || Sent.Contains(person.UserId + reason))
                return person != null;
            GorillaScoreboardTotalUpdater boards = GorillaScoreboardTotalUpdater.instance;
            GorillaScoreboardTotalUpdater.PlayerReports done;
            if (boards == null || !boards.reportDict.TryGetValue(person.Id, out done))
                return false;
            return reason == GorillaPlayerLineButton.ButtonType.HateSpeech ? done.hateSpeech : reason == GorillaPlayerLineButton.ButtonType.Toxicity ? done.toxicity : done.cheating;
        }

        public static void Report(GorillaPlayerLineButton.ButtonType reason)
        {
            Person person = Target;
            if (!TargetHere() || Reported(person, reason))
                return;
            try
            {
                VRRig rig = RigOf(person.Player, false);
                string name = rig != null && !string.IsNullOrEmpty(rig.playerNameVisible) ? rig.playerNameVisible : person.Name;
                GorillaPlayerScoreboardLine.ReportPlayer(person.UserId, reason, name);
                Sent.Add(person.UserId + reason);
                SentAt[person.UserId] = Time.unscaledTime;
                TellBoards(person.Id, reason);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("The report didn't work: " + e);
            }
        }

        private static void TellBoards(int id, GorillaPlayerLineButton.ButtonType reason)
        {
            GorillaScoreboardTotalUpdater boards = GorillaScoreboardTotalUpdater.instance;
            if (boards == null)
                return;
            bool hate = reason == GorillaPlayerLineButton.ButtonType.HateSpeech, toxic = reason == GorillaPlayerLineButton.ButtonType.Toxicity, cheat = reason == GorillaPlayerLineButton.ButtonType.Cheating;
            GorillaScoreboardTotalUpdater.PlayerReports done;
            boards.reportDict.TryGetValue(id, out done);
            done.hateSpeech |= hate;
            done.toxicity |= toxic;
            done.cheating |= cheat;
            boards.reportDict[id] = done;
            foreach (GorillaPlayerScoreboardLine line in GorillaScoreboardTotalUpdater.allScoreboardLines)
            {
                if (line == null || line.playerActorNumber != id)
                    continue;
                line.reportedHateSpeech |= hate;
                line.reportedToxicity |= toxic;
                line.reportedCheating |= cheat;
                if (line.reportButton == null)
                    continue;
                line.reportButton.isOn = true;
                line.reportButton.UpdateColor();
            }
        }
    }
}
