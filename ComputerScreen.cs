using System;
using System.Collections.Generic;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using TMPro;
using UnityEngine;
using KeyCap = GorillaNetworking.GorillaKeyboardBindings;

namespace FernWatch
{
    internal class ComputerScreen
    {
        public const float W = 1120f, H = 708f, Pixel = 0.766f / W, GameScale = 0.0025f;
        public const int Rows = 10;
        private const float Hidden = -0.0005f, Low = 0.0012f, Face = 0.0018f, Mark = 0.0022f, Ink = 0.0028f, PopBack = 0.004f, PopFace = 0.0045f, PopInk = 0.0052f;
        private const float RowTall = 44f, ItemTall = 44f;
        private static readonly Quaternion Turn = Quaternion.Normalize(new Quaternion(0.0001f, -0.7385f, -0.6743f, -0.001f));
        private static readonly Vector3 From = new Vector3(0f, 0f, 0.5156f), Middle = new Vector3(-0.0035f, -0.0254f, -0.3035f);
        private static readonly Rect Glass = new Rect(19f, 19f, 1082f, 670f), Wall = new Rect(19f, 19f, 1082f, 615f), Body = new Rect(36f, 30f, 1048f, 590f);
        private static readonly Rect Content = new Rect(308f, 126f, 748f, 386f), Above = new Rect(308f, 126f, 748f, 190f);
        private static readonly string[] Parts = { "Red", "Green", "Blue" }, Tiles = { "computer", "colors", "screen", "commands", "details", "mods" };
        private static readonly string[] Letters = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        private static readonly Color[] Inks = { new Color(0.88f, 0.1f, 0.14f), new Color(0.1f, 0.62f, 0.17f), new Color(0.1f, 0.35f, 0.9f) };
        private static readonly Color Empty = new Color(0.6f, 0.6f, 0.6f), Broken = new Color(0f, 0f, 0.6f);

        public readonly GorillaComputerTerminal Terminal;
        public readonly GameObject Root;
        public readonly Panel Panel;
        public bool Near;

        private readonly PanelPage page;
        private readonly ComputerKeyboard keyboard;
        private readonly Renderer wall, bar, popupBack;
        private readonly Material sample, chosen, dark;
        private readonly Transform mark;
        private readonly TextMeshPro mirror, words, title, task, clock, fps, lobby, hint, save, pictureLabel, pictureNote, fontName;
        private readonly TextMeshPro[] names = new TextMeshPro[Rows], values = new TextMeshPro[3], slotNames = new TextMeshPro[ComputerMenu.Slots], itemNames = new TextMeshPro[ComputerMenu.Most];
        private readonly PanelButton[] items = new PanelButton[ComputerMenu.Most];
        private readonly Material[,] bars = new Material[3, 9];
        private readonly GameObject desk, window, colors, look, keys, desktop, popup, full;
        private readonly List<Renderer> hidden = new List<Renderer>();
        private readonly List<TextMeshPro> all = new List<TextMeshPro>();
        private readonly List<KeyValuePair<PanelButton, TextMeshPro>> labels = new List<KeyValuePair<PanelButton, TextMeshPro>>();
        private List<Choice> slots = new List<Choice>(), popped = new List<Choice>();
        private string shownText, shownFont, shownLook, shownPopup;
        private bool shownKeys;

        public static bool Fits(GorillaComputerTerminal terminal)
        {
            return Quaternion.Angle(terminal.monitorMesh.transform.rotation * Turn, terminal.myScreenText.transform.rotation) < 3f
                && (terminal.monitorMesh.transform.lossyScale - Vector3.one).magnitude < 0.05f;
        }

