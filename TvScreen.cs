using System;
using System.IO;
using TMPro;
using UnityEngine;

namespace FernWatch
{
    internal class TvLayout
    {
        public string Background;
        public Rect Screen, Message, Time, Volume;
        public Rect Back, Play, Stop, Skip, Loop, List, Sound, Quieter, Louder;
    }

    internal class TvScreen
    {
        public const int PerPage = 8;

        public readonly PanelPage Page;
        public Func<string> Instead = () => null;

        private readonly Panel panel;
        private readonly VideoShelf shelf = new VideoShelf(BoardVideo.Folder);
        private readonly BoardVideo video;
        private readonly Rect area;
        private readonly Transform picture;
        private readonly Material pictureFace;
        private readonly TextMeshPro message, time, volume, where;
        private readonly TextMeshPro[] names = new TextMeshPro[PerPage];
        private readonly GameObject list;
        private bool listing;
        private int part;

        public TvScreen(Panel panel, BoardVideo video, TvLayout at)
        {
            this.panel = panel;
            this.video = video;
            area = at.Screen;
            Page = panel.NewPage(at.Background);
            Transform root = Page.Root.transform;

            picture = panel.Quad(Page, "Picture", area, 0.001f).transform;
            pictureFace = picture.GetComponent<Renderer>().material = Art.Unlit(null, Color.white);
            picture.gameObject.SetActive(false);
            message = panel.Text(root, at.Message, 0.002f, 40f, Music.Soft, TextAlignmentOptions.Center, false);
            time = Line(root, at.Time, 0.003f, 34f, TextAlignmentOptions.Center);
            volume = Line(root, at.Volume, 0.003f, 34f, TextAlignmentOptions.Center);

            Add(at.Back, () => "back", () => video.Count > 1, () => video.Step(-1));
            Add(at.Play, () => video.Playing ? "pause" : "play", () => video.Count > 0, video.PlayPause);
            Add(at.Stop, () => "stop", () => video.Started, video.Stop);
            Add(at.Skip, () => "skip", () => video.Count > 1, () => video.Step(1));
            Add(at.Loop, () => video.Loop ? "looping" : "loop", () => true, video.Repeat);
            Add(at.List, () => "list", () => true, OpenList);
            Add(at.Sound, () => video.Muted ? "muted" : "sound", () => true, () => video.Muted = !video.Muted);
            Add(at.Quieter, () => "minus", () => video.Volume > 0f, () => video.Louder(-1));
            Add(at.Louder, () => "plus", () => video.Volume < 1f || video.Muted, () => video.Louder(1));

            list = new GameObject("List");
            list.transform.SetParent(root, false);
            Renderer dark = panel.Quad(Page, "Dark", area, 0.004f);
            dark.material = Art.Unlit(null, Color.black);
            dark.transform.SetParent(list.transform, true);
            const float gap = 8f, low = 66f;
            float wide = (area.width - gap * 3f) / 2f, tall = (area.height - low - gap * 6f) / 4f;
            for (int i = 0; i < PerPage; i++)
            {
                int place = i;
                Rect box = new Rect(area.x + gap + i % 2 * (wide + gap), area.y + gap + i / 2 * (tall + gap), wide, tall);
                PanelButton row = panel.Add(Page, box, 0.006f, () => (shelf.IsFolder(Index(place)) ? "folder" : "row") + (shelf.Holds(Index(place), video.Current) ? ":on" : ""), () => Pick(Index(place)));
                row.Shown = () => listing && Index(place) < shelf.Count;
                names[i] = Line(list.transform, new Rect(box.x + 20f, box.y + 10f, box.width - 40f, box.height - 20f), 0.008f, 34f, TextAlignmentOptions.MidlineLeft);
            }
            float bottom = area.yMax - gap - low;
            panel.Add(Page, new Rect(area.x + gap, bottom, 130f, low), 0.006f, () => "up", GoUp).Shown = () => listing && !shelf.Top;
            Turn(new Rect(area.x + gap * 2f + 130f, bottom, 130f, low), "before", -1);
            Turn(new Rect(area.xMax - gap - 130f, bottom, 130f, low), "after", 1);
            where = Line(list.transform, new Rect(area.x + 286f, bottom, area.width - 434f, low), 0.008f, 30f, TextAlignmentOptions.Center);
            where.color = Music.Soft;
            list.SetActive(false);
        }

