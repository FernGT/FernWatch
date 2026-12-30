using System;
using System.Collections.Generic;
using GorillaLocomotion;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

namespace FernWatch
{
    internal static class StumpTv
    {
        public static bool Enabled = true;
        public static bool Works = true;

        private const float W = 1120f, H = 562f, Pixel = 1.1165f / W;
        private static readonly Rect WelcomeBox = new Rect(34f, 118f, 448f, 340f), NewsBox = new Rect(532f, 118f, 554f, 340f);
        private static readonly TvLayout Layout = new TvLayout
        {
            Background = "tv", Screen = new Rect(10f, 10f, 1100f, 468f), Message = new Rect(110f, 150f, 900f, 190f), Time = new Rect(448f, 492f, 182f, 54f), Volume = new Rect(798f, 492f, 98f, 54f),
            Back = Low(10f, 66f), Play = Low(82f, 66f), Stop = Low(154f, 66f), Skip = Low(226f, 66f), Loop = Low(298f, 66f), List = Low(370f, 66f),
            Sound = Low(648f, 66f), Quieter = Low(720f, 66f), Louder = Low(908f, 66f)
        };

        private const string BoardPath = "Environment Objects/LocalObjects_Prefab/TreeRoom/TreeRoomInteractables/StaticUnlit/motdscreen";
        private static readonly Vector3 Middle = new Vector3(-0.0122f, -0.2897f, 0.5508f);
        private static readonly Vector3 DeskSpot = new Vector3(-0.12f, -0.505f, -0.32f), DeskBack = new Vector3(-0.19f, 0f, 0.98f);
        private const float Raise = 0.028f;
        private const float HearFrom = 1.5f, HearTo = 14f, MouseRange = 8f;

        public static readonly BoardVideo Video = new BoardVideo();
        private static readonly List<Renderer> Hidden = new List<Renderer>();
        private static readonly List<VODTarget> Paused = new List<VODTarget>();
        private static GameObject root, shelf;
        private static Transform board, dock;
        private static Panel panel, bring;
        private static PanelPage news;
        private static TvScreen tv;
        private static TextMeshPro welcome, notes;
        private static Camera camera;
        private static bool mouseDown;
        private static float nextLook, nextWord;

        public static void Tick()
        {
            if (!Enabled)
            {
                Remove();
                return;
            }
            News.Tick();
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + 2f;
                if (root == null)
                    Build();
                if (root != null)
                    Cover();
            }

            GorillaTagger tagger = GorillaTagger.Instance;
            if (tagger == null)
            {
                Video.Tick(false);
                return;
            }
            PortableTv.Tick(tagger, root == null ? null : dock);
            Vector3 head = tagger.headCollider.transform.position;
            float toBoard = root != null && root.activeInHierarchy ? Vector3.Distance(head, root.transform.position) : float.MaxValue;
            float toBox = PortableTv.Out ? Vector3.Distance(head, PortableTv.Position) : float.MaxValue;
            bool here = toBoard < HearTo, beside = toBox < HearTo;
            float showing = here && panel.Page == tv.Page ? toBoard : float.MaxValue;
            if (beside || showing < HearTo)
                Video.MoveTo(toBox < showing ? PortableTv.Position : root.transform.position);
            Video.Tick(beside || showing < HearTo);

            if (here)
            {
                Touch(tagger, panel);
                if (shelf.activeSelf != PortableTv.Out)
                    shelf.SetActive(PortableTv.Out);
                if (PortableTv.Out)
                    Touch(tagger, bring);
            }
            if (beside)
                PortableTv.Touch(tagger);
            Click(tagger, here, here || beside);

            bool words = Time.unscaledTime >= nextWord;
            if (words)
                nextWord = Time.unscaledTime + 0.2f;
            if (here || beside)
                PortableTv.Refresh(words);
            if (!here)
                return;
            panel.Dress();
            if (PortableTv.Out)
                bring.Dress();
            if (panel.Page == tv.Page)
                tv.Refresh(words);
            else if (words)
            {
                welcome.text = Welcome();
                notes.text = News.Text;
            }
        }