        public ComputerScreen(GorillaComputerTerminal terminal)
        {
            Terminal = terminal;
            Root = new GameObject("Fern Computer");
            Transform at = Root.transform;
            at.SetParent(terminal.monitorMesh.transform, false);
            at.localRotation = Turn;
            at.localPosition = From + Turn * Middle;

            GameObject back = Art.Primitive(at, PrimitiveType.Cube, "Back");
            back.transform.localPosition = new Vector3(0f, 0f, 0.0055f);
            back.transform.localScale = new Vector3(W * Pixel, H * Pixel, 0.009f);
            back.GetComponent<Renderer>().material = Art.Unlit(null, new Color32(16, 24, 12, 255));

            Panel = new Panel(at, W, H, Pixel);
            page = Panel.NewPage("pc");
            Panel.Open(page);
            Transform root = page.Root.transform;
            wall = Panel.Quad(page, "Wall", Wall, 0.0006f);

            popup = Group(root, "Popup");
            popupBack = Piece(popup, new Rect(0f, 0f, 270f, 100f), PopBack, "popup");
            for (int i = 0; i < items.Length; i++)
            {
                int place = i;
                items[i] = Panel.Add(page, new Rect(0f, 0f, 262f, ItemTall), PopFace, () => "item", () => Pick(place));
                items[i].Shown = () => Popped && place < popped.Count;
                items[i].Works = () => place < popped.Count && popped[place].On;
                itemNames[i] = Text(popup.transform, new Rect(0f, 0f, 230f, ItemTall), PopInk, 27f, TextAlignmentOptions.MidlineLeft);
                labels.Add(new KeyValuePair<PanelButton, TextMeshPro>(items[i], itemNames[i]));
            }
            Panel.Add(page, Glass, Hidden, () => "wall", () => Computer.Popup = null).Shown = () => Popped;

            mirror = Panel.Text(root, Content, Ink, 28f, Color.black, TextAlignmentOptions.TopLeft, true);
            full = Group(root, "Full");
            dark = Plain(full.transform, Glass, Low);

            desk = Group(root, "Desk");
            Button(desk, () => Computer.Menu, new Rect(25f, 640f, 134f, 44f), "choice", "     Start", () => Toggle(ComputerMenu.Start));
            Piece(desk, new Rect(36f, 648f, 28f, 28f), Mark, "leaf");
            Button(desk, () => Computer.Menu, new Rect(167f, 640f, 420f, 44f), () => Computer.Away ? "long" : "long:down", "", () => Computer.Away = !Computer.Away);
            task = Last();
            Button(desk, () => Computer.CanType, new Rect(762f, 640f, 174f, 44f), () => Computer.Keys ? "choice:down" : "choice", "Keyboard", () => Computer.Keys = !Computer.Keys);
            clock = Text(desk.transform, new Rect(946f, 642f, 146f, 40f), Ink, 25f, TextAlignmentOptions.Midline);

            desktop = Group(root, "Desktop");
            for (int i = 0; i < Tiles.Length; i++)
            {
                int place = i;
                Rect box = new Rect(200f + i % 3 * 260f, 130f + i / 3 * 200f, 200f, 150f);
                Panel.Add(page, box, Face, () => "tile " + Tiles[place], () => OpenTile(place)).Shown = () => Computer.Menu && Computer.Away;
                Text(desktop.transform, new Rect(box.x + 6f, box.y + 98f, 188f, 44f), Ink, 27f, TextAlignmentOptions.Midline).text = i == 0 ? "Computer" : ComputerMenu.Nice(Computer.Names[i - 1]);
            }

            window = Group(root, "Window");
            Piece(window, new Rect(46f, 34f, 1028f, 590f), Low, "window");
            bar = Piece(window, new Rect(52f, 40f, 1016f, 42f), Face, "bar");
            Piece(window, new Rect(59f, 47f, 28f, 28f), Mark, "leaf");
            title = Text(window.transform, new Rect(98f, 40f, 870f, 42f), Ink, 27f, TextAlignmentOptions.MidlineLeft);
            title.color = Color.white;
            Button(window, () => Computer.Window, new Rect(988f, 46f, 36f, 31f), "small", "_", () => Computer.Away = true).Face.transform.localPosition += Vector3.back * 0.0004f;
            Button(window, () => Computer.Window, new Rect(1027f, 46f, 36f, 31f), "small", "x", () => Computer.Away = true).Face.transform.localPosition += Vector3.back * 0.0004f;
            for (int i = 0; i < ComputerMenu.Bar.Length; i++)
            {
                string name = ComputerMenu.Bar[i];
                Button(window, () => Computer.Window, new Rect(56f + i * 96f, 85f, 92f, 36f), "flat", name, () => Toggle(name));
            }
            fps = Text(window.transform, new Rect(62f, 581f, 118f, 32f), Ink, 23f, TextAlignmentOptions.MidlineLeft);
            lobby = Text(window.transform, new Rect(200f, 581f, 246f, 32f), Ink, 23f, TextAlignmentOptions.MidlineLeft);
            hint = Text(window.transform, new Rect(466f, 581f, 590f, 32f), Ink, 23f, TextAlignmentOptions.MidlineLeft);

            GameObject line = Art.Primitive(window.transform, PrimitiveType.Quad, "Chosen");
            mark = line.transform;
            chosen = line.GetComponent<Renderer>().material = Art.Unlit(null, Color.black);
            for (int i = 0; i < Rows; i++)
            {
                int place = i;
                Rect box = Row(i);
                Panel.Add(page, box, Hidden, () => "wall", () => Computer.Jump(First() + place)).Shown = () => Computer.Window && First() + place < Computer.GameCount + Computer.Names.Length;
                names[i] = Text(window.transform, new Rect(box.x + 10f, box.y, box.width - 14f, box.height), Ink, 27f, TextAlignmentOptions.MidlineLeft);
            }
            Panel.Add(page, Body, Hidden, () => "wall", () => Computer.Send(KeyCap.enter)).Shown = () => Computer.Asleep;

            words = Panel.Text(window.transform, Content, Ink, 26f, Color.black, TextAlignmentOptions.TopLeft, false);
            all.Add(words);
            for (int i = 0; i < ComputerMenu.Slots; i++)
            {
                int place = i;
                Button(window, () => Computer.CanType && place < slots.Count, new Rect(308f + i * 150f, 522f, 144f, 48f), "choice", "", () => slots[place].Press());
                slotNames[i] = Last();
                slotNames[i].textWrappingMode = TextWrappingModes.Normal;
                slotNames[i].fontSizeMax *= 0.9f;
                slotNames[i].fontSizeMin = slotNames[i].fontSizeMax * 0.55f;
                slotNames[i].rectTransform.sizeDelta = new Vector2(132f, 44f) * Pixel / Panel.TextScale;
            }

            keys = Group(root, "Keys");
            for (int line2 = 0; line2 < Letters.Length; line2++)
                for (int i = 0; i < Letters[line2].Length; i++)
                    Key(new Rect(308f + i * 75f + (line2 == 2 ? 37f : 0f), 322f + line2 * 48f, 71f, 45f), "letter", Letters[line2][i].ToString(), KeyOf(Letters[line2][i]));
            Key(new Rect(833f, 466f, 108f, 45f), "choice", "Delete", KeyCap.delete);
            Key(new Rect(945f, 466f, 109f, 45f), "choice", "Enter", KeyCap.enter);

            colors = Group(root, "Colors");
            Text(colors.transform, new Rect(308f, 124f, 744f, 44f), Ink, 30f, TextAlignmentOptions.MidlineLeft).text = "Ur monke color";
            for (int i = 0; i < 3; i++)
            {
                int part = i;
                float y = 188f + i * 78f;
                Button(colors, OnColors, new Rect(308f, y, 140f, 58f), () => Computer.Row == part ? "long:on" : "long", Parts[i], () => Computer.Row = part);
                Button(colors, OnColors, new Rect(462f, y, 58f, 58f), "cell", "-", () => Nudge(part, -1)).Works = () => Computer.Mix[part] > 0;
                for (int n = 0; n < 9; n++)
                    bars[i, n] = Plain(colors.transform, new Rect(532f + n * 23f, y + 6f, 18f, 46f), Face);
                Button(colors, OnColors, new Rect(748f, y, 58f, 58f), "cell", "+", () => Nudge(part, 1)).Works = () => Computer.Mix[part] < 9;
                values[i] = Text(colors.transform, new Rect(812f, y, 50f, 58f), Ink, 38f, TextAlignmentOptions.Midline);
            }
            Plain(colors.transform, new Rect(876f, 188f, 176f, 214f), Face);
            sample = Plain(colors.transform, new Rect(880f, 192f, 168f, 206f), Mark);
            Button(colors, OnColors, new Rect(308f, 450f, 220f, 58f), "long", "Save", () => Computer.SaveMix()).Works = () => Computer.CanSave;
            save = Last();

            look = Group(root, "Look");
            Heading(122f, "Wallpaper");
            for (int i = 0; i < Computer.Backgrounds.Length; i++)
            {
                string color = Computer.Backgrounds[i];
                Rect box = new Rect(308f + i * 68f, 156f, 58f, 58f);
                Swatch(box, color, () => Computer.Background == color, () => Computer.Background = color);
                TextMeshPro number = Text(look.transform, box, Ink, 24f, TextAlignmentOptions.Midline);
                number.text = (i + 1).ToString();
                number.color = Color.white;
            }
            Heading(224f, "Bar color");
            for (int i = 0; i < Computer.Bars.Length; i++)
            {
                string color = Computer.Bars[i];
                Swatch(new Rect(308f + i * 68f, 258f, 58f, 58f), color, () => Computer.Bar == color, () => Computer.Bar = color);
            }
            Heading(326f, "Font");
            Button(look, OnLook, new Rect(308f, 360f, 58f, 58f), "cell", "<", () => Computer.Font = Fonts.Next(Computer.Font, -1));
            fontName = Text(look.transform, new Rect(376f, 360f, 260f, 58f), Ink, 30f, TextAlignmentOptions.Midline);
            Button(look, OnLook, new Rect(646f, 360f, 58f, 58f), "cell", ">", () => Computer.Font = Fonts.Next(Computer.Font, 1));
            Heading(428f, "Ur own picture");
            Button(look, OnLook, new Rect(308f, 462f, 220f, 58f), () => Computer.Picture ? "long:on" : "long", "Off", Computer.FlipPicture);
            pictureLabel = Last();
            pictureNote = Text(look.transform, new Rect(546f, 456f, 506f, 70f), Ink, 22f, TextAlignmentOptions.MidlineLeft);
            pictureNote.textWrappingMode = TextWrappingModes.Normal;

            keyboard = new ComputerKeyboard(terminal);
            foreach (TMP_Text text in new TMP_Text[] { terminal.myScreenText, terminal.myFunctionText })
            {
                Renderer drawn = text.GetComponent<Renderer>();
                if (drawn == null || drawn.forceRenderingOff)
                    continue;
                drawn.forceRenderingOff = true;
                hidden.Add(drawn);
            }
            popup.SetActive(false);
            Shork.AddStation(at);
            Refresh(true);
        }

