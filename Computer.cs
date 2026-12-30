using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GorillaNetworking;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using KeyCap = GorillaNetworking.GorillaKeyboardBindings;
using State = GorillaNetworking.GorillaComputer.ComputerState;

namespace FernWatch
{
    [HarmonyPatch(typeof(GorillaComputer), "PressButton")]
    internal static class ComputerKeys
    {
        private static bool Prefix(KeyCap __0)
        {
            return !Computer.Typed(__0);
        }
    }

    [HarmonyPatch(typeof(GorillaComputerTerminal), "OnEnable")]
    internal static class ComputerFinder
    {
        private static void Postfix(GorillaComputerTerminal __instance)
        {
            Computer.Found(__instance);
        }
    }

    internal static class Computer
    {
        public const int Colors = 0, Look = 1, Type = 2, Details = 3, Mods = 4;
        public const string Leaves = "LEAVES";
        public static readonly string[] Names = { "COLORS", "SCREEN", "COMMANDS", "DETAILS", "MODS" };
        public static readonly string[] Backgrounds = { Leaves, "#008080", "#000080", "#000000", "#5A5A5A", "#5B2A6E", "#7A1F2B", "#7A4A1F", "#A0487A" };
        public static readonly string[] Bars = { "#1084D0", "#2E9E3E", "#A83CC8", "#D02A4A", "#D87A10", "#555555" };
        private const float Range = 10f, MouseRange = 8f, SaveWait = 1f;

        public static bool Enabled = true, Works = true, Picture, Away, Keys;
        public static string Background = Backgrounds[0], Bar = Bars[0], Font = Fonts.Names[0], Popup;
        public static readonly int[] Mix = new int[3];
        public static int Row;

        private static readonly FieldInfo StateIndex = AccessTools.Field(typeof(GorillaComputer), "currentStateIndex"), LastKey = AccessTools.Field(typeof(GorillaComputer), "lastKeyPressTime");
        private static readonly MethodInfo Switch = AccessTools.Method(typeof(GorillaComputer), "SwitchState"), Paint = AccessTools.Method(typeof(CosmeticsController), "UpdateMonkeColor");
        private static readonly List<GorillaComputerTerminal> Terminals = new List<GorillaComputerTerminal>();
        private static readonly List<ComputerScreen> Screens = new List<ComputerScreen>();
        private static int page = -1;
        private static State openedOn;
        private static bool searched, mouseDown;
        private static float nextWord, nextSave;
        private static Texture2D picture;
        private static bool pictureTried;

        public static string PictureFile
        {
            get
            {
                string folder = Path.GetDirectoryName(Settings.FilePath), png = Path.Combine(folder, "screen.png"), jpg = Path.Combine(folder, "screen.jpg");
                return File.Exists(png) ? png : File.Exists(jpg) ? jpg : null;
            }
        }

        public static Texture2D Shown
        {
            get
            {
                if (!Picture)
                    return null;
                if (!pictureTried)
                    LoadPicture();
                return picture;
            }
        }

        public static GorillaComputer Game { get { return GorillaComputer.instance; } }
        public static int GameIndex { get { return Game.GetStateIndex(Game.currentState); } }
        public static int GameCount { get { return Mathf.Min(Game.FunctionsCount, Game.FunctionNames.Count); } }
        public static bool Menu { get { return !Game.IsScreenTextFullScreen && GameIndex >= 0; } }
        public static bool Asleep { get { return Game.currentState == State.Startup && !Game.screenText.IsFailed; } }
        public static int Page { get { return page >= 0 && Menu && Game.currentState == openedOn ? page : -1; } }
        public static bool Window { get { return Menu && !Away; } }
        public static bool CanType { get { return Window && (Page < 0 || Page == Type); } }
        public static int Selected { get { return Page >= 0 ? GameCount + page : GameIndex; } }

        public static string NameOf(int place)
        {
            return place < GameCount ? Game.FunctionNames[place].Trim() : place - GameCount < Names.Length ? Names[place - GameCount] : "";
        }

        public static void Found(GorillaComputerTerminal terminal)
        {
            if (terminal != null && !Terminals.Contains(terminal))
                Terminals.Add(terminal);
        }

