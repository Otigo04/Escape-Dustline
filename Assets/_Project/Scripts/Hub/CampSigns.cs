using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Crafting;
using Dustline.Quests;
using Dustline.Save;
using Dustline.Trading;
using UnityEngine;

namespace Dustline.Hub
{
    // The picture signs above everything one can use in the camp: a large icon on a board in the color of its quarter, at
    // most one status mark on the corner, and the name only at the place the player stands at.
    //
    // All signs and marks are one mesh with one material (atlas Resources/Camp/CampSigns, tools/textures/camp_signs.py).
    // It is only built again when a place or a mark changes. The camera never turns, so nothing has to follow it.
    public class CampSigns : MonoBehaviour
    {
        public enum Mark
        {
            None,
            Quest,    // a finished quest to turn in here
            Goods,    // something the forge has finished, or a blueprint in the storage that can be learned
            Upgrade   // the next level can be paid right now
        }

        public const string Texture = "Camp/CampSigns";
        const int Columns = 4, FirstMark = 11;
        public const float Size = 1.55f;
        const float MarkSize = 0.72f;
        // The icon is moved this far toward the camera, so no roof or chimney covers it. Without perspective that is not visible.
        public const float InFront = 8f;

        // cell in the atlas, in the order of camp_signs.py
        static int Cell(HubPlace place)
        {
            switch (place)
            {
                case HubPlace.Storage: return 0;
                case HubPlace.WeaponForge: return 1;
                case HubPlace.ArmorForge: return 2;
                case HubPlace.Container: return 3;
                case HubPlace.Quartermaster: return 4;
                case HubPlace.WeaponDealer: return 5;
                case HubPlace.ArmorDealer: return 6;
                case HubPlace.ScrapDealer: return 7;
                case HubPlace.Tailor: return 8;
                case HubPlace.RaidGate: return 9;
                case HubPlace.Elder: return 10;
                // the marks have 11 to 13
                case HubPlace.ClanPost: return 14;
                default: return -1;
            }
        }

        static string NameOf(HubPlace place) => place == HubPlace.Elder ? "Home" : HubPlaceInfo.Title(place);

        // The place of the texture for a cell.
        public static Rect UvOf(int cell)
        {
            const float step = 1f / Columns;
            return new Rect(cell % Columns * step, 1f - (cell / Columns + 1) * step, step, step);
        }

        public static bool HasSign(HubPlace place) => Cell(place) >= 0;

        GameState state;
        HubController hub;
        Material material;
        Mesh mesh;
        MeshRenderer board;
        Transform label;
        TextMesh labelText, labelShadow;
        HubInteractable named;
        UpgradeBars bars;
        bool dirty = true;
        float nextCheck;

        static readonly HubPlace[] Marked = (HubPlace[])Enum.GetValues(typeof(HubPlace));
        readonly Mark[] marks = new Mark[Marked.Length];
        readonly Vector3[] shownAt = new Vector3[32];
        int shown = -1;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        // For the tests and the log.
        public int SignCount => Mathf.Max(0, shown);

        public void Init(GameState gameState, HubController controller, Font font)
        {
            state = gameState;
            hub = controller;
            var particle = Resources.Load<Material>("Fx/CampParticle");
            var texture = Resources.Load<Texture2D>(Texture);
            if (particle == null || texture == null)
            {
                enabled = false;
                return;
            }

            material = new Material(particle) { name = "Camp Signs" };
            material.SetTexture("_BaseMap", texture);
            // over the smoke and the dust
            material.renderQueue = 3100;
            mesh = new Mesh { name = "Camp Signs" };
            mesh.MarkDynamic();
            var go = new GameObject("Signs");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            board = go.AddComponent<MeshRenderer>();
            board.sharedMaterial = material;
            board.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            board.receiveShadows = false;
            board.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            board.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            label = new GameObject("Sign Name").transform;
            label.SetParent(transform, false);
            (labelText, labelShadow) = AddText(label, string.Empty, font, 0.042f, new Color(1f, 0.95f, 0.8f));
            label.gameObject.SetActive(false);

            bars = gameObject.AddComponent<UpgradeBars>();
            bars.Init(state, particle, font);

            state.Changed += MarkDirty;
            hub.ModeChanged += OnModeChanged;
            hub.NearestChanged += ShowName;
            OnModeChanged();
        }

