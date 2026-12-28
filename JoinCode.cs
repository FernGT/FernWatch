using System;
using System.Reflection;
using GorillaNetworking;
using HarmonyLib;
using UnityEngine;

namespace FernWatch
{
    internal static class JoinCode
    {
        public const int Longest = 10;
        private const float WaitSeconds = 20f;

        public static string Text = "";
        public static bool Joining { get; private set; }
        public static string Note { get; private set; }

        private static readonly MethodInfo Check = AccessTools.Method(typeof(GorillaComputer), "CheckAutoBanListForRoomName");
        private static readonly FieldInfo InStump = AccessTools.Field(typeof(GorillaComputer), "playerInVirtualStump"), Limited = AccessTools.Field(typeof(GorillaComputer), "limitOnlineScreens");
        private static float started;
        private static string sent;

        public static bool Ready { get { return Text.Length > 0 && !Joining; } }
        public static string Status { get { return Note ?? (Text.Length == 0 ? "" : Text.Length + " of " + Longest); } }

        public static void Open()
        {
            Joining = false;
            Note = null;
        }

        public static void Type(char letter)
        {
            if (Joining || Text.Length >= Longest)
                return;
            Text += letter;
            Note = null;
        }

        public static void Erase()
        {
            if (Joining || Text.Length == 0)
                return;
            Text = Text.Substring(0, Text.Length - 1);
            Note = null;
        }

        public static void Join()
        {
            GorillaComputer computer = GorillaComputer.instance;
            if (!Ready)
                return;
            if (computer == null || Check == null || InStump == null || Limited == null)
            {
                Note = "couldn't join";
                return;
            }
            if (!KIDManager.HasPermissionToUseFeature(EKIDFeatures.Groups) || !KIDManager.HasPermissionToUseFeature(EKIDFeatures.Multiplayer) || (bool)Limited.GetValue(computer))
            {
                Note = "codes are blocked";
                return;
            }
            sent = ((bool)InStump.GetValue(computer) ? computer.VStumpRoomFullPrepend : "") + Text;
            computer.roomToJoin = sent;
            computer.roomFull = false;
            Joining = true;
            started = Time.unscaledTime;
            Note = "joining...";
            Check.Invoke(computer, new object[] { sent });
        }

        public static void Tick()
        {
            GorillaComputer computer = GorillaComputer.instance;
            if (!Joining || computer == null)
                return;
            string problem = Problem(computer.roomFull, computer.roomToJoin != sent, Time.unscaledTime - started);
            if (problem == null)
                return;
            Joining = false;
            Note = problem;
        }

        public static void Joined()
        {
            Joining = false;
            Note = null;
            Text = "";
        }

        private static string Problem(bool full, bool refused, float seconds)
        {
            return full ? "that lobby is full" : refused ? "code not allowed" : seconds >= WaitSeconds ? "couldn't join" : null;
        }
    }
}