        public static void Tick()
        {
            if (!Enabled)
            {
                Remove();
                return;
            }
            if (!searched)
            {
                searched = true;
                foreach (GorillaComputerTerminal terminal in UnityEngine.Object.FindObjectsByType<GorillaComputerTerminal>(FindObjectsSortMode.None))
                    Found(terminal);
            }
            GorillaTagger tagger = GorillaTagger.Instance;
            if (tagger == null || Game == null || Game.screenText == null)
                return;
            Forget();
            Commands.Tick();
            Build();

            Vector3 head = tagger.headCollider.transform.position;
            bool near = false, pressed = false, words = Time.unscaledTime >= nextWord;
            if (words)
                nextWord = Time.unscaledTime + 0.2f;
            foreach (ComputerScreen screen in Screens)
            {
                screen.Near = screen.Root.activeInHierarchy && Vector3.Distance(head, screen.Root.transform.position) < Range;
                if (!screen.Near)
                    continue;
                near = true;
                screen.Refresh(words);
                pressed |= screen.Panel.Touch(tagger, 0, tagger.leftHandTriggerCollider) | screen.Panel.Touch(tagger, 1, tagger.rightHandTriggerCollider);
            }
            pressed |= Click(near);
            if (!pressed)
                return;
            nextWord = 0f;
            Wake();
        }

        public static void Remove()
        {
            foreach (ComputerScreen screen in Screens)
                screen.Remove();
            Screens.Clear();
            page = -1;
            Popup = null;
            Away = false;
            searched = false;
        }

        private static void Build()
        {
            for (int i = Screens.Count - 1; i >= 0; i--)
                if (Screens[i].Root == null || Screens[i].Terminal == null)
                    Screens.RemoveAt(i);
            for (int i = Terminals.Count - 1; i >= 0; i--)
            {
                GorillaComputerTerminal terminal = Terminals[i];
                Terminals.RemoveAt(i);
                if (terminal == null || Screens.Exists(screen => screen.Terminal == terminal))
                    continue;
                if (terminal.myScreenText == null || terminal.myFunctionText == null || terminal.monitorMesh == null || !ComputerScreen.Fits(terminal))
                {
                    Plugin.Log.LogInfo("Left the computer " + terminal.name + " alone, its monitor is different");
                    continue;
                }
                Screens.Add(new ComputerScreen(terminal));
            }
        }

        private static void Forget()
        {
            if (page < 0)
                return;
            State now = Game.currentState;
            if (Game.screenText.IsFailed || now != openedOn && now != State.Loading)
                page = -1;
        }

        public static bool Typed(KeyCap key)
        {
            if (!Enabled || !Works || !Screens.Exists(screen => screen.Root != null && screen.Near))
                return false;
            try
            {
                Forget();
                GorillaComputer game = Game;
                nextWord = 0f;
                if (key == KeyCap.none || !Menu)
                    return false;
                Popup = null;
                Away = false;
                if (Page < 0)
                {
                    if (key == KeyCap.down && GameIndex == LastGame())
                        Open(0);
                    else if (key == KeyCap.up && GameIndex == FirstGame())
                        Open(Names.Length - 1);
                    else
                        return false;
                    Wake();
                    return true;
                }
                if (key == KeyCap.messages)
                {
                    page = -1;
                    return false;
                }
                Wake();
                if (key == KeyCap.up || key == KeyCap.down)
                    Step(key == KeyCap.up ? -1 : 1);
                else
                    Press(key);
                return true;
            }
            catch (Exception e)
            {
                Works = false;
                page = -1;
                Plugin.Log.LogError("Computer turned off after an error: " + e);
                return false;
            }
        }

        private static void Wake()
        {
            if (LastKey != null && Game != null)
                LastKey.SetValue(Game, Time.time);
        }

        private static int LastGame()
        {
            int last = GameCount - 1;
            return last > 0 && Game.GetState(last) == State.Time ? last - 1 : last;
        }

        private static int FirstGame()
        {
            return Game.GetState(0) == State.Time ? 1 : 0;
        }

        private static void Step(int way)
        {
            int next = page + way;
            if (next >= 0 && next < Names.Length)
                Open(next);
            else
                Go(way < 0 ? LastGame() : FirstGame());
        }

        public static void Move(int way)
        {
            if (Page >= 0)
                Step(way);
            else if (!Menu)
                return;
            else if (way > 0 && GameIndex == LastGame())
                Open(0);
            else if (way < 0 && GameIndex == FirstGame())
                Open(Names.Length - 1);
            else
                Game.PressButton(way < 0 ? KeyCap.up : KeyCap.down);
        }

        public static void Send(KeyCap key)
        {
            Game.PressButton(key);
        }

        public static void Jump(int place)
        {
            Popup = null;
            Away = false;
            if (!Menu || place < 0 || place >= GameCount + Names.Length || place == Selected)
                return;
            if (place < GameCount)
                Go(place);
            else
                Open(place - GameCount);
        }

        private static void Open(int wanted)
        {
            openedOn = Game.currentState;
            page = wanted;
            if (wanted == Colors)
                ReadMix();
            if (wanted == Look)
                pictureTried = false;
        }