        public void Remove()
        {
            keyboard.Remove();
            foreach (Renderer text in hidden)
                if (text != null)
                    text.forceRenderingOff = false;
            hidden.Clear();
            if (Root != null)
                UnityEngine.Object.Destroy(Root);
        }

        private static GameObject Group(Transform to, string name)
        {
            GameObject made = new GameObject(name);
            made.transform.SetParent(to, false);
            return made;
        }

        private bool Popped { get { return Computer.Popup != null && Computer.Menu; } }

        private static bool OnColors()
        {
            return Computer.Window && Computer.Page == Computer.Colors;
        }

        private static bool OnLook()
        {
            return Computer.Window && Computer.Page == Computer.Look;
        }

        private static bool Typing()
        {
            return Computer.Keys && Computer.CanType;
        }

        private static void Toggle(string name)
        {
            Computer.Popup = Computer.Popup == name ? null : name;
        }

        private void Pick(int place)
        {
            Action press = popped[place].Press;
            Computer.Popup = null;
            press();
        }

        private static void OpenTile(int place)
        {
            if (place == 0)
                Computer.Away = false;
            else
                Computer.Jump(Computer.GameCount + place - 1);
        }

        private static KeyCap KeyOf(char letter)
        {
            return char.IsDigit(letter) ? (KeyCap)(letter - '0') : KeyCap.A + (letter - 'A');
        }

