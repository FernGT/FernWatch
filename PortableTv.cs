using UnityEngine;

namespace FernWatch
{
    internal static class PortableTv
    {
        private enum Place { Dock, Hand, Mouse, Falling, Ground }

        public const int Layer = 2;
        private const float W = 920f, H = 800f, Pixel = 0.00055f;
        public const float Wide = W * Pixel, Tall = H * Pixel, Deep = 0.26f, Small = 0.55f;
        public const float Foot = 0.018f;
        private const float Handle = 0.085f, Reach = 0.07f, DockReach = 0.3f, Fastest = 8f;
        private const float RestAfter = 0.6f, LostAfter = 20f, LostBelow = 60f;

        private static readonly TvLayout Layout = new TvLayout
        {
            Background = "front", Screen = new Rect(20f, 20f, 880f, 495f), Message = new Rect(60f, 160f, 800f, 215f), Time = new Rect(320f, 638f, 280f, 52f), Volume = new Rect(320f, 720f, 124f, 52f),
            Back = Slot(0), Play = Slot(1), Stop = Slot(2), Skip = Slot(3), Loop = Slot(4), List = Slot(5), Sound = Slot(6), Quieter = Slot(7), Louder = Slot(8)
        };

        private static GameObject box;
        private static Rigidbody body;
        private static Panel panel;
        private static TvScreen screen;
        private static Place place;
        private static int held;
        private static readonly bool[] gripping = new bool[2];
        private static Transform palm;
        private static Quaternion turned;
        private static Vector3 last, speed, fromPalm;
        private static float calm, dropped, droppedFrom;

        public static bool Out { get { return box != null && place != Place.Dock; } }
        public static bool Holding(int hand)
        {
            return box != null && place == Place.Hand && held == hand;
        }

        public static bool OnMouse { get { return Out && place == Place.Mouse; } }
        public static Vector3 Position { get { return box.transform.position; } }

        private static Rect Slot(int at)
        {
            return new Rect(20f + at * 99f, 527f, 88f, 88f);
        }

        public static void Tick(GorillaTagger tagger, Transform dock)
        {
            bool docked = dock != null && dock.gameObject.activeInHierarchy;
            if (box == null)
            {
                if (!docked)
                    return;
                Build();
            }
            if (place == Place.Dock)
            {
                if (box.activeSelf != docked)
                    box.SetActive(docked);
                if (docked)
                    box.transform.SetPositionAndRotation(dock.position, dock.rotation);
            }

            ControllerInputPoller input = ControllerInputPoller.instance;
            Hand(tagger, 0, input != null && input.leftGrab, tagger.leftHandTriggerCollider);
            Hand(tagger, 1, input != null && input.rightGrab, tagger.rightHandTriggerCollider);

            if (place == Place.Hand)
            {
                Follow();
                if (Time.deltaTime > 0f)
                    speed = Vector3.Lerp(speed, (Position - last) / Time.deltaTime, 0.35f);
                last = Position;
                if (!gripping[held])
                    Drop(tagger, dock, docked);
            }
            else if (place == Place.Mouse)
                Carry(tagger);
            else if (place == Place.Falling)
                Settle();
        }

        private static void Hand(GorillaTagger tagger, int hand, bool grip, GameObject tip)
        {
            bool started = grip && !gripping[hand];
            gripping[hand] = grip;
            if (!started || tip == null || !box.activeInHierarchy || place == Place.Hand && held == hand || Shork.Holding(hand) || !Inside(box.transform.InverseTransformPoint(tip.transform.position)))
                return;
            Take(tip.transform.position);
            place = Place.Hand;
            held = hand;
            palm = tagger.offlineVRRig == null ? null : hand == 0 ? tagger.offlineVRRig.leftHandTransform : tagger.offlineVRRig.rightHandTransform;
            if (palm == null)
                palm = tip.transform;
            Quaternion back = Quaternion.Inverse(palm.rotation);
            turned = back * box.transform.rotation;
            fromPalm = back * (Position - palm.position);
            last = Position;
            speed = Vector3.zero;
            panel.Ignore(hand);
            tagger.StartVibration(hand == 0, tagger.tapHapticStrength, tagger.tapHapticDuration);
        }

        internal static bool Inside(Vector3 at)
        {
            return Mathf.Abs(at.x) < Wide / 2f + Reach && Mathf.Abs(at.z) < Deep / 2f + Reach && at.y > -Tall / 2f - Reach && at.y < Tall / 2f + Handle + Reach;
        }

        private static void Take(Vector3 from)
        {
            Solid(false);
            if (place == Place.Dock)
            {
                box.transform.localScale = Vector3.one;
                box.transform.position = from + (box.transform.position - from) / Small;
            }
        }

