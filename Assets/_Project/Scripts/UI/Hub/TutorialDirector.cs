using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The guided first raid. Lives on the "Tutorial" object of the raid scene (built by Dustline > Build Tutorial).
    // Until the tutorial has been finished once, the normal crates and enemies are switched off and this object's own
    // three crates and single enemy are used, with arrows and short instructions for every step.
    [DefaultExecutionOrder(-200)]
    public class TutorialDirector : MonoBehaviour
    {
        [SerializeField] GameObject[] normalContent = new GameObject[0];
        [SerializeField] GameObject content;
        [SerializeField] LootContainer ruinCrate;
        [SerializeField] LootContainer[] postCrates = new LootContainer[0];
        [SerializeField] RangedEnemy enemy;
        [SerializeField] ExtractionZone exit;

        // The player is never knocked below this share of health here.
        const float HealthFloor = 0.4f;

        bool running;
        TutorialStep step = TutorialStep.Story;
        TutorialFacts facts;
        RaidManager manager;
        RaidInventoryScreen screen;
        GuideMarkers markers;
        GuidePointer pointer, edge;
        GuideBanner banner;
        string say;
        bool backpackSeen;
        bool mapOpened, mapDismissed;
        float mapWaited;

        public bool Running => running;
        public TutorialStep Step => step;

        public void Configure(GameObject[] normal, GameObject own, LootContainer ruin, LootContainer[] post, RangedEnemy raider, ExtractionZone zone)
        {
            normalContent = normal;
            content = own;
            ruinCrate = ruin;
            postCrates = post;
            enemy = raider;
            exit = zone;
        }

        // Before everyone's Start, so the raid only ever sees one of the two sets.
        void Awake()
        {
            running = !GameSession.Current.TutorialDone && content != null;
            if (content != null)
                content.SetActive(running);
            if (!running)
                return;

            foreach (GameObject go in normalContent)
                if (go != null)
                    go.SetActive(false);
            if (enemy != null)
                enemy.gameObject.SetActive(false);
            if (exit != null)
            {
                exit.Teaches = true;
                exit.Locked = true;
            }
        }

        void Start()
        {
            manager = RaidManager.Instance;
            if (!running || manager == null)
            {
                enabled = false;
                return;
            }

            manager.TutorialRun = true;
            PresetCrates();
            markers = GuideMarkers.Create();
            manager.Player.Damaged += OnDamaged;
        }

        void OnDestroy()
        {
            if (manager != null && manager.Player != null)
                manager.Player.Damaged -= OnDamaged;
        }

        void PresetCrates()
        {
            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            if (items == null)
                return;

            ruinCrate?.Preset(Stacks(items, ("ammo_pistol", 30), ("cloth", 4)));
            if (postCrates.Length > 0)
                postCrates[0].Preset(Stacks(items, ("bandage", 2), ("scrap", 6)));
            if (postCrates.Length > 1)
                postCrates[1].Preset(Stacks(items, ("metal", 4), ("scrap", 5), ("energy_bar", 1)));
        }

        static List<ItemStack> Stacks(ItemCatalog items, params (string id, int count)[] wanted)
        {
            var list = new List<ItemStack>();
            foreach (var (id, count) in wanted)
                if (items.TryGet(id, out ItemDefinition item))
                    list.Add(new ItemStack(item, count));
            return list;
        }

        void OnDamaged(Health health, DamageInfo info)
        {
            if (!health.IsDead && health.Fraction < HealthFloor)
                health.Heal(health.Max * HealthFloor - health.Current);
        }

        // ----- UI -----

        bool BuildUi()
        {
            if (banner != null)
                return true;

            screen = FindAnyObjectByType<RaidInventoryScreen>();
            if (screen == null || screen.Safe == null || screen.Hud == null)
                return false;

            screen.Hud.Tutorial = true;
            screen.Hud.HealHidden = true;
            screen.BagHidden = true;

            banner = new GuideBanner();
            screen.Safe.Add(banner);
            // below the windows and their dimmed background
            banner.SendToBack();

            pointer = new GuidePointer();
            edge = new GuidePointer();
            screen.Safe.Add(pointer);
            screen.Safe.Add(edge);

            screen.Modal.Open(new StoryWindow("The Dustline", "Mara (radio)",
                "Hey! Your truck is done for, I saw the smoke. My camp is not far. " +
                "Grab supplies on the way: there is a ruin to your right and an old guard post behind it. " +
                "Follow the yellow arrows, I'll talk you through it.", "Let's go",
                () => facts.StoryRead = true));
            return true;
        }

        void Update()
        {
            if (!BuildUi())
                return;

            if (manager.Result != null)
            {
                banner.Hide();
                pointer.Hide();
                edge.Hide();
                markers.Hide();
                return;
            }

            // the screen is gone while the scene is torn down
            if (screen == null || screen.Modal == null)
                return;

            Gather();
            TutorialStep next = TutorialScript.Next(step, facts);
            if (next != step)
                Enter(next);

            Show();
        }

        void Gather()
        {
            var window = screen.Modal.Current;
            facts.WindowOpen = screen.Modal.IsOpen;
            facts.RuinSearched = ruinCrate == null || ruinCrate.IsOpened;
            facts.PostSearched = 0;
            foreach (LootContainer crate in postCrates)
                if (crate == null || crate.IsOpened)
                    facts.PostSearched++;
            facts.EnemyDown = enemy == null || enemy.Health.IsDead;
            LootContainer body = Body;
            facts.BodySearched = enemy == null || (body != null && body.IsOpened);

            if (step == TutorialStep.Backpack)
            {
                if (window is InventoryWindow && window.Title == "Backpack")
                    backpackSeen = true;
                facts.BackpackClosed = backpackSeen && !screen.Modal.IsOpen;
            }

            MinimapView map = screen.Hud.Minimap;
            if (map == null)
                facts.MapSeen = true;
            else if (step == TutorialStep.Map)
            {
                mapOpened |= map.BigOpen;
                if (!facts.WindowOpen)
                    mapWaited += Time.deltaTime;
                facts.MapSeen = TutorialScript.MapDone(mapOpened, map.BigOpen, mapDismissed, mapWaited, exit != null && exit.PlayerInside);
            }
        }

        LootContainer Body => enemy != null && enemy.Health.IsDead ? enemy.GetComponent<LootContainer>() : null;

        void Enter(TutorialStep next)
        {
            step = next;
            UiKit.Bump(banner);
            CombatFx.PlaySound(FxSynth.Sound.Reveal, manager.Player.transform.position, 0.8f);

            switch (step)
            {
                case TutorialStep.Fight:
                    if (enemy != null)
                    {
                        enemy.gameObject.SetActive(true);
                        manager.Register(enemy);
                    }

                    break;

                case TutorialStep.Backpack:
                    screen.BagHidden = false;
                    var items = Resources.Load<ItemCatalog>("ItemCatalog");
                    // something to sort, even if the player left everything in the crates
                    if (items != null && items.TryGet("old_watch", out ItemDefinition watch))
                        manager.PlayerInventory.Inventory.Add(watch, 1);
                    break;

                case TutorialStep.Heal:
                    screen.Hud.HealHidden = false;
                    PrepareHeal();
                    break;

                // open already, so its dot is green while the map is explained
                case TutorialStep.Map:
                    screen.Hud.MapShown = true;
                    if (exit != null)
                        exit.Locked = false;
                    break;

                case TutorialStep.Exit:
                    screen.Hud.MapShown = true;
                    if (exit != null)
                        exit.Locked = false;
                    break;
            }
        }

        // The heal step needs a scratch and something to patch it with.
        void PrepareHeal()
        {
            Health player = manager.Player;
            if (player.Fraction > 0.65f)
                player.TakeDamage(new DamageInfo(player.Max * (player.Fraction - 0.55f), Team.Enemy));

            if (screen.Hud.Healer.Count == 0 && Resources.Load<ItemCatalog>("ItemCatalog").TryGet("bandage", out ItemDefinition bandage))
                manager.PlayerInventory.Inventory.Add(bandage, 1);

            screen.Hud.Healer.Healed += OnHealed;
        }

        void OnHealed(float amount)
        {
            facts.Healed = true;
            screen.Hud.Healer.Healed -= OnHealed;
        }

        // Text, arrows and pointers of the current step.
        void Show()
        {
            pointer.Hide();
            edge.Hide();
            markers.Hide();
            say = null;
            Vector2? watch = null;

            bool window = screen.Modal.IsOpen;
            VisualElement search = screen.Safe.Q("container-prompt");
            bool canSearch = search != null && search.ClassListContains("visible");

            switch (step)
            {
                case TutorialStep.Ruin:
                    Loot(ruinCrate, "Follow the yellow arrows to the ruin", canSearch, search, window);
                    break;

                case TutorialStep.GuardPost:
                    LootContainer crate = null;
                    foreach (LootContainer c in postCrates)
                        if (c != null && !c.IsOpened)
                        {
                            crate = c;
                            break;
                        }

                    Loot(crate, $"Search the guard post ({facts.PostSearched}/{TutorialScript.PostCrates})", canSearch, search, window);
                    break;

                case TutorialStep.Fight:
                    say = "Raider! Drag the RIGHT stick toward the raider to shoot";
                    if (enemy != null)
                    {
                        Guide(enemy.transform.position, 2.6f, 1f);
                        watch = ToPanel(enemy.transform.position + Vector3.up);
                        // the hint on the stick goes away for good once the player has used it
                        aimed |= manager.Player.TryGetComponent(out PlayerWeapon weapon) && weapon.IsAiming;
                        if (!aimed)
                            pointer.PointAt(screen.Hud.AimStick);
                    }

                    break;

                case TutorialStep.LootBody:
                    Loot(Body, "Raider down! Loot the body", canSearch, search, window);
                    break;

                case TutorialStep.Backpack:
                    bool open = screen.Modal.Current is InventoryWindow && window;
                    say = open
                        ? "Tap an item, then an empty cell to move it. Close with X when done"
                        : "Open your backpack and sort it";
                    if (!open)
                        pointer.PointAt(screen.BagButton);
                    break;

                case TutorialStep.Heal:
                    say = "You are hurt. Tap the green + to bandage yourself";
                    if (!screen.Hud.Healer.IsHealing)
                        pointer.PointAt(screen.Hud.HealButton);
                    break;

                case TutorialStep.Map:
                    bool large = screen.Hud.Minimap != null && screen.Hud.Minimap.BigOpen;
                    say = large
                        ? "The green dot is your way out. Bosses show as red skulls, there is none here. Tap the map to close it"
                        : "Your map: green dots are exits, red skulls are bosses. Tap it!";
                    if (!large && screen.Hud.Minimap != null)
                        pointer.PointAt(screen.Hud.Minimap.Root);
                    break;

                case TutorialStep.Exit:
                    say = "Follow the green smoke and stand in it to get out!";
                    if (exit != null)
                        Guide(exit.transform.position, 3.4f, exit.Radius);
                    break;
            }

            // the open map lies over the left edge, so there the words are on the map
            bool onMap = screen.Hud.Minimap != null && screen.Hud.Minimap.BigOpen;
            screen.Hud.Minimap?.SetCaption(onMap && !window ? say : null);

            // in a window the words move into the window, otherwise they sit at the left edge
            screen.Modal.SetHint(window && step != TutorialStep.Story ? say : null);
            if (window || onMap || step == TutorialStep.Story || say == null)
                banner.Hide();
            else
                banner.Show(say, $"STEP {(int)step} / {(int)TutorialStep.Exit}", null, step == TutorialStep.Map ? SkipMap : null);

            if (watch == null && markers.gameObject.activeSelf && target.HasValue)
                watch = ToPanel(target.Value);
            banner.KeepClear(watch);
            target = null;
        }

        void SkipMap() => mapDismissed = true;

        void Loot(LootContainer target, string walking, bool canSearch, VisualElement searchButton, bool window)
        {
            if (window)
            {
                bool left = screen.Modal.Current is InventoryWindow && target != null && target.HasLootLeft;
                say = left ? "Tap \"Take all\" to grab your loot" : "Got it! Close the window with the X";
                VisualElement next = left
                    ? screen.Safe.Q("take-all")
                    : screen.Safe.Q(className: "btn-close");
                pointer.PointAt(next);
                return;
            }

            if (target == null)
            {
                say = walking;
                return;
            }

            if (canSearch)
            {
                say = "Tap SEARCH";
                pointer.PointAt(searchButton);
            }
            else
                say = walking;

            Guide(target.transform.position, target.IsCorpse ? 1.6f : 2f, 1.1f);
        }

        bool aimed;
        Vector3? target;

        Vector2? ToPanel(Vector3 world)
        {
            Camera camera = Camera.main;
            IPanel panel = screen.Safe.panel;
            if (camera == null || panel == null)
                return null;

            Vector3 point = camera.WorldToScreenPoint(world);
            return RuntimePanelUtils.ScreenToPanel(panel, new Vector2(point.x, Screen.height - point.y));
        }

        // Arrow in the world, a trail from the player and, while the target is out of view, an arrow at the screen edge.
        void Guide(Vector3 target, float height, float radius)
        {
            markers.Show(target, height, radius, manager.Player.transform.position);
            this.target = target + Vector3.up;

            Camera camera = Camera.main;
            IPanel panel = screen.Safe.panel;
            if (camera == null || panel == null || pointer.style.display == DisplayStyle.Flex)
                return;

            Vector3 point = camera.WorldToScreenPoint(target + Vector3.up);
            Vector2 local = screen.Safe.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(point.x, Screen.height - point.y)));
            edge.PointOffScreen(local, 130f, 300f);
        }
    }
}