        private void Key(Rect box, string art, string label, KeyCap key)
        {
            Button(keys, Typing, box, art, label, () => Computer.Send(key));
        }

        private Material Plain(Transform to, Rect box, float raise)
        {
            GameObject quad = Art.Primitive(to, PrimitiveType.Quad, "Plain");
            Panel.Place(quad.transform, box, raise);
            return quad.GetComponent<Renderer>().material = Art.Unlit(null, Color.black);
        }

        private Renderer Piece(GameObject to, Rect box, float raise, string art)
        {
            Renderer made = Panel.Quad(page, "Piece", box, raise);
            made.transform.SetParent(to.transform, false);
            Panel.Show(made, art);
            return made;
        }

        private TextMeshPro Text(Transform to, Rect box, float raise, float size, TextAlignmentOptions side)
        {
            TextMeshPro text = Panel.Text(to, box, raise, size, Color.black, side, false);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSizeMin = 1f;
            all.Add(text);
            return text;
        }

        private void Move(TextMeshPro text, Rect box, float raise)
        {
            Panel.Place(text.transform, box, raise);
            text.transform.localScale = Vector3.one * Panel.TextScale;
            text.rectTransform.sizeDelta = box.size * Pixel / Panel.TextScale;
        }

        private void Heading(float y, string words)
        {
            Text(look.transform, new Rect(308f, y, 744f, 32f), Ink, 25f, TextAlignmentOptions.MidlineLeft).text = words;
        }