        public static int Walls
        {
            get { return (GTPlayer.Instance == null ? 1 : (int)GTPlayer.Instance.locomotionEnabledLayers) & ~(1 << PortableTv.Layer); }
        }

        public static void Reword()
        {
            nextWord = 0f;
        }

        public static Camera Eye()
        {
            if (camera == null)
                camera = Watch.FindComputer();
            return camera;
        }

        public static void Remove()
        {
            if (Video.Ready)
                Video.Close();
            PortableTv.Remove();
            if (root != null)
                UnityEngine.Object.Destroy(root);
            root = null;
            foreach (Renderer text in Hidden)
                if (text != null)
                    text.forceRenderingOff = false;
            foreach (VODTarget target in Paused)
                if (target != null)
                    target.enabled = true;
            Hidden.Clear();
            Paused.Clear();
        }

        private static void Cover()
        {
            foreach (VODTarget target in board.GetComponentsInChildren<VODTarget>(true))
                if (target.enabled)
                {
                    target.enabled = false;
                    Paused.Add(target);
                }
            Transform room = board;
            while (room.parent != null && room.name != "TreeRoom")
                room = room.parent;
            foreach (TMP_Text text in room.GetComponentsInChildren<TMP_Text>(true))
            {
                Renderer drawn = text.name.StartsWith("motd", StringComparison.Ordinal) ? text.GetComponent<Renderer>() : null;
                if (drawn == null || drawn.forceRenderingOff)
                    continue;
                drawn.forceRenderingOff = true;
                Hidden.Add(drawn);
            }
        }

        private static void Touch(GorillaTagger tagger, Panel shown)
        {
            if (shown.Touch(tagger, 0, tagger.leftHandTriggerCollider) | shown.Touch(tagger, 1, tagger.rightHandTriggerCollider))
                Reword();
        }

        private static void Click(GorillaTagger tagger, bool here, bool near)
        {
            Mouse mouse = Mouse.current;
            bool down = mouse != null && mouse.leftButton.isPressed, started = down && !mouseDown;
            mouseDown = down;
            if (!down)
            {
                if (root != null)
                {
                    panel.Unclick();
                    bring.Unclick();
                }
                PortableTv.Unclick();
            }
            if (!near || mouse == null || Keyboard.current == null || !Keyboard.current.xKey.isPressed || Watch.OnComputer || Shork.OnMouse)
                return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (!started || Eye() == null)
                return;

            Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            float best = MouseRange, hit;
            int on = 0;
            PanelButton button = null, under;
            if (here && panel.Aim(ray, out hit, out under) && hit < best)
            {
                best = hit;
                on = 1;
                button = under;
            }
            if (here && PortableTv.Out && bring.Aim(ray, out hit, out under) && hit < best)
            {
                best = hit;
                on = 2;
                button = under;
            }
            if (PortableTv.Aim(ray, out hit, out under) && hit < best)
            {
                best = hit;
                on = 3;
                button = under;
            }
            if (on != 0 && Physics.Raycast(ray, best - 0.05f, Walls, QueryTriggerInteraction.Ignore))
                on = 0;

            if (on != 0 && button != null)
            {
                if (on == 3)
                    PortableTv.Click(button);
                else
                    (on == 1 ? panel : bring).Click(button);
            }
            else if (PortableTv.OnMouse)
                PortableTv.PutDown(tagger, root == null ? null : dock);
            else if (on == 3)
                PortableTv.Grab();
            Reword();
        }

        private static string Welcome()
        {
            return "<color=#00e800>fernwatch " + Plugin.Version + "</color>\n\n"
                + "<b>use the watch:</b> hold X on your left controller and tap it. tap the fern logo for the next page\n\n"
                + "<b>on pc:</b> hold Z to see the watch, and X to click on it or on this board\n\n"
                + "<b>the little tv:</b> take it with u anywhere!";
        }