        private static void Go(int index)
        {
            page = -1;
            if (StateIndex == null || Switch == null)
                return;
            StateIndex.SetValue(Game, index);
            Switch.Invoke(Game, new object[] { Game.GetState(index), true });
            Game.UpdateScreen();
        }

        private static void Press(KeyCap key)
        {
            int number = (int)key;
            char letter = number < 10 ? (char)('0' + number) : key >= KeyCap.A && key <= KeyCap.Z ? (char)('A' + (key - KeyCap.A)) : '\0';
            if (page == Colors)
            {
                if (number < 10)
                    Mix[Row] = number;
                else if (key == KeyCap.option1 || key == KeyCap.option2 || key == KeyCap.option3)
                    Row = key - KeyCap.option1;
                else if (key == KeyCap.enter)
                    SaveMix();
            }
            else if (page == Look)
            {
                if (number >= 1 && number <= Backgrounds.Length)
                    Background = Backgrounds[number - 1];
                else if (key == KeyCap.option1)
                    Bar = ComputerMenu.After(Bars, Bar);
                else if (key == KeyCap.option2)
                    FlipPicture();
                else if (key == KeyCap.option3)
                    Font = Fonts.Next(Font, 1);
            }
            else if (page == Type)
            {
                if (letter != '\0')
                    Commands.Type(letter);
                else if (key == KeyCap.option3)
                    Commands.Type(' ');
                else if (key == KeyCap.delete)
                    Commands.Erase();
                else if (key == KeyCap.enter)
                    Commands.Run();
            }
        }

        public static Color Read(string hex)
        {
            Color color;
            return ColorUtility.TryParseHtmlString(hex, out color) ? color : Color.black;
        }

        public static string Write(float red, float green, float blue)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(new Color(red, green, blue));
        }

        public static void FlipPicture()
        {
            Picture = !Picture;
            pictureTried = false;
        }

        private static void LoadPicture()
        {
            pictureTried = true;
            if (picture != null)
                UnityEngine.Object.Destroy(picture);
            picture = null;
            string file = PictureFile;
            if (file == null)
                return;
            Texture2D made = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            made.ignoreMipmapLimit = true;
            try
            {
                if (ImageConversion.LoadImage(made, File.ReadAllBytes(file)))
                {
                    made.wrapMode = TextureWrapMode.Clamp;
                    picture = made;
                    return;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Your screen picture: " + e.Message);
            }
            UnityEngine.Object.Destroy(made);
        }

        private static int Saved(int part)
        {
            return Mathf.Clamp(Mathf.RoundToInt(PlayerPrefs.GetFloat(part == 0 ? "redValue" : part == 1 ? "greenValue" : "blueValue") * 9f), 0, 9);
        }

        private static void ReadMix()
        {
            for (int i = 0; i < 3; i++)
                Mix[i] = Saved(i);
        }

        public static bool MixChanged { get { return Mix[0] != Saved(0) || Mix[1] != Saved(1) || Mix[2] != Saved(2); } }
        public static bool CanSave { get { return MixChanged && Time.unscaledTime >= nextSave; } }

        public static bool SaveMix()
        {
            if (!CanSave || Paint == null || CosmeticsController.instance == null)
                return false;
            nextSave = Time.unscaledTime + SaveWait;
            Paint.Invoke(CosmeticsController.instance, new object[] { new Vector3(Mix[0] / 9f, Mix[1] / 9f, Mix[2] / 9f), true });
            return true;
        }

        private static bool Click(bool near)
        {
            Mouse mouse = Mouse.current;
            bool down = mouse != null && mouse.leftButton.isPressed, started = down && !mouseDown;
            mouseDown = down;
            if (!down)
                foreach (ComputerScreen screen in Screens)
                    screen.Panel.Unclick();
            if (!near || mouse == null || Keyboard.current == null || !Keyboard.current.xKey.isPressed || Watch.OnComputer || Shork.OnMouse)
                return false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (!started || StumpTv.Eye() == null || PortableTv.OnMouse)
                return false;

            Ray ray = StumpTv.Eye().ScreenPointToRay(mouse.position.ReadValue());
            float best = MouseRange, hit;
            ComputerScreen on = null;
            PanelButton button = null, under;
            foreach (ComputerScreen screen in Screens)
                if (screen.Near && screen.Panel.Aim(ray, out hit, out under) && hit < best)
                {
                    best = hit;
                    on = screen;
                    button = under;
                }
            if (button == null || PortableTv.Aim(ray, out hit, out under) && hit < best || Physics.Raycast(ray, best - 0.05f, StumpTv.Walls, QueryTriggerInteraction.Ignore))
                return false;
            on.Panel.Click(button);
            return true;
        }
    }
}