        private int Pages { get { return PagesFor(shelf.Count); } }

        internal static int PagesFor(int count)
        {
            return Mathf.Max(1, (count + PerPage - 1) / PerPage);
        }

        private int Index(int place)
        {
            return part * PerPage + place;
        }

        private void Add(Rect box, Func<string> look, Func<bool> works, Action press)
        {
            panel.Add(Page, box, 0.002f, look, press).Works = works;
        }

        private void Turn(Rect box, string look, int way)
        {
            PanelButton button = panel.Add(Page, box, 0.006f, () => look, () => part = Mathf.Clamp(part + way, 0, Pages - 1));
            button.Shown = () => listing && Pages > 1;
            button.Works = () => part + way >= 0 && part + way < Pages;
        }

        private TextMeshPro Line(Transform to, Rect box, float raise, float size, TextAlignmentOptions side)
        {
            TextMeshPro text = panel.Text(to, box, raise, size, Music.Led, side, false);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        private void OpenList()
        {
            if (listing)
            {
                CloseList();
                return;
            }
            video.Look();
            listing = true;
            shelf.Go(video.Current == null ? null : Path.GetDirectoryName(video.Current));
            part = shelf.Find(video.Current) / PerPage;
            list.SetActive(true);
        }

        public void CloseList()
        {
            listing = false;
            list.SetActive(false);
        }

        private void Pick(int at)
        {
            string path = shelf.PathOf(at);
            if (path == null)
                return;
            if (shelf.IsFolder(at))
            {
                shelf.Go(path);
                part = 0;
                return;
            }
            video.Choose(path);
            CloseList();
        }

        private void GoUp()
        {
            part = shelf.Find(shelf.Up()) / PerPage;
        }

        private string Where()
        {
            if (shelf.Count == 0)
                return shelf.Top ? "put videos in FernWatch\\videos" : shelf.Title + " is empty";
            string pages = Pages > 1 ? (part + 1) + " of " + Pages : "";
            return shelf.Top ? (Pages > 1 ? "page " + pages : "tap one to play it") : shelf.Title + (Pages > 1 ? "  " + pages : "");
        }

        public void Refresh(bool words)
        {
            string instead = Instead();
            bool shown = video.Picture != null && instead == null;
            if (picture.gameObject.activeSelf != shown)
                picture.gameObject.SetActive(shown);
            if (shown && pictureFace.mainTexture != video.Picture)
            {
                pictureFace.mainTexture = video.Picture;
                panel.Place(picture, Fit(area, video.Shape), 0.001f);
            }
            if (!words)
                return;
            message.text = instead ?? video.Message;
            time.text = video.Status;
            volume.text = video.Muted ? "MUTED" : Percent(video.Volume);
            volume.color = video.Muted ? new Color(1f, 0.23f, 0.19f) : (Color)Music.Led;
            if (!listing)
                return;
            part = Mathf.Clamp(part, 0, Pages - 1);
            for (int i = 0; i < PerPage; i++)
            {
                names[i].text = shelf.Name(Index(i));
                names[i].margin = new Vector4(shelf.IsFolder(Index(i)) ? 68f * panel.Pixel / Panel.TextScale : 0f, 0f, 0f, 0f);
                names[i].color = shelf.Holds(Index(i), video.Current) ? new Color(1f, 0.83f, 0f) : Color.white;
            }
            where.text = Where();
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
    }
}
