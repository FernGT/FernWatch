using System;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FernWatch
{
    internal enum Wrist { Left, Right }

    internal static class Watch
    {
        public const float MinSize = 60f, MaxSize = 200f;
        public static bool Works = true;
        public static float Size = 100f;
        public static Wrist Wrist = Wrist.Left;
        public static bool Understood;

        private const float FaceW = 640f, FaceH = 480f, Pixel = 0.000165f;
        private const float ScreenOut = 0.021f;

        private static readonly Rect TimeBox = new Rect(24f, 24f, 308f, 68f), LogoBox = new Rect(348f, 10f, 276f, 92f), AlertBox = new Rect(0f, -84f, 640f, 76f);
        private static readonly Rect LowLeft = new Rect(20f, 304f, 194f, 156f), LowMiddle = new Rect(223f, 304f, 194f, 156f), LowRight = new Rect(426f, 304f, 194f, 156f);
        private static readonly Rect CoverBox = new Rect(27f, 115f, 126f, 126f), TitleBox = new Rect(176f, 108f, 440f, 80f), ArtistBox = new Rect(176f, 188f, 440f, 50f),
            Track = new Rect(26f, 266f, 444f, 18f), TrackTouch = new Rect(18f, 250f, 460f, 50f), LeftBox = new Rect(486f, 250f, 136f, 50f);
        private static readonly Rect StopwatchBox = new Rect(32f, 110f, 576f, 88f), RoundBox = new Rect(18f, 210f, 296f, 88f), BestBox = new Rect(326f, 210f, 296f, 88f);
        private static readonly Rect CodeBox = new Rect(32f, 112f, 302f, 48f), PlayersButton = new Rect(356f, 106f, 266f, 58f), PlayersBox = new Rect(414f, 112f, 198f, 46f), MasterBox = new Rect(24f, 168f, 592f, 42f),
            TagsBox = new Rect(24f, 210f, 592f, 42f), LookingBox = new Rect(24f, 256f, 392f, 42f), ArrowBox = new Rect(48f, 332f, 100f, 100f),
            NameBox = new Rect(190f, 312f, 226f, 58f), DistanceBox = new Rect(190f, 374f, 226f, 80f);
        private const float CellX = 18f, CellY = 106f, CellStepX = 308f, CellStepY = 120f;

        private const float LeftX = 18f, RightX = 326f, HalfW = 296f, WideW = 604f, RowH = 112f, Row1 = 106f, Row2 = 226f, Row3 = 346f;
        private static readonly Color Yellow = new Color32(255, 212, 0, 255), Gray = new Color32(119, 119, 119, 255);

        private class Label
        {
            public TextMeshPro Text;
            public Func<string> Read;
            public Func<Color> Paint;
        }

        private class Key
        {
            public Rect Box;
            public Renderer Face;
            public Func<bool, string> Art;
            public Action<Vector2> Press;
            public Func<bool> Works = () => true;
        }

        private class Page
        {
            public Transform Root;
            public readonly List<Label> Labels = new List<Label>();
            public readonly List<Key> Keys = new List<Key>();
            public Action Refresh = delegate { };
        }

        private static GameObject watch, original;
        private static Transform face, alert, screen;
        private static Camera computer;
        private static bool onComputer, clicking;
        private static Wrist builtFor;
        private static readonly List<Page> Pages = new List<Page>();
        private static Page always, help, update, board, report, keys, opened;
        private static int page;
        private static TextMeshPro alertText;
        private static Renderer alertStripe;
        private static Key touched;
        private static float nextSearch, nextTap, nextWord, nextList;
        private static Alert shownAlert;
        private static TMP_FontAsset font;
        private static bool fontTried;

        public static bool OnComputer { get { return onComputer; } }

        public static void Tick()
        {
            if (!Works)
            {
                Remove();
                return;
            }
            if (watch == null || face == null || builtFor != Wrist)
                Remove();
            if (watch == null && !Build())
                return;
            bool show = builtFor == Wrist.Right || !original.activeSelf;
            if (watch.activeSelf != show)
                watch.SetActive(show);
            Keyboard keyboard = Keyboard.current;
            HoldUp(keyboard != null && keyboard.zKey.isPressed);
            if (!show && !onComputer)
                return;
            if (onComputer)
                FitScreen();
            else
                face.localScale = Vector3.one * (Size / 100f);

            bool words = Time.unscaledTime >= nextWord;
            if (words)
                nextWord = Time.unscaledTime + 0.2f;
            Refresh(always, words);
            Refresh(Current, words);
            if (help.Root.gameObject.activeSelf == Understood)
                help.Root.gameObject.SetActive(!Understood);
            Refresh(help, words);
            bool asking = Understood && Updates.Asking;
            if (update.Root.gameObject.activeSelf != asking)
                update.Root.gameObject.SetActive(asking);
            Refresh(update, words);
            ShowAlert();
            ControllerInputPoller input = ControllerInputPoller.instance;
            bool holding = input != null && input.leftControllerPrimaryButton || keyboard != null && keyboard.xKey.isPressed;
            if (onComputer)
                Click(holding);
            else if (holding)
                Touch();
            else
                touched = null;
        }

        private static void HoldUp(bool wanted)
        {
            if (wanted && computer == null)
                computer = FindComputer();
            wanted = wanted && computer != null;
            if (wanted == onComputer)
                return;
            onComputer = wanted;
            clicking = true;
            touched = null;
            face.SetParent(wanted ? computer.transform : screen, false);
            face.localPosition = new Vector3(0f, 0f, ScreenOut);
            face.localRotation = wanted ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
        }

        private static void FitScreen()
        {
            const float distance = 0.5f;
            float tall = FaceH - AlertBox.y;
            float high = 2f * distance * Mathf.Tan(computer.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float size = Mathf.Min(high * 0.6f / (tall * Pixel), high * computer.aspect * 0.9f / (FaceW * Pixel));
            face.localScale = Vector3.one * size;
            face.localPosition = new Vector3(0f, AlertBox.y / 2f * Pixel * size, distance);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        internal static Camera FindComputer()
        {
            GameObject shoulder = GameObject.Find("Player Objects/Third Person Camera/Shoulder Camera");
            if (shoulder == null)
                shoulder = GameObject.Find("Shoulder Camera");
            Camera found = shoulder == null ? null : shoulder.GetComponent<Camera>();
            return found != null ? found : Camera.main;
        }

        private static void Click(bool holding)
        {
            Mouse mouse = Mouse.current;
            bool down = mouse != null && mouse.leftButton.isPressed, started = down && !clicking;
            clicking = down;
            if (!down || !holding)
                touched = null;
            if (!started || !holding)
                return;
            Ray ray = computer.ScreenPointToRay(mouse.position.ReadValue());
            float hit;
            if (!new Plane(-face.forward, face.position).Raycast(ray, out hit))
                return;
            Vector2 at = ToPixels(face.InverseTransformPoint(ray.GetPoint(hit)));
            touched = Reach(at);
            if (touched == null)
                return;
            touched.Press(at);
            nextWord = 0f;
        }

        private static Vector2 ToPixels(Vector3 at)
        {
            return new Vector2(at.x / Pixel + FaceW / 2f, FaceH / 2f - at.y / Pixel);
        }

        private static Key Reach(Vector2 at)
        {
            return !Understood ? Under(help, at) : Updates.Asking ? Under(update, at) : Under(always, at) ?? Under(Current, at);
        }

        public static void Remove()
        {
            if (watch != null)
                UnityEngine.Object.Destroy(watch);
            if (face != null)
                UnityEngine.Object.Destroy(face.gameObject);
            watch = null;
            face = null;
            onComputer = false;
            touched = null;
            opened = null;
            shownAlert = null;
            Pages.Clear();
        }

        private static void Refresh(Page shown, bool words)
        {
            shown.Refresh();
            foreach (Key key in shown.Keys)
                if (key.Face != null)
                    Show(key.Face, key.Art(touched == key));
            if (words)
                foreach (Label label in shown.Labels)
                {
                    label.Text.text = label.Read();
                    if (label.Paint != null)
                        label.Text.color = label.Paint();
                }
        }

        private static Page Current { get { return opened ?? Pages[page]; } }

        private static void Turn()
        {
            Current.Root.gameObject.SetActive(false);
            opened = null;
            page = (page + 1) % Pages.Count;
            Pages[page].Root.gameObject.SetActive(true);
            nextWord = 0f;
        }

        private static void Open(Page wanted)
        {
            Current.Root.gameObject.SetActive(false);
            opened = wanted;
            Current.Root.gameObject.SetActive(true);
            nextWord = 0f;
        }

        private static void ShowAlert()
        {
            Alert now = Alerts.Now;
            if (alert.gameObject.activeSelf != (now != null))
                alert.gameObject.SetActive(now != null);
            if (now == null || now == shownAlert)
                return;
            shownAlert = now;
            alertText.text = now.Text;
            alertStripe.material.color = now.Color;
            GorillaTagger tagger = GorillaTagger.Instance;
            if (Alerts.Buzz && tagger != null)
                tagger.StartVibration(builtFor == Wrist.Left, tagger.tapHapticStrength / 2f, tagger.tapHapticDuration);
        }

        private static void Touch()
        {
            GorillaTagger tagger = GorillaTagger.Instance;
            bool leftFinger = builtFor == Wrist.Right;
            GameObject tip = tagger == null ? null : leftFinger ? tagger.leftHandTriggerCollider : tagger.rightHandTriggerCollider;
            if (tip == null)
                return;
            Vector3 finger = face.InverseTransformPoint(tip.transform.position);
            Vector2 at = ToPixels(finger);
            float depth = finger.z * Size / 100f;
            bool close = depth > -0.025f && depth < 0.04f;
            Key now = close ? Reach(at) : null;

            if (now == null)
                touched = null;
            if (now == null || touched != null)
                return;
            touched = now;
            if (Time.unscaledTime < nextTap)
                return;
            nextTap = Time.unscaledTime + (opened == keys ? 0.12f : 0.35f);
            tagger.StartVibration(leftFinger, tagger.tapHapticStrength / 2f, tagger.tapHapticDuration);
            now.Press(at);
            nextWord = 0f;
        }

        private static Key Under(Page shown, Vector2 at)
        {
            foreach (Key key in shown.Keys)
                if (key.Box.Contains(at) && key.Works())
                    return key;
            return null;
        }

        private static void BuildPages()
        {
            always = new Page { Root = face };
            Write(always, TimeBox, () => DateTime.Now.ToShortTimeString(), Music.Led, true);
            Add(always, LogoBox, down => "watch:logo:" + page, at => Turn()).Face.transform.localPosition += new Vector3(0f, 0f, -0.0006f);

            Page music = NewPage("watch:face:music");
            Renderer cover = Picture(music.Root, "music:nocover", CoverBox, 0.0006f);
            Transform played = Bar(music);
            Write(music, TitleBox, () => Music.Title, Color.white, true, TextAlignmentOptions.MidlineLeft).fontStyle |= FontStyles.Italic;
            Write(music, ArtistBox, () => Music.Artist, Music.Soft, false, TextAlignmentOptions.MidlineLeft);
            Write(music, LeftBox, () => Music.Left, Music.Led, true);
            music.Keys.Add(new Key { Box = TrackTouch, Works = () => Music.Song != null && Music.Song.CanSeek && Music.Song.Length > 0.0, Press = at => Media.Seek(Mathf.Clamp01((at.x - Track.x) / Track.width)) });
            Rect[] low = { LowLeft, LowMiddle, LowRight };
            for (int i = 0; i < low.Length; i++)
            {
                int button = i;
                Add(music, low[i], down => "watch:" + Music.Icon(button) + (down ? ":down" : ""), at => Music.Press(button));
            }
            music.Refresh = delegate
            {
                ShowCover(cover);
                Fill(played, Track, Music.Part);
            };

            Page timer = NewPage("watch:face:timer");
            TextMeshPro stopwatch = Write(timer, StopwatchBox, () => Tenths(WatchTimer.Seconds), Music.Led, true);
            timer.Refresh = delegate { stopwatch.text = Tenths(WatchTimer.Seconds); };
            Reading(timer, RoundBox, "this round", () => Survived(Survival.Current));
            Reading(timer, BestBox, "best", () => Survived(Mathf.Max(Survival.Best, Survival.Current)));
            Reading(timer, LowMiddle, "last round", () => Survived(Survival.Last));
            Add(timer, LowLeft, down => "watch:" + (WatchTimer.Running ? "pause" : "play") + (down ? ":down" : ""), at => WatchTimer.StartOrPause());
            Add(timer, LowRight, down => Look("reset", down, WatchTimer.Seconds > 0f), at => WatchTimer.Reset()).Works = () => WatchTimer.Seconds > 0f;

            Page lobby = NewPage("watch:face:lobby");
            Write(lobby, CodeBox, () => LobbyInfo.Code, Music.Led, true, TextAlignmentOptions.MidlineLeft);
            Add(lobby, PlayersButton, down => Look("players", down, Lobby.InLobby), at => OpenBoard()).Works = () => Lobby.InLobby;
            Write(lobby, PlayersBox, () => Lobby.InLobby ? LobbyInfo.Players : "players", Color.white, true);
            lobby.Labels[lobby.Labels.Count - 1].Paint = () => Lobby.InLobby ? Color.white : Gray;
            Write(lobby, MasterBox, () => LobbyInfo.Master, Music.Soft, false, TextAlignmentOptions.MidlineLeft);
            Write(lobby, TagsBox, () => LobbyInfo.Tags, Color.white, true, TextAlignmentOptions.MidlineLeft);
            Write(lobby, LookingBox, () => LobbyInfo.Looking, Music.Soft, false, TextAlignmentOptions.MidlineLeft);
            Write(lobby, NameBox, () => LobbyInfo.Name, Color.white, true, TextAlignmentOptions.MidlineLeft);
            Write(lobby, DistanceBox, () => LobbyInfo.Distance, Music.Led, true, TextAlignmentOptions.MidlineLeft);
            Renderer arrow = Picture(lobby.Root, "watch:arrow", ArrowBox, 0.0006f);
            Add(lobby, LowRight, down => Look(Lobby.InLobby ? "leave" : "join", down, true), at =>
            {
                if (Lobby.InLobby)
                    Lobby.Disconnect();
                else
                    OpenKeys();
            });
            lobby.Refresh = delegate
            {
                LobbyInfo.Look();
                float degrees;
                arrow.enabled = LobbyInfo.Direction(out degrees);
                arrow.transform.localRotation = Quaternion.Euler(0f, 0f, -degrees);
            };

            Page stats = NewPage("watch:face:stats");
            Cell(stats, 0, "fps", () => Fps.Now.ToString());
            Cell(stats, 1, "ping", () => Lobby.InLobby ? PhotonNetwork.GetPing() + " ms" : "-");
            Cell(stats, 2, "speed", () => GorillaTagger.Instance == null ? "-" : GorillaTagger.Instance.rigidbody.linearVelocity.magnitude.ToString("0.0") + " m/s");
            Cell(stats, 3, "playing for", () => Music.Clock(Time.realtimeSinceStartup));
            Cell(stats, 4, "your tags", () => MyTags.Count.ToString());
            Cell(stats, 5, "region", () => LobbyInfo.Region);

            Page own = NewPage("watch:face:watch");
            Choice(own, new Rect(LeftX, Row1, HalfW, RowH), "half", "watch wrist", () => Wrist == Wrist.Left ? "LEFT" : "RIGHT", () => Yellow, () => Wrist = Wrist == Wrist.Left ? Wrist.Right : Wrist.Left, () => true);
            Switch(own, new Rect(RightX, Row1, HalfW, RowH), "half", "alert buzz", () => Alerts.Buzz, on => Alerts.Buzz = on, () => Alerts.Enabled);
            Steps(own, Row2, "watch size", () => Size.ToString("0") + "%", () => Size, value => Size = value, MinSize, MaxSize, 5f);
            Steps(own, Row3, "alerts stay for", () => Alerts.Seconds.ToString("0.#") + " sec", () => Alerts.Seconds, value => Alerts.Seconds = value, Alerts.MinSeconds, Alerts.MaxSeconds, 1f);

            Page say = NewPage("watch:face:alerts");
            Switch(say, new Rect(LeftX, Row1, WideW, RowH), "wide", "alerts", () => Alerts.Enabled, on => Alerts.Enabled = on, () => true);
            Switch(say, new Rect(LeftX, Row2, HalfW, RowH), "half", "joins and leaves", () => Alerts.Players, on => Alerts.Players = on, () => Alerts.Enabled);
            Switch(say, new Rect(RightX, Row2, HalfW, RowH), "half", "my lobby", () => Alerts.MyLobby, on => Alerts.MyLobby = on, () => Alerts.Enabled);
            Switch(say, new Rect(LeftX, Row3, HalfW, RowH), "half", "lobby master", () => Alerts.Master, on => Alerts.Master = on, () => Alerts.Enabled);
            Switch(say, new Rect(RightX, Row3, HalfW, RowH), "half", "getting tagged", () => Alerts.Tagged, on => Alerts.Tagged = on, () => Alerts.Enabled);

            BuildBoard();
            BuildReport();
            BuildKeys();
            for (int i = 0; i < Pages.Count; i++)
                Pages[i].Root.gameObject.SetActive(i == page);
        }

        private static void OpenBoard()
        {
            Board.Open();
            nextList = 0f;
            Open(board);
        }

        private static void BuildBoard()
        {
            board = MakePage("watch:face:board");
            Key[] rows = new Key[Board.PerPage], voices = new Key[Board.PerPage];
            Renderer[] colors = new Renderer[rows.Length], mine = new Renderer[rows.Length], talks = new Renderer[rows.Length];
            TextMeshPro[] names = new TextMeshPro[rows.Length], above = new TextMeshPro[rows.Length], notes = new TextMeshPro[rows.Length];
            Person[] shown = new Person[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                int place = i;
                Rect box = new Rect(CellX + i % 2 * CellStepX, 106f + i / 2 * 58f, 296f, 54f);
                rows[i] = Add(board, new Rect(box.x, box.y, 238f, 54f), down => "watch:row" + (down ? ":down" : ""), at => OpenReport(shown[place]));
                mine[i] = Picture(board.Root, "watch:row:me", box, 0.0006f);
                voices[i] = Add(board, new Rect(box.x + 242f, box.y, 54f, 54f), down => shown[place] == null ? "watch:voice" : Board.VoiceArt(shown[place].Talking, shown[place].Muted, shown[place].Locked, down), at => { Board.Mute(shown[place]); nextList = 0f; });
                talks[i] = Picture(board.Root, "watch:talking", new Rect(box.x + 249f, box.y + 7f, 40f, 40f), 0.0012f);
                voices[i].Works = () => shown[place] != null && !shown[place].Me && !shown[place].Locked;
                rows[i].Works = () => shown[place] != null && !shown[place].Me;
                colors[i] = Plain(board.Root, new Rect(box.x + 12f, box.y + 12f, 30f, 30f), 0.0012f, Color.white);
                names[i] = Text(board.Root, new Rect(box.x + 52f, box.y + 9f, 178f, 36f), Color.white, true, TextAlignmentOptions.MidlineLeft);
                above[i] = Text(board.Root, new Rect(box.x + 52f, box.y + 3f, 178f, 28f), Color.white, true, TextAlignmentOptions.MidlineLeft);
                notes[i] = Text(board.Root, new Rect(box.x + 52f, box.y + 27f, 178f, 23f), Music.Soft, false, TextAlignmentOptions.MidlineLeft);
            }
            Func<bool> more = () => Board.Parts > 1;
            Key back = Add(board, new Rect(18f, 400f, 604f, 62f), down => "watch:goback" + (down ? ":down" : ""), at => Open(null));
            Key backHalf = Add(board, new Rect(18f, 400f, 296f, 62f), down => "watch:backhalf" + (down ? ":down" : ""), at => Open(null));
            Key next = Add(board, new Rect(326f, 400f, 296f, 62f), down => "watch:nexthalf" + (down ? ":down" : ""), at => { Board.Next(); nextList = 0f; });
            back.Works = () => !more();
            backHalf.Works = next.Works = more;
            Write(board, new Rect(78f, 408f, 484f, 46f), () => more() ? "" : "back", Color.white, true);
            Write(board, new Rect(74f, 408f, 226f, 46f), () => more() ? "back" : "", Color.white, true);
            Write(board, new Rect(382f, 408f, 226f, 46f), () => more() ? "page " + (Board.Part + 1) + " of " + Board.Parts : "", Color.white, true);
            board.Refresh = delegate
            {
                if (!Lobby.InLobby)
                {
                    Open(null);
                    return;
                }
                if (Time.unscaledTime < nextList)
                    return;
                nextList = Time.unscaledTime + 0.2f;
                Board.Look();
                for (int i = 0; i < rows.Length; i++)
                {
                    Person person = shown[i] = Board.At(i);
                    bool here = person != null;
                    colors[i].enabled = here;
                    mine[i].enabled = here && person.Me;
                    rows[i].Face.enabled = here && !person.Me;
                    voices[i].Face.enabled = here && !person.Me;
                    talks[i].enabled = here && person.Me && person.Talking;
                    names[i].text = here && person.Note == "" ? person.Name : "";
                    above[i].text = here && person.Note != "" ? person.Name : "";
                    notes[i].text = here ? person.Note : "";
                    if (!here)
                        continue;
                    colors[i].material.color = person.Color;
                    names[i].color = above[i].color = person.Paint;
                    notes[i].color = Board.NotePaint(person);
                }
                back.Face.enabled = !more();
                backHalf.Face.enabled = next.Face.enabled = more();
            };
            board.Root.gameObject.SetActive(false);
        }

        private static void OpenKeys()
        {
            JoinCode.Open();
            Open(keys);
        }

        private static void BuildKeys()
        {
            keys = MakePage("watch:face:keys");
            Write(keys, new Rect(34f, 114f, 306f, 48f), () => JoinCode.Text.Length == 0 ? "type a code" : JoinCode.Text, Music.Led, true, TextAlignmentOptions.MidlineLeft);
            keys.Labels[0].Paint = () => JoinCode.Text.Length == 0 ? Gray : (Color)Music.Led;
            Write(keys, new Rect(346f, 120f, 262f, 36f), () => JoinCode.Status, Music.Soft, false, TextAlignmentOptions.MidlineRight);
            string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            float[] starts = { 18f, 18f, 48f, 78f };
            for (int row = 0; row < rows.Length; row++)
                for (int i = 0; i < rows[row].Length; i++)
                {
                    char letter = rows[row][i];
                    Rect box = new Rect(starts[row] + i * 60.6f, 178f + row * 56f, 58f, 53f);
                    Add(keys, box, down => "watch:key" + (down ? ":down" : ""), at => JoinCode.Type(letter));
                    Text(keys.Root, new Rect(box.x + 6f, box.y + 6f, box.width - 12f, box.height - 12f), Color.white, true, TextAlignmentOptions.Center).text = letter.ToString();
                }
            Func<bool> any = () => JoinCode.Text.Length > 0 && !JoinCode.Joining;
            Add(keys, new Rect(502f, 346f, 120f, 53f), down => Look("erase", down, any()), at => JoinCode.Erase()).Works = any;
            Add(keys, new Rect(18f, 404f, 296f, 62f), down => "watch:backhalf" + (down ? ":down" : ""), at => Open(null));
            Write(keys, new Rect(74f, 412f, 226f, 46f), () => "back", Color.white, true);
            Add(keys, new Rect(326f, 404f, 296f, 62f), down => Look("go", down, JoinCode.Ready), at => JoinCode.Join()).Works = () => JoinCode.Ready;
            keys.Refresh = delegate
            {
                if (Lobby.InLobby)
                {
                    JoinCode.Joined();
                    Open(null);
                    return;
                }
                JoinCode.Tick();
            };
            keys.Root.gameObject.SetActive(false);
        }

        private static void OpenReport(Person person)
        {
            Board.Pick(person);
            Open(report);
        }

        private static void BuildReport()
        {
            report = MakePage("watch:face:report");
            Reading(report, new Rect(LeftX, Row1, WideW, RowH), "report this player for", () => Board.Target == null ? "" : Board.Target.Name);
            Reason(new Rect(LeftX, Row2, HalfW, RowH), "hate speech", GorillaPlayerLineButton.ButtonType.HateSpeech);
            Reason(new Rect(RightX, Row2, HalfW, RowH), "toxicity", GorillaPlayerLineButton.ButtonType.Toxicity);
            Reason(new Rect(LeftX, Row3, HalfW, RowH), "cheating", GorillaPlayerLineButton.ButtonType.Cheating);
            Rect cancel = new Rect(RightX, Row3, HalfW, RowH);
            Add(report, cancel, down => Look("half", down, true), at => BackToBoard());
            Write(report, Middle(cancel), () => "cancel", Color.white, true);
            report.Refresh = delegate
            {
                if (!Board.TargetHere())
                    BackToBoard();
            };
            report.Root.gameObject.SetActive(false);
        }

        private static void Reason(Rect box, string name, GorillaPlayerLineButton.ButtonType reason)
        {
            Func<bool> works = () => !Board.Reported(Board.Target, reason);
            Add(report, box, down => Look("half", down, works()), at => { Board.Report(reason); BackToBoard(); }).Works = works;
            Write(report, Middle(box), () => name, Yellow, true);
            report.Labels[report.Labels.Count - 1].Paint = () => works() ? Yellow : Gray;
        }

        private static Rect Middle(Rect box)
        {
            return new Rect(box.x + 14f, box.center.y - 27f, box.width - 28f, 54f);
        }

        private static void BackToBoard()
        {
            nextList = 0f;
            Open(board);
        }

        private static void BuildHelp()
        {
            help = new Page { Root = new GameObject("Help").transform };
            help.Root.SetParent(face, false);
            help.Root.localPosition = new Vector3(0f, 0f, -0.003f);
            Picture(help.Root, "watch:face:help", new Rect(0f, 0f, FaceW, FaceH), 0f);
            Write(help, new Rect(24f, 20f, 592f, 62f), () => "how to use your watch", Color.white, true);
            Write(help, new Rect(34f, 102f, 572f, 48f), () => "hold X on your left controller", Music.Led, true);
            Write(help, new Rect(34f, 154f, 572f, 40f), () => "nothing can be tapped without it", Music.Soft, false);
            Picture(help.Root, "watch:logo:0", new Rect(30f, 228f, 276f, 92f), 0.0006f);
            Write(help, new Rect(320f, 228f, 288f, 46f), () => "tap the fern text", Music.Led, true);
            Write(help, new Rect(320f, 278f, 288f, 40f), () => "for the next page", Music.Soft, false);
            Rect button = new Rect(LeftX, Row3, WideW, RowH);
            Add(help, button, down => Look("wide", down, true), at => Understood = true);
            Write(help, new Rect(button.x + 14f, button.y + 20f, button.width - 28f, 72f), () => "GOT IT", Music.Led, true);
            help.Root.gameObject.SetActive(!Understood);
        }

        private static void BuildUpdate()
        {
            update = new Page { Root = new GameObject("Update").transform };
            update.Root.SetParent(face, false);
            update.Root.localPosition = new Vector3(0f, 0f, -0.003f);
            Picture(update.Root, "watch:face:help", new Rect(0f, 0f, FaceW, FaceH), 0f);
            Write(update, new Rect(24f, 20f, 592f, 62f), () => "your watch is outdated", Color.white, true);
            Write(update, new Rect(34f, 102f, 572f, 48f), () => "would you like to update?", Music.Led, true);
            Write(update, new Rect(34f, 154f, 572f, 40f), () => "you have " + Plugin.Version + ", the new one is " + Updates.Found, Music.Soft, false);
            Write(update, new Rect(34f, 230f, 572f, 40f), () => "yes opens github and closes the game", Color.white, false);
            Write(update, new Rect(34f, 278f, 572f, 40f), () => "no lets you keep using this one", Color.white, false);
            Rect yes = new Rect(LeftX, Row3, HalfW, RowH), no = new Rect(RightX, Row3, HalfW, RowH);
            Add(update, yes, down => Look("half", down, true), at => Updates.Yes());
            Write(update, Middle(yes), () => "YES", Music.Led, true);
            Add(update, no, down => Look("half", down, true), at => Updates.No());
            Write(update, Middle(no), () => "NO", Color.white, true);
            update.Root.gameObject.SetActive(false);
        }

        private static void Choice(Page to, Rect box, string shape, string name, Func<string> read, Func<Color> paint, Action press, Func<bool> works)
        {
            Add(to, box, down => Look(shape, down, works()), at => press()).Works = works;
            float middle = box.center.y;
            Write(to, new Rect(box.x + 14f, middle - 42f, box.width - 28f, 32f), () => name, Color.white, false);
            Write(to, new Rect(box.x + 14f, middle - 12f, box.width - 28f, 54f), read, Color.white, true);
            to.Labels[to.Labels.Count - 1].Paint = () => works() ? paint() : Gray;
        }

        private static void Switch(Page to, Rect box, string shape, string name, Func<bool> get, Action<bool> set, Func<bool> works)
        {
            Choice(to, box, shape, name, () => get() ? "ON" : "OFF", () => get() ? (Color)Music.Led : Gray, () => set(!get()), works);
        }

        private static void Steps(Page to, float y, string name, Func<string> read, Func<float> get, Action<float> set, float min, float max, float step)
        {
            Reading(to, new Rect(138f, y, 364f, RowH), name, read);
            Func<bool> less = () => get() > min, more = () => get() < max;
            Add(to, new Rect(LeftX, y, RowH, RowH), down => Look("minus", down, less()), at => set(Mathf.Max(min, get() - step))).Works = less;
            Add(to, new Rect(510f, y, RowH, RowH), down => Look("plus", down, more()), at => set(Mathf.Min(max, get() + step))).Works = more;
        }

        private static string Look(string name, bool lit, bool available)
        {
            return "watch:" + name + (!available ? ":dim" : lit ? ":down" : "");
        }

        private static void Cell(Page stats, int place, string name, Func<string> read)
        {
            Reading(stats, new Rect(CellX + place % 2 * CellStepX, CellY + place / 2 * CellStepY, 296f, 112f), name, read);
        }

        private static void Reading(Page to, Rect box, string name, Func<string> read)
        {
            float middle = box.center.y;
            Write(to, new Rect(box.x + 14f, middle - 42f, box.width - 28f, 32f), () => name, Music.Soft, false);
            Write(to, new Rect(box.x + 14f, middle - 12f, box.width - 28f, 54f), read, Music.Led, true);
        }

        private static string Tenths(float seconds)
        {
            return Music.Clock(seconds) + "." + (int)(seconds * 10f) % 10;
        }

        private static string Survived(float seconds)
        {
            return seconds <= 0f ? "-" : Music.Clock(seconds);
        }

        private static void ShowCover(Renderer cover)
        {
            Texture picture = Music.Cover;
            if (picture == null)
            {
                Show(cover, "music:nocover");
                return;
            }
            Rect middle = Music.Middle(picture);
            cover.material.mainTexture = picture;
            cover.material.mainTextureOffset = middle.position;
            cover.material.mainTextureScale = middle.size;
        }

        private static bool Build()
        {
            if (Time.unscaledTime < nextSearch)
                return false;
            nextSearch = Time.unscaledTime + 1f;
            VRRig rig = VRRig.LocalRig;
            original = rig == null ? null : rig.huntComputer;
            if (original == null || Find(original.transform, "HuntWatch_ScreenLocal") == null)
                return false;
            Transform left = original.transform.parent, hand = Wrist == Wrist.Left ? left : rig.transform.Find("rig/hand.R");
            if (hand == null)
                return false;

            watch = UnityEngine.Object.Instantiate(original, hand, false);
            watch.name = "Fern Watch";
            watch.SetActive(false);
            builtFor = Wrist;
            screen = Find(watch.transform, "HuntWatch_ScreenLocal");
            if (Wrist == Wrist.Right)
            {
                Transform from = rig.transform.Find("rig/hand.L"), worn = Find(original.transform, "HuntWatch_ScreenLocal");
                if (from == null)
                    from = left;
                Vector3 place = from.InverseTransformPoint(worn.position);
                Quaternion turn = Quaternion.Inverse(from.rotation) * worn.rotation;
                Quaternion wanted = hand.rotation * new Quaternion(turn.x, -turn.y, -turn.z, turn.w);
                watch.transform.rotation = wanted * Quaternion.Inverse(screen.rotation) * watch.transform.rotation;
                watch.transform.position += hand.TransformPoint(new Vector3(-place.x, place.y, place.z)) - screen.position;
            }
            foreach (Canvas canvas in watch.GetComponentsInChildren<Canvas>(true))
                if (canvas != null)
                    UnityEngine.Object.DestroyImmediate(canvas.gameObject);
            foreach (MonoBehaviour script in watch.GetComponentsInChildren<MonoBehaviour>(true))
                if (script != null)
                    UnityEngine.Object.DestroyImmediate(script);
            foreach (Collider collider in watch.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(collider);
            foreach (Transform part in watch.GetComponentsInChildren<Transform>(true))
                if (part != watch.transform)
                    part.gameObject.SetActive(true);
            foreach (Renderer part in watch.GetComponentsInChildren<Renderer>(true))
                part.sharedMaterial = Art.Unlit(null, new Color32(23, 58, 20, 255));

            face = new GameObject("Face").transform;
            face.SetParent(screen, false);
            face.localPosition = new Vector3(0f, 0f, ScreenOut);
            face.localRotation = Quaternion.Euler(0f, 180f, 0f);

            GameObject back = Art.Primitive(face, PrimitiveType.Cube, "Back");
            back.transform.localPosition = new Vector3(0f, 0f, 0.0036f);
            back.transform.localScale = new Vector3(FaceW * Pixel, FaceH * Pixel, 0.007f);
            back.GetComponent<Renderer>().material = Art.Unlit(null, new Color32(16, 24, 12, 255));

            Pages.Clear();
            BuildPages();
            BuildHelp();
            BuildUpdate();
            alert = new GameObject("Alert").transform;
            alert.SetParent(face, false);
            Plain(alert, AlertBox, 0f, new Color(0.12f, 0.12f, 0.12f));
            alertStripe = Plain(alert, new Rect(AlertBox.x, AlertBox.y, 16f, AlertBox.height), 0.0006f, Color.white);
            alertText = Text(alert, new Rect(AlertBox.x + 30f, AlertBox.y + 8f, AlertBox.width - 44f, AlertBox.height - 16f), Color.white, true, TextAlignmentOptions.MidlineLeft);
            alert.gameObject.SetActive(false);
            nextWord = 0f;
            return true;
        }

        private static Transform Find(Transform parent, string name)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
                if (child.name == name)
                    return child;
            return null;
        }

        private static Page NewPage(string background)
        {
            Page made = MakePage(background);
            Pages.Add(made);
            return made;
        }

        private static Page MakePage(string background)
        {
            Page made = new Page { Root = new GameObject(background).transform };
            made.Root.SetParent(face, false);
            Picture(made.Root, background, new Rect(0f, 0f, FaceW, FaceH), 0f);
            return made;
        }

        private static Key Add(Page to, Rect box, Func<bool, string> art, Action<Vector2> press)
        {
            Key key = new Key { Box = box, Art = art, Press = press, Face = Picture(to.Root, art(false), box, 0.0006f) };
            to.Keys.Add(key);
            return key;
        }

        private static TextMeshPro Write(Page to, Rect box, Func<string> read, Color color, bool bold, TextAlignmentOptions side = TextAlignmentOptions.Center)
        {
            TextMeshPro text = Text(to.Root, box, color, bold, side);
            to.Labels.Add(new Label { Text = text, Read = read });
            return text;
        }

        private static Transform Bar(Page to)
        {
            return Plain(to.Root, Track, 0.0006f, Music.Led).transform;
        }

        private static void Fill(Transform bar, Rect track, float part)
        {
            bar.gameObject.SetActive(part > 0.001f);
            Place(bar, new Rect(track.x, track.y, track.width * Mathf.Clamp(part, 0.001f, 1f), track.height), 0.0006f);
        }

        private static Renderer Plain(Transform parent, Rect box, float raise, Color color)
        {
            GameObject quad = Art.Primitive(parent, PrimitiveType.Quad, "Plain");
            Place(quad.transform, box, raise);
            Renderer renderer = quad.GetComponent<Renderer>();
            renderer.material = Art.Unlit(null, color);
            return renderer;
        }

        private static Renderer Picture(Transform parent, string piece, Rect box, float raise)
        {
            Renderer renderer = Plain(parent, box, raise, Color.white);
            Show(renderer, piece);
            return renderer;
        }

        private static void Show(Renderer renderer, string piece)
        {
            Rect at = Sheet.Pieces[piece];
            Material material = renderer.material;
            material.mainTexture = Art.Atlas;
            material.mainTextureScale = new Vector2(at.width / Sheet.Width, at.height / Sheet.Height);
            material.mainTextureOffset = new Vector2(at.x / Sheet.Width, 1f - at.yMax / Sheet.Height);
        }

        private static void Place(Transform thing, Rect box, float raise)
        {
            thing.localPosition = new Vector3((box.center.x - FaceW / 2f) * Pixel, (FaceH / 2f - box.center.y) * Pixel, -raise);
            thing.localScale = new Vector3(box.width * Pixel, box.height * Pixel, 1f);
        }

        private static TextMeshPro Text(Transform parent, Rect box, Color color, bool bold, TextAlignmentOptions side)
        {
            const float scale = 0.02f;
            TextMeshPro text = new GameObject("Text").AddComponent<TextMeshPro>();
            text.transform.SetParent(parent, false);
            Place(text.transform, box, 0.0012f);
            text.transform.localScale = Vector3.one * scale;
            text.rectTransform.sizeDelta = new Vector2(box.width * Pixel / scale, box.height * Pixel / scale);
            if (Letters() != null)
                text.font = Letters();
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.enableAutoSizing = true;
            text.fontSizeMax = box.height * Pixel / scale * 7.5f;
            text.fontSizeMin = text.fontSizeMax * 0.55f;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = color;
            text.alignment = side;
            return text;
        }

        internal static TMP_FontAsset Letters()
        {
            if (fontTried)
                return font;
            fontTried = true;
            try
            {
                font = TMP_FontAsset.CreateFontAsset("Arial", "Regular", 72);
                if (font != null)
                    foreach (string family in new[] { "Yu Gothic", "Malgun Gothic", "Microsoft YaHei" })
                    {
                        TMP_FontAsset more = TMP_FontAsset.CreateFontAsset(family, "Regular", 72);
                        if (more == null)
                            continue;
                        if (font.fallbackFontAssetTable == null)
                            font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                        font.fallbackFontAssetTable.Add(more);
                    }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Watch uses the game's own font: " + e.Message);
            }
            return font;
        }
    }
}
