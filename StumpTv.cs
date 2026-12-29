using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using GorillaLocomotion;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.Video;

namespace FernWatch
{
    internal static class StumpTv
    {
        public static bool Enabled = true;
        public static bool Works = true;

        private const float W = 1120f, H = 562f, Pixel = 1.1165f / W;
        private static readonly Rect ScreenBox = new Rect(10f, 10f, 1100f, 468f), TimeBox = new Rect(306f, 492f, 328f, 54f), VolumeBox = new Rect(798f, 492f, 98f, 54f),
            WelcomeBox = new Rect(34f, 118f, 448f, 340f), NewsBox = new Rect(532f, 118f, 554f, 340f), MessageBox = new Rect(110f, 150f, 900f, 190f);

        private const string BoardPath = "Environment Objects/LocalObjects_Prefab/TreeRoom/TreeRoomInteractables/StaticUnlit/motdscreen";
        private static readonly Vector3 Middle = new Vector3(-0.0122f, -0.2897f, 0.5508f);
        private const float Raise = 0.028f;
        private const float HearFrom = 1.5f, HearTo = 14f, MouseRange = 8f;

        private class Button
        {
            public Rect Box;
            public Renderer Face;
            public Func<string> Art;
            public Func<bool> Works;
            public Action Press;
        }

        private class Page
        {
            public GameObject Root;
            public readonly List<Button> Buttons = new List<Button>();
        }

        private static readonly BoardVideo Video = new BoardVideo();
        private static readonly Button[] Touched = new Button[2];
        private static readonly List<Renderer> Hidden = new List<Renderer>();
        private static readonly List<VODTarget> Paused = new List<VODTarget>();
        private static Texture2D art;
        private static GameObject panel;
        private static Transform board, picture;
        private static Material pictureFace;
        private static Page news, tv, page;
        private static TextMeshPro welcome, notes, message, time, volume;
        private static Button clicked;
        private static Camera camera;
        private static bool mouseDown;
        private static float nextLook, nextWord, nextTap;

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
                if (panel == null)
                    Build();
                if (panel != null)
                    Cover();
            }

            GorillaTagger tagger = GorillaTagger.Instance;
            bool here = panel != null && panel.activeInHierarchy && tagger != null
                && Vector3.Distance(tagger.headCollider.transform.position, panel.transform.position) < HearTo;
            Video.Tick(here && page == tv);
            if (!here)
                return;