        private static Rect Row(int place)
        {
            return new Rect(63f, 127f + place * RowTall, 224f, RowTall);
        }

        private TextMeshPro Last()
        {
            return labels[labels.Count - 1].Value;
        }

        private PanelButton Button(GameObject to, Func<bool> shown, Rect box, string art, string words, Action press)
        {
            return Button(to, shown, box, () => art, words, press);
        }

        private PanelButton Button(GameObject to, Func<bool> shown, Rect box, Func<string> art, string words, Action press)
        {
            PanelButton button = Panel.Add(page, box, Face, art, press);
            button.Shown = shown;
            if (words != null)
            {
                TextMeshPro label = Text(to.transform, new Rect(box.x + 5f, box.y, box.width - 10f, box.height), Ink, 26f, TextAlignmentOptions.Midline);
                label.text = words;
                labels.Add(new KeyValuePair<PanelButton, TextMeshPro>(button, label));
            }
            return button;
        }

        private void Swatch(Rect box, string color, Func<bool> chosen, Action press)
        {
            Button(look, OnLook, box, () => chosen() ? "cell:on" : "cell", null, press);
            Rect inside = new Rect(box.x + 9f, box.y + 9f, box.width - 18f, box.height - 18f);
            if (color == Computer.Leaves)
                Piece(look, inside, Mark, "wall");
            else
                Plain(look.transform, inside, Mark).color = Computer.Read(color);
        }

        private static void Nudge(int part, int way)
        {
            Computer.Row = part;
            Computer.Mix[part] = Mathf.Clamp(Computer.Mix[part] + way, 0, 9);
        }

        internal static int FirstRow(int selected, int all)
        {
            return Mathf.Clamp(selected - Rows / 2, 0, Mathf.Max(0, all - Rows));
        }

        private static int First()
        {
            return FirstRow(Computer.Selected, Computer.GameCount + Computer.Names.Length);
        }

