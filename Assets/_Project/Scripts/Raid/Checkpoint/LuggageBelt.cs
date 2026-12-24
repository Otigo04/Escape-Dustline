using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Dustline.Raid
{
    // The luggage belt from the customs hall through the scanner in the wall out to the strip. Carries everybody who stands
    // on it, friend or foe, and hurts nobody: he may walk on it, against it and off it (3.5 m/s against 2.5). Suitcases ride
    // along, each can be shot open once. In the scanner a screen shows what is in the player's backpack.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class LuggageBelt : MonoBehaviour
    {
        const int Bags = 8;
        const float BagHealth = 14f, BagHigh = 1.55f, SoundEvery = 1.7f, HearWithin = 26f;
        const float DropAside = 2.3f, GrowWithin = 0.7f;

        // Ids of the item catalog: small things, there are eight bags in a raid.
        static readonly string[] Packed = { "soap", "toothpaste", "cigarettes", "alarm_clock", "comic_book", "sewing_kit", "vinyl_record", "snow_globe" };

        // The moving slats of one piece.
        sealed class Slider
        {
            public Transform Part;
            public Vector3 Rest, Right;
            public Quaternion Stands;
            public bool Curve, Turned;
        }

        sealed class Bag
        {
            public Transform Root, Look;
            public Destructible Prop;
            public BoxCollider Box;
            public float Along, Yaw;
            public bool Open, Gone;
        }

        static LuggageBelt current;
        public static LuggageBelt Current => current;

        BeltPath path;
        readonly List<Slider> sliders = new List<Slider>();
        readonly List<Bag> bags = new List<Bag>();
        readonly ScannerRide ride = new ScannerRide();
        XrayScreen screen;
        float travel, rageLeft, nextSound, nextPass, firstBag, lastBag;

        // The player stands on it right now.
        public bool Riding { get; private set; }
        // He has been carried through the scanner in this raid.
        public bool Ridden => ride.Ridden;
        public bool Raging => rageLeft > 0f;
        public BeltPath Path => path;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        public static LuggageBelt Create(Transform parent)
        {
            var go = new GameObject("Luggage Belt");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<LuggageBelt>();
            made.Build();
            return made;
        }

        void Awake() => current = this;

        void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        // ---------- for the events ----------

        // Runs wild for this long.
        public void Overdrive(float seconds) => rageLeft = Mathf.Max(rageLeft, seconds);

        // t from 0 (in the hall) to 1 (on the strip): a point on top of the belt.
        public Vector3 PointAt(float t) => path.At(Mathf.Clamp01(t) * path.Length) + Vector3.up * BeltPath.Top;

        // ---------- building ----------

        void Build()
        {
            path = new BeltPath(CheckpointLayout.BeltCourse, CheckpointLayout.BeltWidth);
            foreach (BeltPiece piece in BeltPieces.All())
                Put(piece);
            firstBag = Along(BeltPieces.FirstBagX);
            lastBag = Along(BeltPieces.LastBagX);
            for (int i = 0; i < Bags; i++)
                bags.Add(MakeBag(i));
            screen = new XrayScreen(transform);
        }

        float Along(float x)
        {
            path.Nearest(new Vector3(x, 0f, x < CheckpointPlan.WallWest ? path.Points[0].z : path.Points[path.Points.Count - 1].z), out float along, out _);
            return along;
        }

        void Put(BeltPiece piece)
        {
            bool curve = piece.Kind == BeltPiece.Shape.Curve, end = piece.Kind == BeltPiece.Shape.End;
            float yaw = piece.Turned ? 180f : 0f;
            Transform root = QuarryModels.Empty("Belt Piece", transform, new Vector3(piece.X, 0f, piece.Z), yaw);
            Transform model = CheckpointModels.Make(curve ? CheckpointContent.BeltCurve : end ? CheckpointContent.BeltEnd :
                piece.Kind == BeltPiece.Shape.Flat ? CheckpointContent.BeltFlat : CheckpointContent.Belt, root, root.position, yaw);
            if (model != null)
                CheckpointModels.NoShadow(model);
            Transform slats = model != null ? HazardParts.Find(model, curve ? "Anim_BeltTurn" : "Anim_Belt") : null;
            if (slats != null)
                sliders.Add(new Slider { Part = slats, Rest = slats.position, Right = root.right, Stands = slats.rotation, Curve = curve, Turned = piece.Turned });

            // What one stands on: the same boxes as in the model, and a slope on the open side, so one can step up anywhere.
            var middle = new Vector3(end ? 0.5f : 0f, BeltPath.Top * 0.5f, 0f);
            var size = new Vector3(end ? 3f : 4f, BeltPath.Top, 3f);
            Part(root, middle, size, model == null ? HazardParts.Dark : (Color?)null);
            if (end)
            {
                Part(root, new Vector3(-1.75f, 0.06f, 0f), new Vector3(0.5f, 0.12f, 3f), model == null ? CheckpointModels.Steel : (Color?)null);
                Part(root, new Vector3(-1.25f, 0.12f, 0f), new Vector3(0.5f, 0.24f, 3f), model == null ? CheckpointModels.Steel : (Color?)null);
            }
            if (curve)
                return;
            // Rail and slope only outside: in the wall the tunnel holds everybody, and in its middle people cross over ramps.
            float from = piece.X + (piece.Turned ? -middle.x : middle.x) - size.x * 0.5f, to = from + size.x;
            Side(root, piece, from, Mathf.Min(to, CheckpointPlan.WallWest), model == null);
            Side(root, piece, Mathf.Max(from, CheckpointPlan.WallEast), to, model == null);
        }

        // The rail on one side of a straight piece and the slope on the other, from one world x to another.
        static void Side(Transform root, BeltPiece piece, float from, float to, bool plain)
        {
            float length = to - from;
            if (length < 0.05f)
                return;
            float middle = ((from + to) * 0.5f - piece.X) * (piece.Turned ? -1f : 1f);
            Part(root, new Vector3(middle, 0.45f, 1.42f), new Vector3(length, 0.9f, 0.16f), plain ? QuarryModels.Yellow : (Color?)null);
            Transform slope = QuarryModels.Empty("Slope", root, root.position);
            slope.localPosition = new Vector3(middle, 0.132f, -1.778f);
            slope.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            slope.gameObject.AddComponent<BoxCollider>().size = new Vector3(length, 0.1f, 0.7f);
        }

        // color: only where the model is missing.
        static void Part(Transform root, Vector3 at, Vector3 size, Color? color)
        {
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = at;
            box.size = size;
            if (color.HasValue)
                HazardParts.Box(root, "Shape", at, size, color.Value);
        }

        // ---------- every frame ----------

        // After the raid as well (running: false), then it stands still.
        public void Tick(float dt, Health player, bool running, bool travelling)
        {
            if (!running)
            {
                Riding = false;
                screen.Tick(dt, false, player);
                return;
            }
            rageLeft = Mathf.Max(0f, rageLeft - dt);
            travel += (Raging ? BeltPath.RageSpeed : BeltPath.Speed) * dt;
            Slide();
            Carry(dt, player, travelling);
            MoveBags(dt);
            Vector3 at = player.transform.position;
            if (ride.Tick(dt, Riding, at.x))
            {
                BorderSounds.Play(BorderSounds.Scan, at, 0.7f, 1.4f);
                screen.Open(at, player);
            }
            screen.Tick(dt, ride.Inside, player);
            if (Time.time >= nextSound)
            {
                nextSound = Time.time + (Raging ? SoundEvery * 0.5f : SoundEvery);
                if (path.Nearest(at, out float along, out Vector3 aside) || aside.sqrMagnitude < HearWithin * HearWithin)
                    BorderSounds.Play(BorderSounds.BeltRun, path.At(along), Raging ? 0.8f : 0.3f, Raging ? 1.5f : 1.2f);
            }
        }

        void Slide()
        {
            foreach (Slider slider in sliders)
                if (slider.Part == null)
                    continue;
                else if (slider.Curve)
                    slider.Part.rotation = Quaternion.AngleAxis(BeltPieces.Turn(travel, slider.Turned), Vector3.up) * slider.Stands;
                else
                    slider.Part.position = slider.Rest + slider.Right * BeltPieces.Slide(travel, slider.Turned);
        }

        // Where the belt left somebody in the last frame: what he moved since then he moved himself.
        readonly Dictionary<Health, (Vector3 at, int frame)> left = new Dictionary<Health, (Vector3 at, int frame)>();

        void Carry(float dt, Health player, bool travelling)
        {
            Riding = false;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || body == player && travelling)
                    continue;
                if (!path.Carries(body.transform.position, QuarryModels.Feet(body), out float along, out Vector3 aside))
                    continue;
                // at the very end he stands on the last plate and is left alone
                if (along >= path.Length - 0.05f)
                    continue;
                if (body == player)
                    Riding = true;
                if (body.TryGetComponent(out CharacterController walker) && walker.enabled)
                {
                    Vector3 at = body.transform.position;
                    Vector3 own = left.TryGetValue(body, out var last) && last.frame == Time.frameCount - 1 ? (at - last.at) / dt : Vector3.zero;
                    walker.Move(path.Step(along, aside, Raging, dt) * BeltCrossing.Share(at.x, own) + Vector3.down * (0.5f * dt));
                    left[body] = (body.transform.position, Time.frameCount);
                }
            }
            // the dead and what lies there go along too, and lie at its end
            var containers = LootContainer.Active;
            for (int i = 0; i < containers.Count; i++)
                if (containers[i] != null && containers[i].IsCorpse)
                    CarryThing(containers[i].transform, containers[i].GroundHeight, dt);
            var pickups = LootPickup.Active;
            for (int i = 0; i < pickups.Count; i++)
                if (pickups[i] != null)
                    CarryThing(pickups[i].transform, pickups[i].transform.position.y - 0.4f, dt);
        }

        void CarryThing(Transform thing, float foot, float dt)
        {
            if (path.Carries(thing.position, foot, out float along, out Vector3 aside) && along < path.Length - 0.6f)
                thing.position += path.Step(along, aside, false, dt);
        }

        // ---------- suitcases ----------

        Bag MakeBag(int number)
        {
            float yaw = number * 53f;
            var bag = new Bag { Along = Mathf.Lerp(firstBag, lastBag, (number + 0.4f) / Bags), Yaw = yaw };
            Vector3 at = path.At(bag.Along) + Vector3.up * BeltPath.Top;
            bag.Root = QuarryModels.Empty("Belt Bag", transform, at);
            // the Destructible takes this away, not the suitcase
            Transform nothing = QuarryModels.Empty("Lock", bag.Root, at);
            bag.Look = LuggageLook.Make(bag.Root, at, number % CheckpointContent.Bags.Length, yaw);
            bag.Box = bag.Root.gameObject.AddComponent<BoxCollider>();
            // as high as bullets fly
            bag.Box.center = Vector3.up * (BagHigh * 0.5f);
            bag.Box.size = new Vector3(0.8f, BagHigh, 0.8f);
            bag.Prop = bag.Root.gameObject.AddComponent<Destructible>();
            bag.Prop.Configure(DestructibleKind.Wood, BagHealth, nothing, new Color(0.47f, 0.29f, 0.18f), 0f);
            bag.Prop.Broken += _ => Open(bag, number);
            return bag;
        }

        // Nobody is pushed or held up by a suitcase.
        void LetPass(Bag bag)
        {
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
                if (bodies[i] != null && bodies[i].TryGetComponent(out CharacterController walker) && walker.enabled)
                    Physics.IgnoreCollision(walker, bag.Box);
        }

        void MoveBags(float dt)
        {
            // again now and then: a body that was switched off meanwhile has forgotten it
            if (Time.time >= nextPass)
            {
                nextPass = Time.time + 2f;
                foreach (Bag bag in bags)
                    if (!bag.Open && !bag.Gone)
                        LetPass(bag);
            }
            foreach (Bag bag in bags)
            {
                if (bag.Gone)
                    continue;
                bag.Along += (Raging ? BeltPath.RageSpeed : BeltPath.Speed) * dt;
                if (bag.Along >= lastBag)
                {
                    // an open one does not come round again
                    if (bag.Open)
                    {
                        bag.Gone = true;
                        bag.Root.gameObject.SetActive(false);
                        continue;
                    }
                    bag.Along -= lastBag - firstBag;
                }
                bag.Root.position = path.At(bag.Along) + Vector3.up * BeltPath.Top;
                // slips out from under one plate and in under the other
                bag.Root.localScale = Vector3.one * Mathf.Clamp(Mathf.Min(bag.Along - firstBag, lastBag - bag.Along) / GrowWithin, 0.05f, 1f);
            }
        }

        void Open(Bag bag, int number)
        {
            bag.Open = true;
            Vector3 at = bag.Root.position;
            LuggageLook.Burst(bag.Look, at, bag.Yaw);
            // its thing falls down beside the belt where there is room, else it rides on
            Vector3 way = path.Way(bag.Along), right = new Vector3(way.z, 0f, -way.x), down = path.At(bag.Along);
            for (int side = 1; side >= -1; side -= 2)
                if (QuarryModels.Stand(down + right * (side * DropAside), 0.6f, out Vector3 free))
                {
                    down = free;
                    break;
                }
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            if (catalog != null && catalog.TryGet(Packed[number % Packed.Length], out ItemDefinition item))
                LootPickup.SpawnDropped(item, 1, down, 0.3f);
            CombatFx.Sparkle(at + Vector3.up * 0.4f);
        }
    }

    // The screen over the scanner: a skeleton of light, and what is in the backpack as glowing shadows. Only to look at.
    public sealed class XrayScreen
    {
        const int Slots = 8;
        const float Wide = 3.4f, High = 2f, Over = 2.7f, StaysOn = 1.4f;
        const float PixelsWide = 340f, PixelsHigh = 200f;
        static readonly Color Back = new Color(0.01f, 0.07f, 0.1f, 0.88f), Bone = new Color(0.62f, 0.95f, 1f, 0.95f), Thing = new Color(0.25f, 0.85f, 1f, 0.95f);

        readonly GameObject root;
        readonly Image[] things = new Image[Slots];
        readonly RectTransform ray;
        float left, time;

        public XrayScreen(Transform parent)
        {
            root = new GameObject("X-ray Screen");
            root.transform.SetParent(parent, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(PixelsWide, PixelsHigh);
            rect.localScale = Vector3.one * (Wide / PixelsWide);
            Box(0f, 0f, PixelsWide + 10f, PixelsHigh + 10f, new Color(0.37f, 0.88f, 1f, 0.8f));
            Box(0f, 0f, PixelsWide, PixelsHigh, new Color(Back.r, Back.g, Back.b, 1f));
            Skeleton(-105f);
            for (int i = 0; i < Slots; i++)
            {
                things[i] = Box(-15f + i % 4 * 46f, 32f - i / 4 * 62f, 42f, 42f, Thing);
                things[i].preserveAspect = true;
            }
            ray = Box(0f, 0f, 5f, PixelsHigh, new Color(0.75f, 1f, 1f, 0.7f)).rectTransform;
            root.SetActive(false);
        }

        Image Box(float x, float y, float width, float height, Color color, float turn = 0f)
        {
            var go = new GameObject("Part");
            go.transform.SetParent(root.transform, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = new Vector2(width, height);
            image.rectTransform.anchoredPosition = new Vector2(x, y);
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
            return image;
        }

        // Waves.
        void Skeleton(float x)
        {
            Box(x, 68f, 30f, 28f, Bone);
            Box(x, 50f, 18f, 10f, Bone);
            foreach (float eye in new[] { -7f, 7f })
                Box(x + eye, 69f, 7f, 8f, Back);
            Box(x, 14f, 6f, 66f, Bone);
            for (int i = 0; i < 4; i++)
                Box(x, 36f - i * 11f, 42f - i * 4f, 5f, Bone);
            Box(x, -20f, 32f, 9f, Bone);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(x + side * 11f, -42f, 6f, 36f, Bone);
                Box(x + side * 12f, -74f, 5f, 28f, Bone);
            }
            Box(x - 30f, 22f, 5f, 34f, Bone, -14f);
            Box(x - 35f, -6f, 5f, 28f, Bone, -4f);
            Box(x + 32f, 44f, 5f, 30f, Bone, -62f);
            Box(x + 45f, 66f, 5f, 30f, Bone, 4f);
        }

        public void Open(Vector3 at, Health player)
        {
            left = StaysOn;
            time = 0f;
            int shown = 0;
            PlayerInventory pack = PlayerInventory.Instance;
            if (pack != null)
                foreach (GridInventory.Entry entry in pack.Inventory.Entries)
                {
                    if (shown >= Slots)
                        break;
                    if (entry.Item == null || entry.Item.Icon == null)
                        continue;
                    things[shown++].sprite = entry.Item.Icon;
                }
            for (int i = 0; i < Slots; i++)
                things[i].enabled = i < shown;
            BarkBubbles.Show(player.transform, 2.2f, shown == 0 ? "NOTHING TO DECLARE" : "ANYTHING TO DECLARE?", BorderLight.Scan, false);
        }

        public void Tick(float dt, bool inside, Health player)
        {
            left = inside ? StaysOn : left - dt;
            bool on = left > 0f && time >= 0f && player != null;
            if (root.activeSelf != on)
                root.SetActive(on);
            Camera cam = Camera.main;
            if (!on || cam == null)
                return;
            time += dt;
            // over his head and a little behind, so it never covers him
            root.transform.SetPositionAndRotation(player.transform.position + Vector3.up * (Over + High * 0.5f), cam.transform.rotation);
            ray.anchoredPosition = new Vector2(Mathf.PingPong(time * 260f, PixelsWide) - PixelsWide * 0.5f, 0f);
        }
    }
}