        private static void Solid(bool on)
        {
            if (!on && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            body.collisionDetectionMode = on ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.Discrete;
            body.isKinematic = !on;
            body.detectCollisions = on;
        }

        private static void Drop(GorillaTagger tagger, Transform dock, bool docked)
        {
            Vector3 thrown = place == Place.Hand ? Vector3.ClampMagnitude(speed, Fastest) : Vector3.zero;
            if (docked && Vector3.Distance(dock.position, Position) < DockReach)
            {
                Home();
                return;
            }
            int solid = StumpTv.Walls;
            Vector3 head = tagger.headCollider.transform.position, way = Position - head;
            RaycastHit wall;
            if (way.sqrMagnitude > 0.0001f && Physics.Raycast(head, way.normalized, out wall, way.magnitude, solid, QueryTriggerInteraction.Ignore))
                box.transform.position = wall.point - way.normalized * Mathf.Min(0.3f, wall.distance);

            body.includeLayers = solid;
            body.excludeLayers = ~solid;
            Solid(true);
            body.linearVelocity = thrown;
            body.angularVelocity = Vector3.zero;
            place = Place.Falling;
            calm = dropped = 0f;
            droppedFrom = Position.y;
        }

        private static void Follow()
        {
            if (box == null || place != Place.Hand || palm == null)
                return;
            box.transform.SetPositionAndRotation(palm.position + palm.rotation * fromPalm, palm.rotation * turned);
        }

        private static void Settle()
        {
            dropped += Time.deltaTime;
            calm = body.linearVelocity.sqrMagnitude < 0.0025f && body.angularVelocity.sqrMagnitude < 0.01f ? calm + Time.deltaTime : 0f;
            if (calm > RestAfter)
            {
                Solid(false);
                place = Place.Ground;
            }
            else if (dropped > LostAfter || Position.y < droppedFrom - LostBelow)
                Home();
        }

        private static void Carry(GorillaTagger tagger)
        {
            Camera camera = StumpTv.Eye();
            if (camera == null)
                return;
            Vector3 ahead = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
            ahead = ahead.sqrMagnitude < 0.001f ? box.transform.forward : ahead.normalized;
            Vector3 head = tagger.headCollider.transform.position, way = ahead * 0.85f + Vector3.Cross(Vector3.up, ahead) * 0.3f + Vector3.down * 0.1f;
            float far = way.magnitude;
            RaycastHit wall;
            if (Physics.SphereCast(head, 0.15f, way / far, out wall, far, StumpTv.Walls, QueryTriggerInteraction.Ignore))
                far = Mathf.Max(0.3f, wall.distance - 0.1f);
            box.transform.SetPositionAndRotation(head + way.normalized * far, Quaternion.LookRotation(ahead));
        }

        public static void Home()
        {
            if (box == null)
                return;
            Solid(false);
            box.transform.localScale = Vector3.one * Small;
            screen.CloseList();
            place = Place.Dock;
        }

        public static void Remove()
        {
            Application.onBeforeRender -= Follow;
            if (box != null)
                Object.Destroy(box);
            box = null;
            place = Place.Dock;
        }

        public static void Touch(GorillaTagger tagger)
        {
            Touch(tagger, 0, tagger.leftHandTriggerCollider);
            Touch(tagger, 1, tagger.rightHandTriggerCollider);
        }

        private static void Touch(GorillaTagger tagger, int hand, GameObject tip)
        {
            if (gripping[hand])
                panel.Ignore(hand);
            else if (panel.Touch(tagger, hand, tip))
                StumpTv.Reword();
        }

        public static bool Aim(Ray ray, out float hit, out PanelButton button)
        {
            hit = 0f;
            button = null;
            if (box == null || !box.activeInHierarchy)
                return false;
            if (panel.Aim(ray, out hit, out button))
            {
                if (place == Place.Dock)
                    button = null;
                return true;
            }
            Transform at = box.transform;
            Ray inside = new Ray(at.InverseTransformPoint(ray.origin), at.InverseTransformDirection(ray.direction));
            if (!new Bounds(new Vector3(0f, Handle / 2f, 0f), new Vector3(Wide, Tall + Handle, Deep)).IntersectRay(inside, out hit))
                return false;
            hit *= at.localScale.x;
            return true;
        }

        public static void Click(PanelButton button)
        {
            panel.Click(button);
        }

        public static void Unclick()
        {
            if (box != null)
                panel.Unclick();
        }

        public static void Grab()
        {
            if (place == Place.Hand)
                return;
            Take(Position);
            place = Place.Mouse;
        }

        public static void PutDown(GorillaTagger tagger, Transform dock)
        {
            if (place == Place.Mouse)
                Drop(tagger, dock, dock != null && dock.gameObject.activeInHierarchy);
        }

        public static void Refresh(bool words)
        {
            if (box == null || !box.activeInHierarchy)
                return;
            panel.Dress();
            screen.Refresh(words);
        }

        private static void Build()
        {
            Application.onBeforeRender -= Follow;
            Application.onBeforeRender += Follow;
            box = new GameObject("Fern Portable TV");
            Object.DontDestroyOnLoad(box);
            box.layer = Layer;
            Transform root = box.transform;
            Color dark = new Color32(34, 34, 34, 255), metal = new Color32(106, 106, 106, 255);

            Block(root, "Body", Vector3.zero, new Vector3(Wide - 0.002f, Tall - 0.002f, Deep - 0.002f), dark);
            Side(root, "rear", new Vector3(0f, 0f, Deep / 2f), Quaternion.LookRotation(Vector3.back), Wide, Tall);
            Side(root, "side", new Vector3(Wide / 2f, 0f, 0f), Quaternion.LookRotation(Vector3.left), Deep, Tall);
            Side(root, "side", new Vector3(-Wide / 2f, 0f, 0f), Quaternion.LookRotation(Vector3.right), Deep, Tall);
            Side(root, "lid", new Vector3(0f, Tall / 2f, 0f), Quaternion.LookRotation(Vector3.down, Vector3.forward), Wide, Deep);
            Block(root, "Handle", new Vector3(0f, Tall / 2f + Handle - 0.015f, 0f), new Vector3(0.28f, 0.03f, 0.045f), metal);
            foreach (float side in new[] { -1f, 1f })
            {
                Block(root, "Post", new Vector3(side * 0.125f, Tall / 2f + Handle / 2f - 0.01f, 0f), new Vector3(0.028f, Handle - 0.02f, 0.035f), metal * 0.8f);
                foreach (float end in new[] { -1f, 1f })
                    Block(root, "Foot", new Vector3(side * (Wide / 2f - 0.05f), -Tall / 2f - Foot / 2f, end * (Deep / 2f - 0.04f)), new Vector3(0.07f, Foot, 0.055f), dark * 0.6f);
            }

            PhysicsMaterial rubber = new PhysicsMaterial("Fern Rubber") { dynamicFriction = 0.9f, staticFriction = 1f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Maximum, bounceCombine = PhysicsMaterialCombine.Minimum };
            Collide(new Vector3(0f, -Foot / 2f, 0f), new Vector3(Wide, Tall + Foot, Deep), rubber);
            Collide(new Vector3(0f, Tall / 2f + Handle / 2f, 0f), new Vector3(0.28f, Handle, 0.045f), rubber);
            body = box.AddComponent<Rigidbody>();
            body.mass = 8f;
            body.centerOfMass = new Vector3(0f, -Tall * 0.3f, 0f);
            body.angularDamping = 2f;
            body.maxDepenetrationVelocity = 2f;
            Solid(false);

            GameObject front = new GameObject("Front");
            front.transform.SetParent(root, false);
            front.transform.localPosition = new Vector3(0f, 0f, -Deep / 2f - 0.001f);
            panel = new Panel(front.transform, W, H, Pixel);
            screen = new TvScreen(panel, StumpTv.Video, Layout);
            screen.Instead = () => place == Place.Dock ? "take me with u!\ngrip me, or on pc\nhold X and click me" : null;
            panel.Open(screen.Page);

            root.localScale = Vector3.one * Small;
            place = Place.Dock;
        }

        private static void Block(Transform root, string name, Vector3 at, Vector3 size, Color color)
        {
            GameObject made = Art.Primitive(root, PrimitiveType.Cube, name);
            made.transform.localPosition = at;
            made.transform.localScale = size;
            color.a = 1f;
            made.GetComponent<Renderer>().material = Art.Unlit(null, color);
        }

        private static void Side(Transform root, string piece, Vector3 at, Quaternion turn, float wide, float tall)
        {
            GameObject made = Art.Primitive(root, PrimitiveType.Quad, piece);
            made.transform.localPosition = at;
            made.transform.localRotation = turn;
            made.transform.localScale = new Vector3(wide, tall, 1f);
            Renderer renderer = made.GetComponent<Renderer>();
            renderer.material = Art.Unlit(Panel.Drawing(), Color.white);
            Panel.Show(renderer, piece);
        }

        private static void Collide(Vector3 at, Vector3 size, PhysicsMaterial rubber)
        {
            BoxCollider made = box.AddComponent<BoxCollider>();
            made.center = at;
            made.size = size;
            made.sharedMaterial = rubber;
        }
    }
}