        private static Rect Low(float x, float width)
        {
            return new Rect(x, 486f, width, 66f);
        }

        private static void Build()
        {
            GameObject found = GameObject.Find(BoardPath);
            if (found == null)
                return;
            board = found.transform;
            root = new GameObject("Fern Stump Board");
            Transform at = root.transform;
            at.SetParent(board, false);
            at.rotation = Quaternion.LookRotation(board.up, board.forward);
            at.position = board.TransformPoint(Middle) - at.forward * Raise;
            at.localScale = Vector3.one / board.lossyScale.x;
            Block(at, "Back", new Vector3(0f, 0f, 0.0105f), new Vector3(W * Pixel, H * Pixel, 0.02f));

            panel = new Panel(at, W, H, Pixel);
            news = panel.NewPage("news");
            welcome = panel.Text(news.Root.transform, WelcomeBox, 0.003f, 27f, Color.white, TextAlignmentOptions.TopLeft, true);
            notes = panel.Text(news.Root.transform, NewsBox, 0.003f, 27f, Color.white, TextAlignmentOptions.TopLeft, false);
            tv = new TvScreen(panel, Video, Layout);
            panel.Add(news, Low(862f, 240f), 0.002f, () => "videos", () => { panel.Open(tv.Page); Video.Look(); });
            panel.Add(tv.Page, Low(980f, 130f), 0.002f, () => "motd", () => { tv.CloseList(); panel.Open(news); });
            panel.Open(news);
            BuildDock(at);

            if (!Video.Ready)
                Video.Open(HearFrom, HearTo);
            Plugin.Log.LogInfo("Stump board is up. Videos go in " + BoardVideo.Folder);
        }

        private static void BuildDock(Transform at)
        {
            const float wide = PortableTv.Wide * PortableTv.Small, deep = PortableTv.Deep * PortableTv.Small, mat = 0.008f;
            Vector3 desk = at.TransformPoint(DeskSpot);
            RaycastHit hit;
            if (Physics.Raycast(desk + Vector3.up * 0.1f, Vector3.down, out hit, 0.25f, Walls, QueryTriggerInteraction.Ignore))
                desk = hit.point;
            dock = new GameObject("Dock").transform;
            dock.SetParent(at, false);
            dock.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(at.TransformDirection(DeskBack), Vector3.up));
            float high = mat + (PortableTv.Tall / 2f + PortableTv.Foot) * PortableTv.Small;
            dock.position = desk + Vector3.up * high;
            Block(dock, "Mat", new Vector3(0f, mat / 2f - high, 0f), new Vector3(wide + 0.02f, mat, deep + 0.02f));

            shelf = new GameObject("Bring");
            shelf.transform.SetParent(dock, false);
            shelf.transform.localPosition = new Vector3(0f, mat + 0.036f - high, 0f);
            Block(shelf.transform, "Sign", new Vector3(0f, 0f, 0.0115f), new Vector3(wide, 0.072f, 0.02f));
            bring = new Panel(shelf.transform, 340f, 66f, 0.0008f);
            PanelPage page = new PanelPage { Root = new GameObject("Page") };
            page.Root.transform.SetParent(shelf.transform, false);
            bring.Open(page);
            bring.Add(page, new Rect(0f, 0f, 340f, 66f), 0f, () => "return", PortableTv.Home);
            shelf.SetActive(false);
        }

        private static void Block(Transform to, string name, Vector3 at, Vector3 size)
        {
            GameObject made = Art.Primitive(to, PrimitiveType.Cube, name);
            made.transform.localPosition = at;
            made.transform.localScale = size;
            made.GetComponent<Renderer>().material = Art.Unlit(null, new Color32(16, 24, 12, 255));
        }
    }
}