        public void Refresh(bool wordy)
        {
            int open = Computer.Page;
            bool list = Computer.Window, on = Computer.Menu;
            Set(desk, on);
            Set(window, list);
            Set(desktop, on && Computer.Away);
            Set(full, !on);
            Set(keys, Typing());
            Set(colors, OnColors());
            Set(look, OnLook());
            Set(words.gameObject, open >= Computer.Type);
            Set(mirror.gameObject, open < 0 && (list || !on));
            Pop();
            Panel.Dress();
            if (open < 0)
                Copy(on);
            else
                shownText = null;
            if (!wordy)
                return;

            Color accent = Computer.Read(Computer.Bar);
            Fill(Computer.Shown);
            keyboard.Refresh(accent);
            bar.material.color = accent;
            chosen.color = Color.Lerp(Color.black, accent, 0.5f);
            dark.color = Computer.Game.screenText.IsFailed ? Broken : Color.black;
            if (shownFont != Computer.Font)
            {
                shownFont = Computer.Font;
                foreach (TextMeshPro text in all)
                    text.font = Fonts.Get(Computer.Font, Terminal.myFunctionText.font);
            }
            foreach (KeyValuePair<PanelButton, TextMeshPro> label in labels)
                label.Value.color = label.Key.Works() ? Color.black : Color.gray;
            if (!on)
                return;
            string now = ComputerMenu.Nice(Computer.NameOf(Computer.Selected));
            task.text = now;
            clock.text = DateTime.Now.ToString("h:mm tt");
            if (!list)
                return;

            if (open == Computer.Type)
                slots = ComputerMenu.Typing();
            for (int i = 0; i < slotNames.Length; i++)
                slotNames[i].text = i < slots.Count ? slots[i].Label : "";
            int first = First(), selected = Computer.Selected;
            Panel.Place(mark, Row(selected - first), Face);
            title.text = now + " - Gorilla Computer";
            fps.text = Fps.Now + " fps";
            string players = LobbyInfo.Players;
            lobby.text = players.Length == 0 ? "Not in a lobby" : players + " here";
            hint.text = Hint(open);
            for (int i = 0; i < Rows; i++)
            {
                names[i].text = ComputerMenu.Nice(Computer.NameOf(first + i));
                names[i].color = first + i == selected ? Color.white : Color.black;
            }
            if (open == Computer.Colors)
            {
                for (int i = 0; i < 3; i++)
                {
                    values[i].text = Computer.Mix[i].ToString();
                    for (int n = 0; n < 9; n++)
                        bars[i, n].color = n < Computer.Mix[i] ? Inks[i] : Empty;
                }
                sample.color = new Color(Computer.Mix[0] / 9f, Computer.Mix[1] / 9f, Computer.Mix[2] / 9f);
                save.text = Computer.MixChanged ? "Save" : "Saved";
            }
            else if (open == Computer.Look)
            {
                fontName.text = ComputerMenu.Nice(Computer.Font);
                pictureLabel.text = Computer.Picture ? "On" : "Off";
                pictureNote.text = Computer.PictureFile == null ? "put a picture called screen.png in ur FernWatch folder" : Computer.Picture && Computer.Shown == null ? "that picture didn't work, try another one" : "using " + System.IO.Path.GetFileName(Computer.PictureFile);
            }
            else if (open >= Computer.Type)
            {
                if (shownKeys != Typing())
                {
                    shownKeys = Typing();
                    Move(words, shownKeys ? Above : Content, Ink);
                }
                words.text = open == Computer.Type ? Commands.Screen(Time.unscaledTime % 1f < 0.5f, shownKeys ? 4 : Commands.Lines) : open == Computer.Details ? Details() : Mods();
            }
        }

        private void Pop()
        {
            string wanted = Popped ? Computer.Popup : null;
            if (wanted == shownPopup)
                return;
            shownPopup = wanted;
            Set(popup, wanted != null);
            popped = wanted == null ? new List<Choice>() : ComputerMenu.Items(wanted);
            if (wanted == null)
                return;
            float tall = popped.Count * ItemTall + 8f;
            bool start = wanted == ComputerMenu.Start;
            float x = start ? 25f : 56f + Array.IndexOf(ComputerMenu.Bar, wanted) * 96f, y = start ? 636f - tall : 121f;
            Panel.Place(popupBack.transform, new Rect(x, y, 270f, tall), PopBack);
            for (int i = 0; i < items.Length; i++)
            {
                Rect box = new Rect(x + 4f, y + 4f + i * ItemTall, 262f, ItemTall);
                items[i].Box = box;
                Panel.Place(items[i].Face.transform, box, PopFace);
                Move(itemNames[i], new Rect(box.x + 14f, box.y, box.width - 20f, box.height), PopInk);
                itemNames[i].text = i < popped.Count ? popped[i].Label : "";
                itemNames[i].color = i < popped.Count && popped[i].On ? Color.black : Color.gray;
            }
        }

        private static void Set(GameObject thing, bool on)
        {
            if (thing.activeSelf != on)
                thing.SetActive(on);
        }

        private void Fill(Texture2D picture)
        {
            Material paper = wall.material;
            bool leaves = picture == null && Computer.Background == Computer.Leaves;
            paper.color = picture != null || leaves ? Color.white : Computer.Read(Computer.Background);
            Texture wanted = leaves ? Panel.Drawing() : picture;
            if (paper.mainTexture != wanted)
                paper.mainTexture = wanted;
            if (leaves)
                Panel.Show(wall, "wall");
            if (picture == null)
                return;
            float shape = (float)picture.width / picture.height * Wall.height / Wall.width;
            Vector2 part = new Vector2(Mathf.Min(1f, 1f / shape), Mathf.Min(1f, shape));
            paper.mainTextureScale = part;
            paper.mainTextureOffset = (Vector2.one - part) / 2f;
        }