        void OnDestroy()
        {
            if (state != null)
                state.Changed -= MarkDirty;
            if (hub != null)
            {
                hub.ModeChanged -= OnModeChanged;
                hub.NearestChanged -= ShowName;
            }
            if (mesh != null)
                Destroy(mesh);
            if (material != null)
                Destroy(material);
        }

        void MarkDirty() => dirty = true;

        // The build mode has the names of the buildings and needs a free view.
        void OnModeChanged()
        {
            bool visible = hub.Mode == HubMode.Explore;
            board.enabled = visible;
            bars.Visible = visible;
            dirty |= visible;
            ShowName();
        }

        void ShowName()
        {
            named = hub.Mode == HubMode.Explore ? hub.Nearest : null;
            bool visible = named != null && HasSign(named.Place);
            label.gameObject.SetActive(visible);
            if (!visible)
                return;
            labelText.text = labelShadow.text = NameOf(named.Place);
            PlaceName();
        }

        void PlaceName()
        {
            Transform view = Camera.main != null ? Camera.main.transform : null;
            if (named == null || view == null)
                return;
            // over the time bar, if there is one
            float over = bars.Shows(named) ? 0.28f + UpgradeBars.Height + 0.32f : 0.28f;
            label.SetPositionAndRotation(named.SignPoint + view.up * (Size + over) - view.forward * InFront, view.rotation);
        }

        void LateUpdate()
        {
            if (!board.enabled)
                return;

            // a forge finishes while nothing else changes
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 1f;
                PlaceName();
                dirty |= GoodsChanged();
            }

            if (dirty)
            {
                dirty = false;
                ReadMarks();
                Build();
            }
            else if (Moved())
            {
                Build();
            }
        }

        // Buildings appear a frame after the camp, and an upgrade makes them taller.
        bool Moved()
        {
            IReadOnlyList<HubInteractable> all = HubInteractable.All;
            int n = 0;
            for (int i = 0; i < all.Count; i++)
            {
                if (!HasSign(all[i].Place))
                    continue;
                if (n >= shown || n >= shownAt.Length || shownAt[n] != all[i].SignPoint)
                    return true;
                n++;
            }
            return n != shown;
        }

        // ----- Status -----

        bool GoodsChanged()
        {
            return (marks[(int)HubPlace.WeaponForge] == Mark.Goods) != GoodsReady(Workshop.WeaponForge) && marks[(int)HubPlace.WeaponForge] != Mark.Quest
                || (marks[(int)HubPlace.ArmorForge] == Mark.Goods) != GoodsReady(Workshop.ArmorForge) && marks[(int)HubPlace.ArmorForge] != Mark.Quest;
        }

        bool GoodsReady(Workshop workshop)
        {
            long now = CraftingService.Now;
            for (int i = 0; i < state.CraftJobs.Count; i++)
                if (state.CraftJobs[i].Workshop == workshop && state.CraftJobs[i].IsReady(now))
                    return true;
            return false;
        }

        void ReadMarks()
        {
            QuestBook quests = QuestRuntime.Current;
            foreach (HubPlace place in Marked)
                marks[(int)place] = MarkOf(place, quests);
        }

        // At most one: what brings a reward first, then what is finished, then what could be bought.
        Mark MarkOf(HubPlace place, QuestBook quests)
        {
            string giver = GiverAt(place);
            bool quest = giver != null && quests != null && quests.ReadyCount(giver) > 0;
            bool goods = (place == HubPlace.WeaponForge && GoodsReady(Workshop.WeaponForge)) || (place == HubPlace.ArmorForge && GoodsReady(Workshop.ArmorForge))
                || (place == HubPlace.Storage && Blueprints.Learnable(state) != null);
            string building = BuildingAt(place);
            bool upgrade = building != null && BuildingService.Check(state, building) == UpgradeResult.Ok;
            return Pick(quest, goods, upgrade);
        }