            Touch(tagger, 0, tagger.leftHandTriggerCollider);
            Touch(tagger, 1, tagger.rightHandTriggerCollider);
            Click();
            Refresh();
        }

        public static void Remove()
        {
            if (panel == null)
                return;
            Video.Close();
            UnityEngine.Object.Destroy(panel);
            panel = null;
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


        private static void Touch(GorillaTagger tagger, int hand, GameObject tip)
        {
            Button now = null;
            if (tip != null)
            {
                Vector3 finger = panel.transform.InverseTransformPoint(tip.transform.position);
                if (finger.z > -0.06f && finger.z < 0.08f)
                    now = Under(ToPixels(finger));
            }
            if (now == null)
                Touched[hand] = null;
            if (now == null || Touched[hand] != null)
                return;
            Touched[hand] = now;
            if (Time.unscaledTime < nextTap)
                return;
            nextTap = Time.unscaledTime + 0.25f;
            tagger.StartVibration(hand == 0, tagger.tapHapticStrength / 2f, tagger.tapHapticDuration);
            now.Press();
            nextWord = 0f;
        }

        private static void Click()
        {
            Mouse mouse = Mouse.current;
            bool down = mouse != null && mouse.leftButton.isPressed, started = down && !mouseDown;
            mouseDown = down;
            if (!down)
                clicked = null;
            if (mouse == null || Keyboard.current == null || !Keyboard.current.xKey.isPressed || Watch.OnComputer)
                return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (camera == null)
                camera = Watch.FindComputer();
            if (camera == null)
                return;

            Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            float hit;
            if (Vector3.Dot(ray.direction, panel.transform.forward) <= 0f || !new Plane(-panel.transform.forward, panel.transform.position).Raycast(ray, out hit) || hit > MouseRange)
                return;
            Vector2 at = ToPixels(panel.transform.InverseTransformPoint(ray.GetPoint(hit)));
            if (!new Rect(0f, 0f, W, H).Contains(at) || GTPlayer.Instance != null
                && Physics.Raycast(ray, hit - 0.05f, GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore))
                return;
            if (!started)
                return;
            clicked = Under(at);
            if (clicked == null)
                return;
            clicked.Press();
            nextWord = 0f;
        }

        private static Vector2 ToPixels(Vector3 at)
        {
            return new Vector2(at.x / Pixel + W / 2f, H / 2f - at.y / Pixel);
        }

        private static Button Under(Vector2 at)
        {
            foreach (Button button in page.Buttons)
                if (button.Box.Contains(at) && button.Works())
                    return button;
            return null;
        }

        private static void Open(Page wanted)
        {
            page.Root.SetActive(false);
            page = wanted;
            page.Root.SetActive(true);
            Video.Look();
        }


        private static void Refresh()
        {
            foreach (Button button in page.Buttons)
            {
                bool held = clicked == button || Touched[0] == button || Touched[1] == button;
                Show(button.Face, button.Art() + (!button.Works() ? ":dim" : held ? ":down" : ""));
            }
            if (page == tv)
            {
                bool shown = Video.Picture != null;
                if (picture.gameObject.activeSelf != shown)
                    picture.gameObject.SetActive(shown);
                if (shown && pictureFace.mainTexture != Video.Picture)
                {
                    pictureFace.mainTexture = Video.Picture;
                    Place(picture, Fit(ScreenBox, Video.Shape), 0.001f);
                }
            }
            if (Time.unscaledTime < nextWord)
                return;
            nextWord = Time.unscaledTime + 0.2f;
            if (page == tv)
            {
                message.text = Video.Message;
                time.text = Video.Status;
                volume.text = Video.Muted ? "MUTED" : Percent(Video.Volume);
                volume.color = Video.Muted ? new Color(1f, 0.23f, 0.19f) : (Color)Music.Led;
            }
            else
            {
                welcome.text = Welcome();
                notes.text = News.Text;
            }
        }

        internal static Rect Fit(Rect area, float shape)
        {
            float wide = Mathf.Min(area.width, area.height * shape), tall = wide / shape;
            return new Rect(area.center.x - wide / 2f, area.center.y - tall / 2f, wide, tall);
        }

        internal static string Percent(float part)
        {
            return Mathf.RoundToInt(part * 100f) + "%";
        }

        private static string Welcome()
        {
            return "<color=#00e800>fernwatch " + Plugin.Version + "</color>\n\n"
                + "<b>use the watch:</b> hold X on your left controller and tap it. tap the fern logo for the next page\n\n"
                + "<b>on pc:</b> hold Z to see the watch, and X to click on it or on this board";
        }

        private static void Build()
        {
            GameObject found = GameObject.Find(BoardPath);
            if (found == null)
                return;
            board = found.transform;
            panel = new GameObject("Fern Stump Board");
            Transform root = panel.transform;
            root.SetParent(board, false);
            root.rotation = Quaternion.LookRotation(board.up, board.forward);
            root.position = board.TransformPoint(Middle) - root.forward * Raise;
            root.localScale = Vector3.one / board.lossyScale.x;

            GameObject back = Art.Primitive(root, PrimitiveType.Cube, "Back");
            back.transform.localPosition = new Vector3(0f, 0f, 0.0105f);
            back.transform.localScale = new Vector3(W * Pixel, H * Pixel, 0.02f);
            back.GetComponent<Renderer>().material = Art.Unlit(null, new Color32(16, 24, 12, 255));

            news = NewPage("news");
            welcome = Text(news, WelcomeBox, 27f, Color.white, TextAlignmentOptions.TopLeft, true);
            notes = Text(news, NewsBox, 27f, Color.white, TextAlignmentOptions.TopLeft, false);
            Add(news, 862f, 240f, () => "videos", () => true, () => Open(tv));

            tv = NewPage("tv");
            picture = Quad(tv, "Picture", ScreenBox, 0.001f).transform;
            pictureFace = picture.GetComponent<Renderer>().material = Art.Unlit(null, Color.white);
            picture.gameObject.SetActive(false);
            message = Text(tv, MessageBox, 40f, Music.Soft, TextAlignmentOptions.Center, false);
            time = Text(tv, TimeBox, 34f, Music.Led, TextAlignmentOptions.Center, false);
            volume = Text(tv, VolumeBox, 34f, Music.Led, TextAlignmentOptions.Center, false);
            time.textWrappingMode = volume.textWrappingMode = TextWrappingModes.NoWrap;
            Add(tv, 10f, 66f, () => "back", () => Video.Count > 1, () => Video.Step(-1));
            Add(tv, 82f, 66f, () => Video.Playing ? "pause" : "play", () => Video.Count > 0, Video.PlayPause);
            Add(tv, 154f, 66f, () => "stop", () => Video.Started, Video.Stop);
            Add(tv, 226f, 66f, () => "skip", () => Video.Count > 1, () => Video.Step(1));
            Add(tv, 648f, 66f, () => Video.Muted ? "muted" : "sound", () => true, () => Video.Muted = !Video.Muted);
            Add(tv, 720f, 66f, () => "minus", () => Video.Volume > 0f, () => Video.Louder(-1));
            Add(tv, 908f, 66f, () => "plus", () => Video.Volume < 1f || Video.Muted, () => Video.Louder(1));
            Add(tv, 980f, 130f, () => "motd", () => true, () => Open(news));

            tv.Root.SetActive(false);
            page = news;
            Video.Open(root.position, HearFrom, HearTo);
            Plugin.Log.LogInfo("Stump board is up. Videos go in " + BoardVideo.Folder);
        }

        private static Page NewPage(string face)
        {
            Page made = new Page { Root = new GameObject(face) };
            made.Root.transform.SetParent(panel.transform, false);
            Renderer background = Quad(made, "Background", new Rect(0f, 0f, W, H), 0f);
            Show(background, face);
            return made;
        }

        private static void Add(Page to, float x, float width, Func<string> look, Func<bool> works, Action press)
        {
            Rect box = new Rect(x, 486f, width, 66f);
            to.Buttons.Add(new Button { Box = box, Face = Quad(to, "Button", box, 0.002f), Art = look, Works = works, Press = press });
        }

        private static Renderer Quad(Page to, string name, Rect box, float raise)
        {
            GameObject quad = Art.Primitive(to.Root.transform, PrimitiveType.Quad, name);
            Place(quad.transform, box, raise);
            Renderer renderer = quad.GetComponent<Renderer>();
            renderer.material = Art.Unlit(Drawing(), Color.white);
            return renderer;
        }

        private static void Place(Transform thing, Rect box, float raise)
        {
            thing.localPosition = new Vector3((box.center.x - W / 2f) * Pixel, (H / 2f - box.center.y) * Pixel, -raise);
            thing.localScale = new Vector3(box.width * Pixel, box.height * Pixel, 1f);
        }

        private static void Show(Renderer renderer, string piece)
        {
            Rect at = BoardArt.Pieces[piece];
            Material material = renderer.material;
            material.mainTextureScale = new Vector2(at.width / BoardArt.Width, at.height / BoardArt.Height);
            material.mainTextureOffset = new Vector2(at.x / BoardArt.Width, 1f - at.yMax / BoardArt.Height);
        }

        private static Texture2D Drawing()
        {
            return art != null ? art : art = Art.Load("FernBoard.png");
        }

        private static TextMeshPro Text(Page to, Rect box, float size, Color color, TextAlignmentOptions side, bool rich)
        {
            const float scale = 0.02f;
            TextMeshPro text = new GameObject("Text").AddComponent<TextMeshPro>();
            text.transform.SetParent(to.Root.transform, false);
            Place(text.transform, box, 0.003f);
            text.transform.localScale = Vector3.one * scale;
            text.rectTransform.sizeDelta = new Vector2(box.width * Pixel / scale, box.height * Pixel / scale);
            if (Watch.Letters() != null)
                text.font = Watch.Letters();
            text.richText = rich;
            text.parseCtrlCharacters = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.enableAutoSizing = true;
            text.fontSizeMax = size * Pixel / scale * 10f;
            text.fontSizeMin = text.fontSizeMax * 0.65f;
            text.color = color;
            text.alignment = side;
            return text;
        }
    }

    internal class BoardVideo
    {
        private static readonly string[] Kinds = { ".mp4", ".m4v", ".mov", ".webm", ".wmv", ".avi" };
        private const int Biggest = 1920;

        public static string Folder { get { return Path.Combine(Paths.GameRootPath, "FernWatch", "videos"); } }

        public float Volume = 0.5f;
        public bool Muted;
        public bool Playing { get; private set; }
        public bool Started { get; private set; }
        public RenderTexture Picture { get; private set; }
        public float Shape { get; private set; }
        public int Count { get { return files.Length; } }

        private string[] files = new string[0];
        private string current, problem;
        private bool ready, running;
        private float nextLook;
        private VideoPlayer player;
        private AudioSource sound;

        public void Open(Vector3 at, float hearFrom, float hearTo)
        {
            Close();
            GameObject host = new GameObject("Fern Stump TV");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.transform.position = at;
            sound = host.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 1f;
            sound.dopplerLevel = 0f;
            sound.rolloffMode = AudioRolloffMode.Linear;
            sound.minDistance = hearFrom;
            sound.maxDistance = hearTo;

            player = host.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.skipOnDrop = true;
            player.source = VideoSource.Url;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.aspectRatio = VideoAspectRatio.Stretch;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            player.controlledAudioTrackCount = 1;
            player.EnableAudioTrack(0, true);
            player.SetTargetAudioSource(0, sound);
            player.prepareCompleted += Prepared;
            player.loopPointReached += done => Stop();
            player.errorReceived += Failed;
            Look();
        }

        public void Close()
        {
            Stop();
            if (player != null)
                UnityEngine.Object.Destroy(player.gameObject);
            player = null;
            sound = null;
        }

        public void Look()
        {
            nextLook = Time.unscaledTime + 3f;
            try
            {
                Directory.CreateDirectory(Folder);
                files = Videos(Directory.GetFiles(Folder));
            }
            catch (Exception e)
            {
                files = new string[0];
                Plugin.Log.LogWarning("Could not look for videos: " + e.Message);
            }
            if (!Started && Array.IndexOf(files, current) < 0)
            {
                current = files.Length > 0 ? files[0] : null;
                problem = null;
            }
        }

        internal static string[] Videos(string[] all)
        {
            List<string> found = new List<string>();
            foreach (string file in all)
                if (Array.IndexOf(Kinds, Path.GetExtension(file).ToLowerInvariant()) >= 0)
                    found.Add(file);
            found.Sort(StringComparer.OrdinalIgnoreCase);
            return found.ToArray();
        }

        public void Tick(bool watching)
        {
            if (player == null)
                return;
            sound.volume = Volume;
            sound.mute = Muted;
            if (watching && !Started && Time.unscaledTime >= nextLook)
                Look();
            bool wanted = watching && ready && Playing;
            if (wanted == running)
                return;
            running = wanted;
            if (wanted)
                player.Play();
            else
                player.Pause();
        }

        public void PlayPause()
        {
            if (Started)
            {
                Playing = !Playing;
                return;
            }
            if (current == null)
                return;
            problem = null;
            Started = Playing = true;
            player.url = current;
            player.Prepare();
        }

        public void Stop()
        {
            if (player != null)
            {
                player.Stop();
                player.targetTexture = null;
            }
            Started = Playing = ready = running = false;
            if (Picture != null)
            {
                Picture.Release();
                UnityEngine.Object.Destroy(Picture);
            }
            Picture = null;
        }

        public void Step(int way)
        {
            if (files.Length == 0)
                return;
            bool goOn = Playing;
            Stop();
            problem = null;
            current = files[Next(Array.IndexOf(files, current), way, files.Length)];
            if (goOn)
                PlayPause();
        }

        internal static int Next(int at, int way, int count)
        {
            return at < 0 ? 0 : (at + way + count) % count;
        }

        public void Louder(int way)
        {
            Volume = Mathf.Clamp01(Mathf.Round(Volume * 10f + way) / 10f);
            if (way > 0)
                Muted = false;
        }

        private void Prepared(VideoPlayer source)
        {
            if (!Started)
                return;
            float wide = Mathf.Max(1f, source.width), tall = Mathf.Max(1f, source.height);
            float stretch = source.pixelAspectRatioNumerator > 0 && source.pixelAspectRatioDenominator > 0
                ? (float)source.pixelAspectRatioNumerator / source.pixelAspectRatioDenominator : 1f;
            Shape = wide * stretch / tall;
            float scale = Mathf.Min(1f, Biggest / Mathf.Max(wide, tall));
            Picture = new RenderTexture(Mathf.Max(1, Mathf.RoundToInt(wide * scale)), Mathf.Max(1, Mathf.RoundToInt(tall * scale)), 0);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = Picture;
            GL.Clear(false, true, Color.black);
            RenderTexture.active = before;
            source.targetTexture = Picture;
            ready = true;
        }

        private void Failed(VideoPlayer source, string why)
        {
            Plugin.Log.LogWarning("Could not play " + current + ": " + why);
            Stop();
            problem = "can't play " + Path.GetFileName(current) + "\ntry it as a normal mp4 (h264)";
        }

        public string Message
        {
            get
            {
                if (Picture != null)
                    return "";
                if (problem != null)
                    return problem;
                if (current == null)
                    return "no videos yet!\nput some in Gorilla Tag\\FernWatch\\videos";
                return Path.GetFileNameWithoutExtension(current) + (Started ? "\nloading..." : "\npress play");
            }
        }

        public string Status
        {
            get
            {
                if (!Started)
                    return current == null ? "no videos" : "stopped";
                return !ready ? "loading..." : Left(player.length - player.time) + (Playing ? " left" : " left, paused");
            }
        }

        internal static string Left(double seconds)
        {
            int left = Math.Max(0, (int)Math.Ceiling(seconds));
            return left >= 3600 ? string.Format("{0}:{1:00}:{2:00}", left / 3600, left / 60 % 60, left % 60) : string.Format("{0}:{1:00}", left / 60, left % 60);
        }
    }

    internal static class News
    {
        private const string Latest = "https://api.github.com/repos/FernGT/FernWatch/releases/latest";
        private const float Again = 900f;

        public static string Text = "loading...";
        private static UnityWebRequest request;
        private static bool loaded;
        private static float nextAsk;

#pragma warning disable 0649
        [Serializable]
        private class Release
        {
            public string tag_name, body;
        }
#pragma warning restore 0649

        public static void Tick()
        {
            if (request == null)
            {
                if (Time.unscaledTime < nextAsk)
                    return;
                nextAsk = Time.unscaledTime + Again;
                request = UnityWebRequest.Get(Latest);
                request.timeout = 20;
                request.SendWebRequest();
                return;
            }
            if (!request.isDone)
                return;
            UnityWebRequest done = request;
            request = null;
            try
            {
                if (done.result != UnityWebRequest.Result.Success)
                    throw new IOException(done.error);
                Release release = JsonUtility.FromJson<Release>(done.downloadHandler.text);
                Text = "fernwatch " + release.tag_name.TrimStart('v') + "\n\n" + Plain(release.body);
                loaded = true;
            }
            catch (Exception e)
            {
                if (!loaded)
                    Text = "couldn't load the update notes.\ni'll try again in a bit";
                Plugin.Log.LogInfo("Couldn't load the update notes: " + e.Message);
            }
            finally
            {
                done.Dispose();
            }
        }

        internal static string Plain(string body)
        {
            List<string> lines = new List<string>();
            foreach (string raw in (body ?? "").Replace("\r", "").Split(new[] { '\n' }))
            {
                string line = raw.Trim();
                if (line.StartsWith("to update", StringComparison.OrdinalIgnoreCase) || line.StartsWith("<") || line.StartsWith("!["))
                    continue;
                line = Regex.Replace(line, @"^#+\s*", "");
                line = Regex.Replace(line, @"^[-*]\s+", "\u2022 ");
                line = Regex.Replace(line, @"\[([^\]]*)\]\([^)]*\)", "$1");
                line = Regex.Replace(line, @"\*\*|`|[\uD800-\uDFFF]", "");
                if (line.Length > 0 || lines.Count > 0 && lines[lines.Count - 1].Length > 0)
                    lines.Add(line);
            }
            return string.Join("\n", lines.ToArray()).Trim();
        }
    }
}
