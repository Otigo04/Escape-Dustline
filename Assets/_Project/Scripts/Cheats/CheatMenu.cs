using System;
using System.Collections.Generic;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Raid;
using Dustline.Save;
using Dustline.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Dustline.Cheats
{
    // The in-game cheat menu (UI Toolkit overlay). Only in the editor and in development builds (CheatMode creates it).
    // Open: the small "DEV" button at the top centre, F1, or a tap with three fingers.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CheatMenu : MonoBehaviour
    {
        static readonly string[] Tabs = { "Player", "Items", "Enemies", "World", "Events", "Arena", "Record", "Audio" };
        static readonly int[] Amounts = { 1, 10, 50, 100, 500, 999 };

        UIDocument document;
        VisualElement root, panel, body, tabRow;
        Button toggle;
        Label status, info;
        string tab = "Player";
        bool open;
        float nextTick;
        bool threeFingers;
        bool hideToggle;

        // items tab
        string group = "All";
        string search = "";
        int amount = 100;
        ScrollView itemList;

        // enemies tab
        int enemyIndex = 1;
        int enemyCount = 3;
        float enemyDistance = 9f;
        bool enemySquad = true;
        bool enemyHunt = true;

        float fixedStep;
        Func<Vector2, bool> innerBlock;
        PlayerWeapon blockedWeapon;

        public static CheatMenu Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            fixedStep = Time.fixedDeltaTime;

            var template = Resources.Load<PanelSettings>("UI/LoadingPanel");
            var settings = template != null ? Instantiate(template) : ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = "CheatPanel";
            settings.sortingOrder = 2000;

            document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = settings;
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Start() => Build();

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            CleanRecording.Forget();
            blockedWeapon = null;
            innerBlock = null;

            bool raid = FindAnyObjectByType<RaidManager>() != null;
            if (raid && ArenaSession.Active && ArenaDirector.Instance == null)
                ArenaDirector.Begin();
            // a camp loaded while the arena was still on (should not happen, the raid scene ends it): end it now
            if (!raid && ArenaSession.Active)
            {
                Debug.LogWarning("Arena: a scene without raid loaded while the arena was on. Back to the real save.");
                ArenaSession.Exit();
            }
        }

        // ----- Frame -----

        void Build()
        {
            root = document.rootVisualElement;
            root.Clear();
            var styles = Resources.Load<StyleSheet>("UI/Cheats");
            if (styles != null)
                root.styleSheets.Add(styles);
            root.pickingMode = PickingMode.Ignore;

            var layer = new VisualElement();
            layer.AddToClassList("cheat-root");
            layer.pickingMode = PickingMode.Ignore;
            root.Add(layer);

            toggle = new Button(() => SetOpen(!open)) { text = "DEV" };
            toggle.AddToClassList("cheat-toggle");
            layer.Add(toggle);

            info = new Label();
            info.AddToClassList("cheat-info");
            info.pickingMode = PickingMode.Ignore;
            layer.Add(info);

            panel = new VisualElement();
            panel.AddToClassList("cheat-panel");
            layer.Add(panel);

            var head = Row("cheat-head");
            head.Add(Text("DEV MENU", "cheat-title"));
            var close = new Button(() => SetOpen(false)) { text = "X" };
            close.AddToClassList("cheat-close");
            head.Add(close);
            panel.Add(head);

            status = Text("F1 or three fingers open this menu. O shows/hides the DEV button.", "cheat-status");
            panel.Add(status);

            tabRow = Row("cheat-tabs");
            panel.Add(tabRow);

            var scroll = new ScrollView(ScrollViewMode.Vertical) { touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped };
            scroll.AddToClassList("cheat-body");
            UI.DragScroll.Enable(scroll);
            panel.Add(scroll);
            body = scroll;

            SetOpen(false);
        }

        // For scripts and screenshots: opens the menu on a tab (null keeps the last one), or closes it.
        public void Show(string tabName, bool show = true)
        {
            if (!string.IsNullOrEmpty(tabName))
                tab = tabName;
            SetOpen(show);
        }

        void SetOpen(bool value)
        {
            open = value;
            if (panel == null)
                return;
            panel.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open)
                ShowTab(tab);
            BlockShooting(open);
            RefreshToggle();
        }

        void RefreshToggle()
        {
            if (toggle == null)
                return;
            bool ghost = hideToggle || CleanRecording.On;
            toggle.EnableInClassList("cheat-ghost", ghost && !open);
        }

        // The mouse must not shoot through the menu (touches are taken by the menu anyway).
        void BlockShooting(bool block)
        {
            PlayerWeapon weapon = CheatActions.Player != null ? CheatActions.Player.GetComponent<PlayerWeapon>() : null;
            if (block && weapon != null && blockedWeapon != weapon)
            {
                blockedWeapon = weapon;
                innerBlock = weapon.PointerBlocked;
                weapon.PointerBlocked = p => (open && OverMenu(p)) || (innerBlock != null && innerBlock(p));
            }
        }

        bool OverMenu(Vector2 screen)
        {
            if (panel == null || panel.panel == null)
                return false;
            Vector2 local = RuntimePanelUtils.ScreenToPanel(panel.panel, new Vector2(screen.x, Screen.height - screen.y));
            return panel.worldBound.Contains(local);
        }

        bool TypingInTextField()
        {
            return panel != null && panel.panel != null
                   && panel.panel.focusController?.focusedElement is TextField;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
                SetOpen(!open);

            // O shows or hides the DEV button (not while typing in a text field)
            if (keyboard != null && keyboard.oKey.wasPressedThisFrame && !TypingInTextField())
            {
                hideToggle = !hideToggle;
                RefreshToggle();
            }

            // three fingers at once toggle the menu
            Touchscreen touch = Touchscreen.current;
            if (touch != null)
            {
                int down = 0;
                foreach (var t in touch.touches)
                    if (t.press.isPressed)
                        down++;
                if (down >= 3 && !threeFingers)
                    SetOpen(!open);
                threeFingers = down >= 3;
            }

            if (Time.unscaledTime < nextTick)
                return;
            nextTick = Time.unscaledTime + 0.25f;

            CheatActions.NoteSpawn();
            CheatActions.TickHunters();
            if (CheatFlags.GodMode)
                CheatActions.EnsureGodComponent();
            if (CheatFlags.InfiniteAmmo)
                CheatActions.EnsureAmmo();
            if (CheatFlags.InfiniteGrenades)
                CheatActions.EnsureGrenade();
            if (CleanRecording.On)
                CleanRecording.Apply(document);
            if (open)
                BlockShooting(true);

            RefreshInfo();
            RefreshToggle();
        }

        void LateUpdate() => CleanRecording.Enforce();

        void RefreshInfo()
        {
            if (info == null)
                return;
            ArenaDirector arena = ArenaDirector.Instance;
            bool show = arena != null && !CleanRecording.On;
            info.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (show)
                info.text = arena.Finished
                    ? $"ARENA CLEARED  ·  {arena.Kills} kills"
                    : $"ARENA  ·  wave {arena.Wave}  ·  {arena.Alive} alive  ·  {arena.Kills} kills";
        }

        void Say(string text)
        {
            if (status != null)
                status.text = text ?? "";
        }

        // ----- Tabs -----

        void ShowTab(string name)
        {
            tab = name;
            tabRow.Clear();
            foreach (string t in Tabs)
            {
                string captured = t;
                var b = new Button(() => ShowTab(captured)) { text = t };
                b.AddToClassList("cheat-tab");
                b.EnableInClassList("cheat-on", t == tab);
                tabRow.Add(b);
            }

            body.Clear();
            switch (name)
            {
                case "Player": PlayerTab(); break;
                case "Items": ItemsTab(); break;
                case "Enemies": EnemiesTab(); break;
                case "World": WorldTab(); break;
                case "Events": EventsTab(); break;
                case "Arena": ArenaTab(); break;
                case "Record": RecordTab(); break;
                case "Audio": CheatAudioTab.Build(body, Say, () => ShowTab("Audio")); break;
            }
        }

        void PlayerTab()
        {
            Section("Combat");
            var row = Row();
            row.Add(Switch("God mode", () => CheatFlags.GodMode, v => { CheatFlags.GodMode = v; CheatActions.EnsureGodComponent(); }));
            row.Add(Switch("Infinite ammo", () => CheatFlags.InfiniteAmmo, v => { CheatFlags.InfiniteAmmo = v; if (v) CheatActions.EnsureAmmo(); }));
            row.Add(Switch("No reload", () => CheatFlags.NoReload, v => CheatFlags.NoReload = v));
            row.Add(Switch("Infinite grenades", () => CheatFlags.InfiniteGrenades, v => { CheatFlags.InfiniteGrenades = v; if (v) CheatActions.EnsureGrenade(); }));
            row.Add(Switch("One-hit kill", () => CheatFlags.OneHitKill, v => CheatFlags.OneHitKill = v));
            row.Add(Btn("Heal", () => Say(CheatActions.Heal())));
            body.Add(row);

            Section("Speed");
            body.Add(SliderRow("Walk", 0.5f, 3f, CheatFlags.SpeedMultiplier, v => CheatFlags.SpeedMultiplier = v, "x{0:0.0}"));

            Section("Coins and crystals");
            var money = Row();
            money.Add(Btn("Coins +1k", () => Say(Add(Currency.Coins, 1000))));
            money.Add(Btn("+10k", () => Say(Add(Currency.Coins, 10000))));
            money.Add(Btn("+100k", () => Say(Add(Currency.Coins, 100000))));
            money.Add(Btn("Coins 0", () => Say(CheatActions.SetCurrency(Currency.Coins, 0)), "cheat-small"));
            body.Add(money);
            var gems = Row();
            gems.Add(Btn("Crystals +100", () => Say(Add(Currency.Crystals, 100))));
            gems.Add(Btn("+1000", () => Say(Add(Currency.Crystals, 1000))));
            gems.Add(Btn("Crystals 0", () => Say(CheatActions.SetCurrency(Currency.Crystals, 0)), "cheat-small"));
            body.Add(gems);

            Section("Level and XP");
            var xp = Row();
            xp.Add(Btn("XP +1k", () => Say(CheatActions.AddXp(1000))));
            xp.Add(Btn("XP +10k", () => Say(CheatActions.AddXp(10000))));
            foreach (int level in new[] { 5, 10, 20, 30, 50 })
            {
                int l = level;
                xp.Add(Btn($"Lv {l}", () => Say(CheatActions.SetLevel(l))));
            }
            body.Add(xp);

            Section("Unlock");
            var unlock = Row();
            unlock.Add(Btn("All traders + buildings max", () => Say(CheatActions.UnlockAll()), "cheat-go"));
            body.Add(unlock);
            unlock.Add(Btn("Weapon mastery +1", () => Say(CheatActions.RaiseMastery())));
            body.Add(Hint("Works on the save you are playing (not in the arena). Levels only go up."));

            Section("Mailbox");
            var mail = Row();
            mail.Add(Btn("Gift letter", () => Say(CheatActions.SendMail("gift"))));
            mail.Add(Btn("Item package", () => Say(CheatActions.SendMail("item"))));
            mail.Add(Btn("Announcement", () => Say(CheatActions.SendMail("news"))));
            mail.Add(Btn("Expires in 2 min", () => Say(CheatActions.SendMail("expiring"))));
            body.Add(mail);

            Section("Loadout now (adds to backpack or storage)");
            var presets = Row();
            foreach (LoadoutPreset preset in LoadoutPresets.All)
            {
                LoadoutPreset p = preset;
                presets.Add(Btn(p.Name, () => Say(GivePreset(p))));
            }
            body.Add(presets);
        }

        static string Add(Currency currency, int amount)
        {
            GameState state = GameSession.Current;
            if (state == null)
                return "No game state yet.";
            return CheatActions.SetCurrency(currency, (int)Math.Min((long)state.Wallet.Get(currency) + amount, int.MaxValue));
        }

        // Equips the preset's pieces and adds its rounds and supplies, without taking anything away.
        static string GivePreset(LoadoutPreset preset)
        {
            ItemCatalog items = CheatActions.Items;
            if (items == null)
                return "No item catalog.";
            var wear = new List<string> { preset.Weapon };
            wear.AddRange(preset.Gear);
            foreach (string id in wear)
                if (items.TryGet(id, out ItemDefinition item))
                    CheatActions.Equip(item);

            GameState state = GameSession.Current;
            Dustline.Combat.WeaponDefinition weapon = RaidManager.Worn?.Weapon;
            ItemDefinition ammo = weapon != null ? LoadoutPresets.PickAmmo(items, weapon.AmmoType, preset.Ammo) : null;
            if (ammo != null)
                CheatActions.Give(ammo, preset.Rounds);
            foreach (var (id, count) in preset.Supplies)
                if (items.TryGet(id, out ItemDefinition item))
                    CheatActions.Give(item, count);
            CheatActions.EnsureAmmo();
            return state != null ? $"Loadout \"{preset.Name}\" given." : "No game state yet.";
        }

        void ItemsTab()
        {
            var groups = Row();
            foreach (string g in CheatGive.Groups)
            {
                string captured = g;
                var b = Btn(g, () => { group = captured; ShowTab("Items"); }, "cheat-small");
                b.EnableInClassList("cheat-on", g == group);
                groups.Add(b);
            }
            body.Add(groups);

            var line = Row();
            var field = new TextField { value = search };
            field.AddToClassList("cheat-search");
            field.RegisterValueChangedCallback(e => { search = e.newValue; FillItems(); });
            line.Add(field);
            line.Add(Text("Amount", "cheat-label"));
            foreach (int a in Amounts)
            {
                int captured = a;
                var b = Btn(a.ToString(), () => { amount = captured; ShowTab("Items"); }, "cheat-small");
                b.EnableInClassList("cheat-on", a == amount);
                line.Add(b);
            }
            body.Add(line);
            body.Add(Hint(CheatActions.InRaid ? "In a raid items go into the backpack." : "In the camp items go into storage."));

            itemList = new ScrollView(ScrollViewMode.Vertical);
            itemList.style.height = 520;
            // no mouse drag of its own: the page around it takes that one
            UI.ScrollLook.Apply(itemList);
            body.Add(itemList);
            FillItems();
        }

        void FillItems()
        {
            if (itemList == null)
                return;
            itemList.Clear();
            ItemCatalog items = CheatActions.Items;
            if (items == null)
            {
                itemList.Add(Hint("No item catalog (Resources/ItemCatalog)."));
                return;
            }

            foreach (ItemDefinition item in CheatGive.Filter(items.Items, group, search))
            {
                ItemDefinition it = item;
                var row = Row("cheat-item");
                var icon = new VisualElement();
                icon.AddToClassList("cheat-item-icon");
                if (item.Icon != null)
                    icon.style.backgroundImage = new StyleBackground(item.Icon);
                row.Add(icon);
                row.Add(Text(item.DisplayName, "cheat-item-name"));
                row.Add(Text(CheatGive.GroupOf(item), "cheat-item-group"));
                row.Add(Btn("Give", () => Say(CheatActions.Give(it, amount)), "cheat-go"));
                if (item.IsEquipment)
                    row.Add(Btn("Equip", () => Say(CheatActions.Equip(it))));
                itemList.Add(row);
            }
        }

        void EnemiesTab()
        {
            GameObject[] prefabs = CheatActions.EnemyPrefabs;
            if (prefabs.Length == 0)
            {
                body.Add(Hint("No enemy list (Resources/Cheats/CheatContent)."));
                return;
            }

            enemyIndex = Mathf.Clamp(enemyIndex, 0, prefabs.Length - 1);
            Section("Type");
            var types = Row();
            for (int i = 0; i < prefabs.Length; i++)
            {
                int captured = i;
                var b = Btn(CheatActions.EnemyName(prefabs[i]), () => { enemyIndex = captured; ShowTab("Enemies"); });
                b.EnableInClassList("cheat-on", i == enemyIndex);
                types.Add(b);
            }
            body.Add(types);

            Section("How many and where");
            body.Add(Stepper("Count", () => enemyCount, v => enemyCount = Mathf.Clamp(v, 1, 12)));
            body.Add(SliderRow("Distance", 3f, 20f, enemyDistance, v => enemyDistance = v, "{0:0} m"));
            var opts = Row();
            opts.Add(Switch("As squad", () => enemySquad, v => enemySquad = v));
            opts.Add(Switch("Hunt me", () => enemyHunt, v => enemyHunt = v));
            body.Add(opts);
            body.Add(Hint("They appear in front of you, in the aim direction (or where you look)."));

            var go = Row();
            go.Add(Btn("Spawn", () =>
            {
                if (CheatActions.Player == null)
                {
                    Say("Only in a raid.");
                    return;
                }
                var spawned = CheatActions.SpawnInFront(prefabs[enemyIndex], enemyCount, enemyDistance, enemySquad, enemyHunt);
                Say($"{spawned.Count} x {CheatActions.EnemyName(prefabs[enemyIndex])} spawned.");
            }, "cheat-go"));
            go.Add(Btn("Kill all", () => Say(CheatActions.KillAll()), "cheat-bad"));
            go.Add(Btn("Clear loot + bodies", () => Say(CheatActions.ClearLoot())));
            body.Add(go);
        }

        void WorldTab()
        {
            Section("Time of day (raid)");
            float hour = DayNightCycle.Instance != null ? DayNightCycle.Instance.Hour : 13f;
            body.Add(SliderRow("Hour", 0f, 24f, hour, v => Say(CheatActions.SetHour(v)), "{0:0.0} h"));
            var quick = Row();
            foreach (var (label, h) in new[] { ("Dawn", 5.5f), ("Day", 13f), ("Dusk", 19.5f), ("Night", 23f) })
            {
                float captured = h;
                quick.Add(Btn(label, () => Say(CheatActions.SetHour(captured))));
            }
            quick.Add(Switch("Flashlight", () => PlayerFlashlight.IsOn, v => Say(CheatActions.Flashlight(v))));
            body.Add(quick);

            Section("Weather (all maps)");
            var weather = Row();
            foreach (WeatherKind kind in System.Enum.GetValues(typeof(WeatherKind)))
            {
                WeatherKind captured = kind;
                weather.Add(Btn(kind.ToString(), () => Say(CheatActions.SetWeather(captured))));
            }
            body.Add(weather);

            Section("Slow motion");
            body.Add(SliderRow("Speed", 0.1f, 1f, Time.timeScale, SetTimeScale, "x{0:0.00}"));
            var slow = Row();
            foreach (float s in new[] { 0.25f, 0.5f, 1f })
            {
                float captured = s;
                slow.Add(Btn($"x{s:0.##}", () => { SetTimeScale(captured); ShowTab("World"); }));
            }
            body.Add(slow);

            Section("Raid");
            var raid = Row();
            raid.Add(Btn("Extract now", () => Say(CheatActions.Extract()), "cheat-go"));
            raid.Add(Btn("To nearest exit", () => Say(CheatActions.TeleportToExit())));
            raid.Add(Btn("To start point", () => Say(CheatActions.TeleportToSpawn())));
            body.Add(raid);
        }

        // Everything CheatEvents knows: the map you are on first, the others below.
        void EventsTab()
        {
            string here = CheatEvents.CurrentMap;
            EventSection("Every map (raid clock)", null);
            var maps = new List<string>();
            foreach (CheatEvents.Entry entry in CheatEvents.All)
                if (entry.Map != null && !maps.Contains(entry.Map))
                    maps.Insert(entry.Map == here ? 0 : maps.Count, entry.Map);
            foreach (string map in maps)
                EventSection(RaidMaps.Get(map).Name + (map == here ? " (you are here)" : ""), map);
            body.Add(Hint("Events work only in a raid on their map. Skipping the clock also starts planned events that are due."));
        }

        void EventSection(string title, string map)
        {
            Section(title);
            foreach (CheatEvents.Entry entry in CheatEvents.All)
            {
                if (entry.Map != map)
                    continue;
                CheatEvents.Entry e = entry;
                var row = Row();
                Button start = Btn(e.Name, null);
                start.clicked += () => { Say(e.Start()); start.EnableInClassList("cheat-on", e.Running()); };
                start.EnableInClassList("cheat-on", e.Running());
                row.Add(start);
                if (e.Place != null)
                    row.Add(Btn("Go there", () => Say(CheatEvents.GoTo(e)), "cheat-small"));
                row.Add(Hint(e.Hint));
                body.Add(row);
            }
        }

        void SetTimeScale(float value)
        {
            Time.timeScale = Mathf.Clamp(value, 0.05f, 1f);
            Time.fixedDeltaTime = fixedStep * Time.timeScale;
            Say($"Game speed x{Time.timeScale:0.00}");
        }

        void ArenaTab()
        {
            ArenaConfig c = ArenaSession.Active ? ArenaSession.Config : pending;
            body.Add(Hint("A combat sandbox on a copy of your save: nothing you do here is saved. Waves of enemies come at you."));

            Section("Map");
            var maps = Row();
            foreach (RaidMap map in RaidMaps.All)
            {
                if (!map.Available)
                    continue;
                string id = map.Id;
                var b = Btn(map.Name, () => { c.MapId = id; ShowTab("Arena"); });
                b.EnableInClassList("cheat-on", c.MapId == id);
                maps.Add(b);
            }
            body.Add(maps);

            Section("Loadout");
            var presets = Row();
            foreach (LoadoutPreset preset in LoadoutPresets.All)
            {
                string name = preset.Name;
                var b = Btn(name, () => { c.Preset = name; ShowTab("Arena"); }, "cheat-small");
                b.EnableInClassList("cheat-on", c.Preset == name);
                presets.Add(b);
            }
            body.Add(presets);

            Section("Enemies");
            var mix = Row();
            foreach (ArenaEnemies e in Enum.GetValues(typeof(ArenaEnemies)))
            {
                ArenaEnemies captured = e;
                var b = Btn(e.ToString(), () => { c.Enemies = captured; ShowTab("Arena"); }, "cheat-small");
                b.EnableInClassList("cheat-on", c.Enemies == e);
                mix.Add(b);
            }
            body.Add(mix);
            body.Add(Stepper("Per wave", () => c.WaveSize, v => c.WaveSize = Mathf.Clamp(v, 1, 15)));
            body.Add(Stepper("More each wave", () => c.Growth, v => c.Growth = Mathf.Clamp(v, 0, 5)));
            body.Add(Stepper("Waves (0 = endless)", () => c.Waves, v => c.Waves = Mathf.Clamp(v, 0, 50)));
            var opts = Row();
            opts.Add(Switch("Non-stop respawn", () => c.Continuous, v => c.Continuous = v));
            opts.Add(Switch("Keep map enemies", () => c.KeepMapEnemies, v => c.KeepMapEnemies = v));
            opts.Add(Switch("God mode", () => c.GodMode, v => { c.GodMode = v; if (ArenaSession.Active) CheatFlags.GodMode = v; }));
            opts.Add(Switch("Night", () => c.Night, v => c.Night = v));
            body.Add(opts);

            var go = Row();
            go.Add(Btn(ArenaSession.Active ? "Restart arena" : "Start arena", () => { SetOpen(false); ArenaSession.Start(Copy(c)); }, "cheat-go"));
            if (ArenaSession.Active)
                go.Add(Btn("Leave arena", () => { SetOpen(false); ArenaSession.Leave(); }, "cheat-bad"));
            body.Add(go);
        }

        readonly ArenaConfig pending = new ArenaConfig();

        static ArenaConfig Copy(ArenaConfig c) => JsonUtility.FromJson<ArenaConfig>(JsonUtility.ToJson(c));

        void RecordTab()
        {
            body.Add(Hint("Clean recording hides the HUD, the minimap and this button. The controls stay where they are " +
                          "and keep working, just invisible. Open this menu again with F1, three fingers, or a tap at the top centre."));
            var row = Row();
            row.Add(Switch("Clean recording", () => CleanRecording.On, v => { CleanRecording.Set(v, document); RefreshToggle(); }));
            row.Add(Switch("Show sticks", () => CleanRecording.ShowSticks, v => { CleanRecording.ShowSticks = v; CleanRecording.Apply(document); }));
            row.Add(Switch("Hide enemy bars", () => CleanRecording.HideEnemyBars, v => CleanRecording.HideEnemyBars = v));
            row.Add(Switch("Hide DEV button", () => hideToggle, v => { hideToggle = v; RefreshToggle(); }));
            body.Add(row);

            Section("Quick setup for a combat clip");
            var quick = Row();
            quick.Add(Btn("God + ammo + grenades", () =>
            {
                CheatFlags.GodMode = CheatFlags.InfiniteAmmo = CheatFlags.InfiniteGrenades = CheatFlags.NoReload = true;
                CheatActions.EnsureGodComponent();
                CheatActions.EnsureAmmo();
                CheatActions.EnsureGrenade();
                Say("God mode, infinite ammo and grenades, no reload.");
            }, "cheat-go"));
            quick.Add(Btn("All cheats off", () =>
            {
                CheatFlags.ResetAll();
                SetTimeScale(1f);
                Say("All cheats off.");
            }, "cheat-bad"));
            body.Add(quick);
            body.Add(Hint("In the editor: Dustline > Shorts records the Game view as a 9:16 video."));
        }

        // ----- Small builders -----

        static VisualElement Row(string extra = null)
        {
            var row = new VisualElement();
            row.AddToClassList("cheat-row");
            if (extra != null)
                row.AddToClassList(extra);
            return row;
        }

        static Label Text(string text, string cls)
        {
            var label = new Label(text);
            label.AddToClassList(cls);
            return label;
        }

        void Section(string text) => body.Add(Text(text, "cheat-section"));

        static Label Hint(string text) => Text(text, "cheat-hint");

        static Button Btn(string text, Action onClick, string extra = null)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("cheat-btn");
            if (extra != null)
                button.AddToClassList(extra);
            return button;
        }

        // A button that shows on (green) or off.
        Button Switch(string text, Func<bool> get, Action<bool> set)
        {
            Button button = null;
            button = Btn(text, () =>
            {
                set(!get());
                button.EnableInClassList("cheat-on", get());
                Say($"{text}: {(get() ? "on" : "off")}");
            });
            button.EnableInClassList("cheat-on", get());
            return button;
        }

        VisualElement Stepper(string text, Func<int> get, Action<int> set)
        {
            var row = Row();
            row.Add(Text(text, "cheat-label"));
            Label value = Text(get().ToString(), "cheat-value");
            row.Add(Btn("-", () => { set(get() - 1); value.text = get().ToString(); }, "cheat-small"));
            row.Add(value);
            row.Add(Btn("+", () => { set(get() + 1); value.text = get().ToString(); }, "cheat-small"));
            return row;
        }

        VisualElement SliderRow(string text, float min, float max, float start, Action<float> set, string format)
        {
            var row = Row();
            row.Add(Text(text, "cheat-label"));
            var slider = new Slider(min, max) { value = Mathf.Clamp(start, min, max) };
            slider.AddToClassList("cheat-slider");
            Label value = Text(string.Format(format, slider.value), "cheat-value");
            slider.RegisterValueChangedCallback(e =>
            {
                value.text = string.Format(format, e.newValue);
                set(e.newValue);
            });
            row.Add(slider);
            row.Add(value);
            return row;
        }
    }
}