        private void Copy(bool ours)
        {
            TextMeshPro from = Terminal.myScreenText;
            Vector2 size = from.rectTransform.sizeDelta;
            string look = Computer.Font + ours + Typing() + from.font.GetInstanceID() + size;
            if (ReferenceEquals(from.text, shownText) && look == shownLook)
                return;
            shownText = from.text;
            if (look != shownLook)
            {
                shownLook = look;
                mirror.font = ours ? Fonts.Get(Computer.Font, from.font) : from.font;
                if (ours)
                    Move(mirror, Typing() ? Above : Content, Ink);
                else
                {
                    Panel.Place(mirror.transform, Body, Ink);
                    mirror.transform.localScale = Vector3.one * GameScale;
                    mirror.rectTransform.sizeDelta = size;
                }
                mirror.color = ours ? Color.black : Color.white;
                mirror.characterSpacing = ours ? 0f : from.characterSpacing;
                mirror.wordSpacing = ours ? 0f : from.wordSpacing;
                mirror.lineSpacing = ours ? 0f : from.lineSpacing;
                mirror.paragraphSpacing = ours ? 0f : from.paragraphSpacing;
                mirror.fontStyle = ours ? FontStyles.Normal : from.fontStyle;
                mirror.alignment = ours ? TextAlignmentOptions.TopLeft : from.alignment;
                mirror.margin = ours ? Vector4.zero : from.margin;
                mirror.textWrappingMode = ours ? TextWrappingModes.Normal : from.textWrappingMode;
                mirror.overflowMode = ours ? TextOverflowModes.Overflow : from.overflowMode;
                mirror.richText = from.richText;
                mirror.parseCtrlCharacters = from.parseCtrlCharacters;
                mirror.enableAutoSizing = ours || from.enableAutoSizing;
                mirror.fontSizeMax = ours ? 27f * Pixel / Panel.TextScale * 10f : from.fontSizeMax;
                mirror.fontSizeMin = ours ? mirror.fontSizeMax * 0.45f : from.fontSizeMin;
                if (!mirror.enableAutoSizing)
                    mirror.fontSize = from.fontSize;
            }
            mirror.text = ours ? ComputerMenu.Readable(shownText, Typing()) : shownText;
            if (ours)
                slots = ComputerMenu.Read(shownText);
        }

        private static string Hint(int open)
        {
            return open == Computer.Colors ? "keys: OPTION 1 2 3, then 0 to 9, ENTER saves"
                : open == Computer.Look ? "keys: 1 to 9 wallpaper, OPTION 1 2 3 the rest"
                : open == Computer.Type ? "keys: OPTION 3 is space, ENTER runs it"
                : "touch the screen or use the keys";
        }

        private static string Details()
        {
            NetworkSystem net = NetworkSystem.Instance;
            string mode = Computer.Game.currentGameMode == null ? null : Computer.Game.currentGameMode.Value;
            return "name:  " + Computer.Game.savedName + "\n"
                + "lobby:  " + LobbyInfo.Code + "\n"
                + "players here:  " + (Lobby.InLobby ? net.RoomPlayerCount : 0) + "\n"
                + "players online:  " + (net == null ? 0 : net.GlobalPlayerCount()) + "\n"
                + "region:  " + LobbyInfo.Region + "\n"
                + "game mode:  " + (string.IsNullOrEmpty(mode) ? "-" : mode) + "\n"
                + "people u tagged:  " + MyTags.Count + "\n"
                + "best survival:  " + Music.Clock(Survival.Best) + "\n"
                + "song:  " + Music.Title + "\n"
                + "fernwatch:  " + Plugin.Version;
        }

        private static string Mods()
        {
            StringBuilder text = new StringBuilder("UR MODS (" + Chainloader.PluginInfos.Count + ")\n");
            int left = Commands.Lines - 1;
            foreach (PluginInfo mod in Chainloader.PluginInfos.Values)
            {
                if (left-- == 1 && Chainloader.PluginInfos.Count > Commands.Lines - 1)
                {
                    text.Append("\nand ").Append(Chainloader.PluginInfos.Count - Commands.Lines + 2).Append(" more");
                    break;
                }
                text.Append('\n').Append(mod.Metadata.Name).Append("  ").Append(mod.Metadata.Version);
            }
            return text.ToString();
        }
    }
}
