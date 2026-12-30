using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FernWatch
{
    internal static class Shork
    {
        private enum Place { Station, Hand, Mouse, Falling, Ground }

        internal struct Moment
        {
            public float Time;
            public Vector3 At;
            public Quaternion Turn;
        }

        public static bool Enabled = true, Works = true;

        private const float Big = ShorkStation.Size * 2f, Reach = 0.1f, HomeReach = 0.4f, Fastest = 16f, FastestSpin = 30f, ThrowTime = 0.08f, MouseRange = 8f, StationRange = 15f;
        private const float RestAfter = 1f, LostAfter = 20f, LostBelow = 60f, GrowSpeed = 14f, TravelTime = 0.35f, SquishTime = 0.35f;
        private static readonly Vector3 Middle = new Vector3(0f, -0.05f, 0f), Shape = new Vector3(0.26f, 0.25f, 0.95f);

        private static readonly List<ShorkStation> stations = new List<ShorkStation>();
        private static ShorkStation station;
        private static GameObject body;
        private static Rigidbody weight;
        private static Transform skin, palm;
        private static Mesh mesh;
        private static Place place;
        private static int held;
        private static readonly bool[] gripping = new bool[2];
        private static bool mouseDown;
        private static Quaternion turned, leftTurn;
        private static Vector3 fromPalm, leftFrom;
        private static readonly List<Moment> moments = new List<Moment>();
        private static float size, grabbedAt = 1f, calm, travel, squish, dropped, droppedFrom;
        private static bool told;

        public static bool OnMouse { get { return body != null && place == Place.Mouse; } }

        public static bool Holding(int hand)
        {
            return body != null && place == Place.Hand && held == hand;
        }

        public static void Tick()
        {
            GorillaTagger tagger = GorillaTagger.Instance;
            if (!Enabled || tagger == null)
            {
                Remove();
                return;
            }
            if (body == null)
                Build();
            stations.RemoveAll(old => old.Root == null);
            Vector3 head = tagger.headCollider.transform.position;
            station = Nearest(head);
            foreach (ShorkStation old in stations)
                old.Tick(tagger, head, place != Place.Station);
            bool seen = place != Place.Station || station != null;
            if (body.activeSelf != seen)
                body.SetActive(seen);

            ControllerInputPoller input = ControllerInputPoller.instance;
            Hand(tagger, 0, input != null && input.leftGrab, tagger.leftHandTriggerCollider);
            Hand(tagger, 1, input != null && input.rightGrab, tagger.rightHandTriggerCollider);
            Click(tagger);

            size = Mathf.Lerp(size, place == Place.Station ? ShorkStation.Size : Big, 1f - Mathf.Exp(-GrowSpeed * Time.deltaTime));
            travel = Mathf.Max(0f, travel - Time.deltaTime / TravelTime);
            squish = Mathf.Max(0f, squish - Time.deltaTime / SquishTime);
            if (place != Place.Station && Big - size < 0.002f)
                size = Big;
            Vector3 scale = Vector3.one * Mathf.Max(size, 0.001f);
            if (body.transform.localScale != scale)
                body.transform.localScale = scale;
            float squash = Mathf.Sin(squish * Mathf.PI * 3f) * squish * 0.22f;
            skin.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash * 0.5f);

            Follow();
            if (place == Place.Hand)
            {
                Remember(moments, new Moment { Time = Time.unscaledTime, At = body.transform.position, Turn = body.transform.rotation });
                if (!gripping[held])
                    Drop(tagger);
            }
            else if (place == Place.Mouse)
                Carry(tagger);
            else if (place == Place.Falling || place == Place.Ground)
                Settle();
        }

        public static void AddStation(Transform screen)
        {
            stations.Add(new ShorkStation(screen));
        }

        private static ShorkStation Nearest(Vector3 head)
        {
            ShorkStation best = null;
            float far = StationRange;
            foreach (ShorkStation old in stations)
            {
                float away = old.Screen.gameObject.activeInHierarchy ? Vector3.Distance(head, old.Seat) : float.MaxValue;
                if (away >= far)
                    continue;
                far = away;
                best = old;
            }
            return best;
        }

        private static void Hand(GorillaTagger tagger, int hand, bool grip, GameObject tip)
        {
            bool started = grip && !gripping[hand];
            gripping[hand] = grip;
            if (!started || tip == null || !body.activeInHierarchy || Holding(hand) || PortableTv.Holding(hand))
                return;
            Transform fist = tagger.offlineVRRig == null ? tip.transform : hand == 0 ? tagger.offlineVRRig.leftHandTransform : tagger.offlineVRRig.rightHandTransform;
            bool near = Inside(body.transform.InverseTransformPoint(tip.transform.position), Reach / size) || fist != null && Inside(body.transform.InverseTransformPoint(fist.position), Reach / size);
            if (!told && Vector3.Distance(tip.transform.position, body.transform.position) < 1f)
            {
                told = near;
                Plugin.Log.LogInfo("Grip next to the shork: " + (near ? "grabbed" : "too far from him"));
            }
            if (!near)
                return;
            Solid(false);
            place = Place.Hand;
            held = hand;
            squish = 1f;
            palm = tagger.offlineVRRig == null ? null : hand == 0 ? tagger.offlineVRRig.leftHandTransform : tagger.offlineVRRig.rightHandTransform;
            if (palm == null)
                palm = tip.transform;
            Quaternion back = Quaternion.Inverse(palm.rotation);
            turned = back * body.transform.rotation;
            fromPalm = back * (body.transform.position - palm.position);
            grabbedAt = size;
            moments.Clear();
            tagger.StartVibration(hand == 0, tagger.tapHapticStrength, tagger.tapHapticDuration);
        }

        internal static bool Inside(Vector3 at, float reach)
        {
            at -= Middle;
            return Mathf.Abs(at.x) < Shape.x / 2f + reach && Mathf.Abs(at.y) < Shape.y / 2f + reach && Mathf.Abs(at.z) < Shape.z / 2f + reach;
        }

        internal static bool Hits(Ray ray, Vector3 at, float wide, out float far)
        {
            Vector3 way = at - ray.origin, along = ray.direction.normalized;
            far = Vector3.Dot(way, along);
            return far > 0f && (way - along * far).magnitude < wide;
        }

        private static void Click(GorillaTagger tagger)
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            bool down = mouse != null && mouse.leftButton.isPressed, started = down && !mouseDown;
            mouseDown = down;
            if (!down)
                foreach (ShorkStation old in stations)
                    old.Unclick();
            Camera camera = mouse == null || keyboard == null || !keyboard.xKey.isPressed || Watch.OnComputer || place == Place.Hand ? null : StumpTv.Eye();
            if (camera == null)
                return;
            float far;
            Vector3 at = body.transform.position, head = tagger.headCollider.transform.position;
            bool here = body.activeSelf && Vector3.Distance(head, at) < MouseRange, beside = station != null && Vector3.Distance(head, station.Seat) < MouseRange;
            if (PortableTv.OnMouse || !here && !beside)
                return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (!started)
                return;
            Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            if (place != Place.Station && beside && station.Click(ray, MouseRange))
                return;
            if (place == Place.Mouse)
                Drop(tagger);
            else if (here && Hits(ray, at, size * 0.45f, out far) && far < MouseRange && !Physics.Raycast(ray, far - 0.25f, StumpTv.Walls, QueryTriggerInteraction.Ignore))
                PickUp();
        }

        private static void PickUp()
        {
            Solid(false);
            place = Place.Mouse;
            squish = 1f;
        }

        private static void Solid(bool on)
        {
            if (!on && !weight.isKinematic)
            {
                weight.linearVelocity = Vector3.zero;
                weight.angularVelocity = Vector3.zero;
            }
            weight.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            weight.collisionDetectionMode = on ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.Discrete;
            weight.isKinematic = !on;
            weight.detectCollisions = on;
        }

        internal static void Remember(List<Moment> all, Moment now)
        {
            all.Add(now);
            while (all.Count > 2 && now.Time - all[1].Time >= ThrowTime)
                all.RemoveAt(0);
        }

        internal static void Throw(List<Moment> all, out Vector3 speed, out Vector3 spin)
        {
            speed = spin = Vector3.zero;
            if (all.Count < 2)
                return;
            Moment first = all[0], now = all[all.Count - 1];
            float took = now.Time - first.Time;
            if (took <= 0f)
                return;
            speed = Vector3.ClampMagnitude((now.At - first.At) / took, Fastest);
            for (int i = 1; i < all.Count; i++)
            {
                Quaternion was = all[i - 1].Turn, turn = all[i].Turn * new Quaternion(-was.x, -was.y, -was.z, was.w);
                if (turn.w < 0f)
                    turn = new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w);
                Vector3 axis = new Vector3(turn.x, turn.y, turn.z);
                float half = axis.magnitude;
                if (half > 0.00001f)
                    spin += axis / half * (2f * Mathf.Atan2(half, turn.w));
            }
            spin = Vector3.ClampMagnitude(spin / took, FastestSpin);
        }

        private static void Drop(GorillaTagger tagger)
        {
            if (station != null && Vector3.Distance(body.transform.position, station.Seat) < HomeReach)
            {
                Home();
                return;
            }
            Vector3 speed = Vector3.zero, spin = Vector3.zero;
            if (place == Place.Hand)
                Throw(moments, out speed, out spin);
            int solid = StumpTv.Walls;
            Vector3 head = tagger.headCollider.transform.position, way = body.transform.position - head;
            RaycastHit wall;
            if (way.sqrMagnitude > 0.0001f && Physics.Raycast(head, way.normalized, out wall, way.magnitude, solid, QueryTriggerInteraction.Ignore))
                body.transform.position = wall.point - way.normalized * Mathf.Min(0.4f, wall.distance);
            weight.includeLayers = solid;
            weight.excludeLayers = ~solid;
            Solid(true);
            weight.linearVelocity = speed;
            weight.angularVelocity = spin;
            place = Place.Falling;
            calm = dropped = 0f;
            droppedFrom = body.transform.position.y;
        }

        public static void Home()
        {
            if (body == null || place == Place.Station)
                return;
            Solid(false);
            leftFrom = body.transform.position;
            leftTurn = body.transform.rotation;
            squish = 1f;
            travel = station != null && Vector3.Distance(leftFrom, station.Seat) < 4f ? 1f : 0f;
            place = Place.Station;
        }

        private static void Follow()
        {
            if (body == null)
                return;
            if (place == Place.Hand && palm != null)
                body.transform.SetPositionAndRotation(palm.position + palm.rotation * fromPalm * (size / grabbedAt), palm.rotation * turned);
            Quaternion wiggle = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 2.2f) * 5f, 0f);
            if (place == Place.Station && station != null && station.Root != null)
                body.transform.SetPositionAndRotation(Vector3.Lerp(station.Seat, leftFrom, travel * travel), Quaternion.Slerp(station.Facing * wiggle, leftTurn, travel));
        }

        private static void Settle()
        {
            if (place == Place.Ground)
                return;
            calm = weight.linearVelocity.sqrMagnitude < 0.0025f && weight.angularVelocity.sqrMagnitude < 0.01f ? calm + Time.deltaTime : 0f;
            dropped += Time.deltaTime;
            if (dropped > LostAfter || body.transform.position.y < droppedFrom - LostBelow)
            {
                Home();
                return;
            }
            if (calm <= RestAfter)
                return;
            Solid(false);
            place = Place.Ground;
        }

        private static void Carry(GorillaTagger tagger)
        {
            Camera camera = StumpTv.Eye();
            if (camera == null)
                return;
            Vector3 ahead = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
            ahead = ahead.sqrMagnitude < 0.001f ? body.transform.forward : ahead.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, ahead), head = tagger.headCollider.transform.position, way = ahead * 1.05f + right * 0.4f + Vector3.down * 0.2f;
            float far = way.magnitude;
            RaycastHit wall;
            if (Physics.SphereCast(head, 0.12f, way / far, out wall, far, StumpTv.Walls, QueryTriggerInteraction.Ignore))
                far = Mathf.Max(0.3f, wall.distance - 0.1f);
            body.transform.SetPositionAndRotation(head + way.normalized * far, Quaternion.LookRotation(ahead - right * 0.8f));
        }

        public static void Remove()
        {
            Application.onBeforeRender -= Follow;
            if (body != null)
                Object.Destroy(body);
            body = null;
            foreach (ShorkStation old in stations)
                old.Hide();
            place = Place.Station;
            travel = squish = 0f;
        }

        private static void Build()
        {
            Application.onBeforeRender -= Follow;
            Application.onBeforeRender += Follow;
            body = new GameObject("Fern Shork");
            Object.DontDestroyOnLoad(body);
            body.layer = PortableTv.Layer;
            PhysicsMaterial plush = new PhysicsMaterial("Fern Plush") { dynamicFriction = 0.6f, staticFriction = 0.7f, bounciness = 0.35f, frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Maximum };
            Round(plush, new Vector3(0f, -0.055f, 0.14f), 0.115f, 0.7f);
            Round(plush, new Vector3(0f, -0.07f, -0.3f), 0.035f, 0.4f);
            Round(plush, new Vector3(0.165f, -0.14f, 0.02f), 0.028f, 0.12f);
            Round(plush, new Vector3(-0.165f, -0.14f, 0.02f), 0.028f, 0.12f);
            Round(plush, new Vector3(0f, 0.15f, -0.07f), 0.025f, 0.08f);
            Round(plush, new Vector3(0f, 0.035f, -0.47f), 0.02f, 0.06f);
            Round(plush, new Vector3(0f, -0.165f, -0.47f), 0.02f, 0.06f);
            weight = body.AddComponent<Rigidbody>();
            weight.mass = 0.5f;
            weight.angularDamping = 0.4f;
            weight.linearDamping = 0.05f;
            weight.maxAngularVelocity = FastestSpin;
            weight.centerOfMass = new Vector3(0f, -0.075f, 0.06f);
            weight.maxDepenetrationVelocity = 2f;
            Solid(false);

            if (mesh == null)
                mesh = Load();
            Texture2D colors = Art.Load("Shork.jpg");
            Material[] shades = new Material[mesh.subMeshCount];
            for (int i = 0; i < shades.Length; i++)
            {
                float light = Mathf.Lerp(0.66f, 1f, i / (shades.Length - 1f));
                shades[i] = Art.Unlit(colors, new Color(light, light, light));
                shades[i].SetFloat("_Cull", 0f);
            }
            skin = new GameObject("Skin").transform;
            skin.SetParent(body.transform, false);
            skin.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            skin.gameObject.AddComponent<MeshRenderer>().sharedMaterials = shades;
            size = ShorkStation.Size;
            place = Place.Station;
            travel = squish = 0f;
        }

        private static void Round(PhysicsMaterial plush, Vector3 at, float wide, float length)
        {
            CapsuleCollider made = body.AddComponent<CapsuleCollider>();
            made.direction = 2;
            made.center = at;
            made.radius = wide;
            made.height = length;
            made.sharedMaterial = plush;
        }

        private static Mesh Load()
        {
            using (BinaryReader file = new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Shork.mesh")))
            {
                int points = file.ReadInt32(), parts = file.ReadInt32();
                Vector3[] at = new Vector3[points];
                Vector2[] paint = new Vector2[points];
                for (int i = 0; i < points; i++)
                {
                    at[i] = new Vector3(file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
                    paint[i] = new Vector2(file.ReadSingle(), file.ReadSingle());
                }
                Mesh made = new Mesh { name = "Fern Shork", vertices = at, uv = paint, subMeshCount = parts };
                for (int part = 0; part < parts; part++)
                {
                    int[] corners = new int[file.ReadInt32()];
                    for (int i = 0; i < corners.Length; i++)
                        corners[i] = file.ReadUInt16();
                    made.SetTriangles(corners, part);
                }
                made.RecalculateBounds();
                return made;
            }
        }
    }

    internal class ShorkStation
    {
        public const float Size = 0.42f;
        private const float Floor = 0.24f, Thick = 0.034f, Wide = 0.44f, Deep = 0.3f, ButtonW = 340f, ButtonH = 58f, Pixel = 0.0008f;
        private static readonly Color Beige = new Color(0.8f, 0.77f, 0.68f), Dark = new Color(0.55f, 0.52f, 0.45f);

        public readonly Transform Screen;
        public readonly GameObject Root;
        private readonly Panel panel;
        private readonly TextMeshPro label;
        private bool away, written;

        public Vector3 Seat { get { return Root.transform.TransformPoint(new Vector3(0f, Floor + Thick + Size * 0.198f, 0.16f)); } }
        public Quaternion Facing { get { return Root.transform.rotation * Quaternion.LookRotation(new Vector3(-1f, 0f, -0.25f)); } }

        public ShorkStation(Transform screen)
        {
            Screen = screen;
            Root = new GameObject("Fern Shork Station");
            Transform at = Root.transform;
            at.SetParent(screen, false);
            Block("Stand", new Vector3(0f, Floor + Thick / 2f, Deep / 2f + 0.004f), new Vector3(Wide, Thick, Deep), Beige);
            Block("Leg", new Vector3(0f, Floor - 0.034f, Deep - 0.012f), new Vector3(Wide * 0.8f, 0.068f, 0.024f), Dark);
            Block("Sign", new Vector3(0f, Floor + 0.024f, 0.001f), new Vector3(ButtonW * Pixel + 0.016f, ButtonH * Pixel + 0.01f, 0.014f), Dark);

            GameObject front = new GameObject("Front");
            front.transform.SetParent(at, false);
            front.transform.localPosition = new Vector3(0f, Floor + 0.024f, -0.0075f);
            panel = new Panel(front.transform, ButtonW, ButtonH, Pixel);
            PanelPage page = new PanelPage { Root = new GameObject("Page") };
            page.Root.transform.SetParent(front.transform, false);
            panel.Open(page);
            Rect all = new Rect(0f, 0f, ButtonW, ButtonH);
            panel.Add(page, all, 0f, () => "long", Shork.Home).Works = () => away;
            label = panel.Text(page.Root.transform, new Rect(10f, 4f, ButtonW - 20f, ButtonH - 8f), 0.002f, 30f, Color.black, TextAlignmentOptions.Midline, false);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        public void Tick(GorillaTagger tagger, Vector3 head, bool gone)
        {
            if (!Root.activeSelf)
                Root.SetActive(true);
            if (!Root.activeInHierarchy || Vector3.Distance(head, Root.transform.position) > 10f)
                return;
            if (away != gone || !written)
            {
                written = true;
                away = gone;
                label.font = Fonts.Get(Fonts.Names[0], label.font);
                label.text = gone ? "bring him back" : "grab me!";
            }
            if (gone)
            {
                Press(tagger, 0, tagger.leftHandTriggerCollider);
                Press(tagger, 1, tagger.rightHandTriggerCollider);
            }
            panel.Dress();
        }

        private void Press(GorillaTagger tagger, int hand, GameObject tip)
        {
            if (Shork.Holding(hand))
                panel.Ignore(hand);
            else
                panel.Touch(tagger, hand, tip);
        }

        public bool Click(Ray ray, float range)
        {
            float hit;
            PanelButton button;
            if (!panel.Aim(ray, out hit, out button) || button == null || hit > range)
                return false;
            panel.Click(button);
            return true;
        }

        public void Unclick()
        {
            panel.Unclick();
        }

        public void Hide()
        {
            if (Root != null && Root.activeSelf)
                Root.SetActive(false);
        }

        private void Block(string name, Vector3 at, Vector3 size, Color color)
        {
            GameObject made = Art.Primitive(Root.transform, PrimitiveType.Cube, name);
            made.transform.localPosition = at;
            made.transform.localScale = size;
            made.GetComponent<Renderer>().material = Art.Unlit(null, color);
        }
    }
}