        public static Mark Pick(bool quest, bool goods, bool upgrade) => quest ? Mark.Quest : goods ? Mark.Goods : upgrade ? Mark.Upgrade : Mark.None;

        // Whose finished quests are turned in here (QuestDef.giver).
        static string GiverAt(HubPlace place)
        {
            if (place == HubPlace.Elder)
                return QuestKinds.Mara;
            foreach (Dealer dealer in Dealers.All)
                if (HubPlaceInfo.ForBuilding(dealer.BuildingId) == place)
                    return dealer.StockId;
            return null;
        }

        public static string BuildingAt(HubPlace place)
        {
            foreach (string id in BuildingLevels.Upgradable)
                if (HubPlaceInfo.ForBuilding(id) == place)
                    return id;
            return null;
        }

        // ----- Mesh -----

        void Build()
        {
            Transform view = Camera.main != null ? Camera.main.transform : null;
            if (view == null)
            {
                dirty = true;
                return;
            }

            vertices.Clear();
            uvs.Clear();
            colors.Clear();
            triangles.Clear();
            shown = 0;
            Vector3 right = view.right, up = view.up;
            foreach (HubInteractable place in HubInteractable.All)
            {
                if (!HasSign(place.Place))
                    continue;
                if (shown < shownAt.Length)
                    shownAt[shown] = place.SignPoint;
                shown++;

                Vector3 foot = place.SignPoint - view.forward * InFront;
                Quad(foot + up * (Size * 0.5f), right * (Size * 0.5f), up * (Size * 0.5f), UvOf(Cell(place.Place)));
                Mark mark = marks[(int)place.Place];
                if (mark != Mark.None)
                    Quad(foot + right * (Size * 0.42f) + up * (Size * 0.92f) - view.forward * 0.05f, right * (MarkSize * 0.5f), up * (MarkSize * 0.5f), UvOf(FirstMark + (int)mark - 1));
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            PlaceName();
        }

        void Quad(Vector3 center, Vector3 right, Vector3 up, Rect uv)
        {
            int n = vertices.Count;
            vertices.Add(center - right - up);
            vertices.Add(center - right + up);
            vertices.Add(center + right + up);
            vertices.Add(center + right - up);
            uvs.Add(new Vector2(uv.xMin, uv.yMin));
            uvs.Add(new Vector2(uv.xMin, uv.yMax));
            uvs.Add(new Vector2(uv.xMax, uv.yMax));
            uvs.Add(new Vector2(uv.xMax, uv.yMin));
            for (int i = 0; i < 4; i++)
                colors.Add(Color.white);
            triangles.Add(n);
            triangles.Add(n + 1);
            triangles.Add(n + 2);
            triangles.Add(n);
            triangles.Add(n + 2);
            triangles.Add(n + 3);
        }

        // ----- Text -----

        // A line of text with a dark copy behind it, readable on every ground. The glyphs are rasterized at double size and
        // scaled down, crisp when the camera is close.
        public static (TextMesh text, TextMesh shadow) AddText(Transform parent, string text, Font font, float size, Color color)
        {
            TextMesh shadow = AddLine(parent, "Shadow", text, font, size, new Color(0.05f, 0.04f, 0.03f, 0.9f), new Vector3(size, -size, size) * 0.6f);
            return (AddLine(parent, "Text", text, font, size, color, Vector3.zero), shadow);
        }

        static TextMesh AddLine(Transform parent, string objectName, string text, Font font, float size, Color color, Vector3 offset)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var line = go.AddComponent<TextMesh>();
            line.text = text;
            line.font = font;
            line.fontSize = 96;
            line.characterSize = size;
            line.anchor = TextAnchor.MiddleCenter;
            line.alignment = TextAlignment.Center;
            line.color = color;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the text lies over its shadow and both over the signs
            renderer.sortingOrder = objectName == "Text" ? 3 : 2;
            return line;
        }
    }
}
