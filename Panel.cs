using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FernWatch
{
    internal class PanelButton
    {
        public Rect Box;
        public Renderer Face;
        public Func<string> Art;
        public Func<bool> Works = () => true;
        public Func<bool> Shown = () => true;
        public Action Press;
    }

    internal class PanelPage
    {
        public GameObject Root;
        public readonly List<PanelButton> Buttons = new List<PanelButton>();
    }

    internal class Panel
    {
        public readonly Transform Root;
        public readonly float W, H, Pixel;
        public PanelPage Page { get; private set; }

        public const float TextScale = 0.02f;
        private const float Near = 0.015f, Behind = 0.08f;
        private static Texture2D art;
        private static float nextTap;
        private static readonly PanelButton Nothing = new PanelButton();
        private readonly PanelButton[] touched = new PanelButton[2];
        private PanelButton clicked;

        public Panel(Transform root, float w, float h, float pixel)
        {
            Root = root;
            W = w;
            H = h;
            Pixel = pixel;
        }

        public PanelPage NewPage(string background)
        {
            PanelPage made = new PanelPage { Root = new GameObject(background) };
            made.Root.transform.SetParent(Root, false);
            made.Root.SetActive(false);
            Show(Quad(made, "Background", new Rect(0f, 0f, W, H), 0f), background);
            return made;
        }

        public void Open(PanelPage wanted)
        {
            if (Page != null)
                Page.Root.SetActive(false);
            Page = wanted;
            Page.Root.SetActive(true);
        }

        public PanelButton Add(PanelPage to, Rect box, float raise, Func<string> look, Action press)
        {
            PanelButton made = new PanelButton { Box = box, Face = Quad(to, "Button", box, raise), Art = look, Press = press };
            to.Buttons.Add(made);
            return made;
        }

        public bool Touch(GorillaTagger tagger, int hand, GameObject tip)
        {
            PanelButton now = null;
            if (tip != null)
            {
                Vector3 finger = Root.InverseTransformPoint(tip.transform.position);
                if (finger.z > -Near && finger.z < Behind)
                    now = Under(ToPixels(finger));
            }
            if (now == null)
                touched[hand] = null;
            if (now == null || touched[hand] != null)
                return false;
            touched[hand] = now;
            if (Time.unscaledTime < nextTap)
                return false;
            nextTap = Time.unscaledTime + 0.25f;
            tagger.StartVibration(hand == 0, tagger.tapHapticStrength / 2f, tagger.tapHapticDuration);
            now.Press();
            return true;
        }

        public void Ignore(int hand)
        {
            touched[hand] = Nothing;
        }

        public void Unclick()
        {
            clicked = null;
        }

        public void Click(PanelButton button)
        {
            clicked = button;
            button.Press();
        }

        public bool Aim(Ray ray, out float hit, out PanelButton button)
        {
            button = null;
            hit = 0f;
            if (Vector3.Dot(ray.direction, Root.forward) <= 0f || !new Plane(-Root.forward, Root.position).Raycast(ray, out hit))
                return false;
            Vector2 at = ToPixels(Root.InverseTransformPoint(ray.GetPoint(hit)));
            if (!new Rect(0f, 0f, W, H).Contains(at))
                return false;
            button = Under(at);
            return true;
        }

        private Vector2 ToPixels(Vector3 at)
        {
            return new Vector2(at.x / Pixel + W / 2f, H / 2f - at.y / Pixel);
        }

        private PanelButton Under(Vector2 at)
        {
            foreach (PanelButton button in Page.Buttons)
                if (button.Box.Contains(at) && button.Shown() && button.Works())
                    return button;
            return null;
        }

        public void Dress()
        {
            foreach (PanelButton button in Page.Buttons)
            {
                bool shown = button.Shown();
                if (button.Face.enabled != shown)
                    button.Face.enabled = shown;
                if (!shown)
                    continue;
                bool held = clicked == button || touched[0] == button || touched[1] == button;
                Show(button.Face, button.Art() + (!button.Works() ? ":dim" : held ? ":down" : ""));
            }
        }

        public Renderer Quad(PanelPage to, string name, Rect box, float raise)
        {
            GameObject quad = Art.Primitive(to.Root.transform, PrimitiveType.Quad, name);
            Place(quad.transform, box, raise);
            Renderer renderer = quad.GetComponent<Renderer>();
            renderer.material = Art.Unlit(Drawing(), Color.white);
            return renderer;
        }

        public void Place(Transform thing, Rect box, float raise)
        {
            thing.localPosition = new Vector3((box.center.x - W / 2f) * Pixel, (H / 2f - box.center.y) * Pixel, -raise);
            thing.localScale = new Vector3(box.width * Pixel, box.height * Pixel, 1f);
        }

        public static void Show(Renderer renderer, string piece)
        {
            Rect at;
            if (!BoardArt.Pieces.TryGetValue(piece, out at))
                at = BoardArt.Pieces[piece.Substring(0, piece.LastIndexOf(':'))];
            if (piece.StartsWith("flat", StringComparison.Ordinal) || piece.StartsWith("item", StringComparison.Ordinal))
                at = new Rect(at.x + 10f, at.y + 10f, at.width - 20f, at.height - 20f);
            Material material = renderer.material;
            material.mainTextureScale = new Vector2(at.width / BoardArt.Width, at.height / BoardArt.Height);
            material.mainTextureOffset = new Vector2(at.x / BoardArt.Width, 1f - at.yMax / BoardArt.Height);
        }

        public static Texture2D Drawing()
        {
            return art != null ? art : art = Art.Load("FernBoard.png");
        }

        public TextMeshPro Text(Transform to, Rect box, float raise, float size, Color color, TextAlignmentOptions side, bool rich)
        {
            const float scale = TextScale;
            TextMeshPro text = new GameObject("Text").AddComponent<TextMeshPro>();
            text.transform.SetParent(to, false);
            Place(text.transform, box, raise);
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
}
