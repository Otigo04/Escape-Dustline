using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The raid HUD (UI Toolkit): health, boss bar, objective, both sticks, ammunition, dodge / grenade / reload buttons,
    // extraction progress and the result screen. Owned and ticked by RaidInventoryScreen. Texts are English.
    public class RaidHud
    {
        readonly RaidManager manager;
        readonly Health health;
        readonly PlayerInventory inventory;
        readonly PlayerController controller;
        readonly PlayerWeapon weapon;
        readonly DodgeAbility dodge;
        readonly System.Action<string> toast;
        readonly System.Action reportBug;
        readonly ExtractionZone[] zones;
        readonly List<RangedEnemy> bosses = new List<RangedEnemy>();
        float flashAlpha;
        float flashFade;
        float glareAlpha;

        // The hit flash: a red rim at the screen edges, the middle stays clear. How long it fades, in seconds.
        public const float FlashSeconds = 0.35f;
        static Texture2D edgeTexture;

        readonly VisualElement safe, controls, flash, glare, bossBox, extractBox, extractFill;
        readonly HealthDisplay healthDisplay;
        readonly SegmentBar bossBar;
        readonly Label bossName, extractLabel;
        readonly VirtualJoystick moveStick, aimStick;
        readonly HudButton dodgeButton, reloadButton;
        readonly HealPicker healPicker;
        readonly BuffStrip buffStrip = new BuffStrip();
        // null if the player carries no weapon component
        readonly GrenadePicker grenadePicker;
        readonly AmmoDisplay ammo;
        readonly Sprite plainWeaponIcon;
        readonly PlayerHealer healer;
        readonly HudButton flashlightButton;
        readonly Dustline.Raid.PlayerFlashlight flashlight;
        readonly MinimapView minimap;
        readonly RaidClockView clockView;
        readonly QuestTracker questTracker;
        readonly TrackedList trackedList = new TrackedList();

        public PlayerHealer Healer => healer;

        // The controls a tutorial can point at or hold back.
        public VisualElement HealButton => healPicker.Button;
        public HealPicker HealPicker => healPicker;
        public VisualElement AimStick => aimStick.Ring;
        public bool HealHidden { get; set; }
        // The choice of the heal or the grenade button is open.
        public bool ChoiceOpen => healPicker.IsOpen || (grenadePicker != null && grenadePicker.IsOpen);
        // The world prompt shows (ContainerInteraction): the extraction bar makes room for it.
        public bool PromptShown { get; set; }
        // How far up the extraction bar has to go for the button of a quest action (QuestInteraction), 0 = no need.
        public float ExtractRoom { private get; set; }
        public bool Tutorial { get; set; }
        // The tutorial has come to the map: it shows from then on.
        public bool MapShown { get; set; }
        // null on a scene without a baked map
        public MinimapView Minimap => minimap;

        public RaidHud(VisualElement safeArea, RaidManager raid, System.Action<string> showToast, System.Action onReportBug = null)
        {
            safe = safeArea;
            manager = raid;
            toast = showToast;
            reportBug = onReportBug;
            health = raid.Player;
            inventory = raid.PlayerInventory;
            controller = health.GetComponent<PlayerController>();
            weapon = health.GetComponent<PlayerWeapon>();
            dodge = health.GetComponent<DodgeAbility>();
            healer = health.GetComponent<PlayerHealer>();
            if (healer == null)
                healer = health.gameObject.AddComponent<PlayerHealer>();
            healer.Init(health, inventory);
            flashlight = health.GetComponent<Dustline.Raid.PlayerFlashlight>();
            if (flashlight == null)
                flashlight = health.gameObject.AddComponent<Dustline.Raid.PlayerFlashlight>();
            zones = Object.FindObjectsByType<ExtractionZone>();
            foreach (RangedEnemy enemy in Object.FindObjectsByType<RangedEnemy>())
                if (enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Boss)
                    bosses.Add(enemy);

            flash = UiKit.Div("hud-flash");
            flash.pickingMode = PickingMode.Ignore;
            flash.style.backgroundImage = new StyleBackground(EdgeTexture());
            safe.Add(flash);

            // a flashbang in the eyes: white over the fight, but under every button and bar
            glare = UiKit.Div("hud-glare");
            glare.pickingMode = PickingMode.Ignore;
            safe.Add(glare);

            controls = UiKit.Div("hud");
            controls.pickingMode = PickingMode.Ignore;
            safe.Add(controls);

            // sticks first, so the buttons lie on top of their zones
            var settings = GameSession.Current.Settings;
            moveStick = new VirtualJoystick();
            moveStick.AddToClassList("stick-left");
            aimStick = new VirtualJoystick { RightSide = true, Accent = new Color(0.9f, 0.32f, 0.26f) };
            aimStick.AddToClassList("stick-right");
            moveStick.Configure(settings.floatingSticks, settings.stickSize, settings.stickOpacity);
            aimStick.Configure(settings.floatingSticks, settings.stickSize, settings.stickOpacity);
            controls.Add(moveStick);
            controls.Add(aimStick);

            healthDisplay = new HealthDisplay();
            controls.Add(healthDisplay);

            bossBox = UiKit.Div("hud-boss");
            bossBox.pickingMode = PickingMode.Ignore;
            bossName = UiKit.Text("", "hud-boss-name");
            bossBar = new SegmentBar(20) { Fill = new Color(0.9f, 0.3f, 0.22f) };
            bossBar.AddToClassList("hud-boss-bar");
            bossBox.Add(bossName);
            bossBox.Add(bossBar);
            controls.Add(bossBox);

            // ammunition: bottom row, left of the dodge button. Not a touch target, and below the big map like the rest here.
            ammo = new AmmoDisplay();
            controls.Add(ammo);
            // the items the player looks for, under the backpack
            controls.Add(trackedList);
            plainWeaponIcon = UiKit.UiIcon("slot_weapon");

            // top right next to the backpack; before the buttons, so they stay on top on very wide screens
            minimap = MinimapView.Create(controls, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, health.transform, zones);
            // the raid clock left of the minimap, its banners under the top edge (RaidEscalation)
            clockView = new RaidClockView(controls);
            // the tracked quests under the health bar (Dustline.Quests)
            questTracker = new QuestTracker(controls);

            dodgeButton = new HudButton(HudIcon.Dodge, RaidHudLayout.DodgeSize, new Color(0.36f, 0.78f, 1f), () => dodge?.RequestDodge());
            Place(dodgeButton, RaidHudLayout.DodgeRight, RaidHudLayout.DodgeBottom);
            reloadButton = new HudButton(HudIcon.Reload, RaidHudLayout.ReloadSize, new Color(0.95f, 0.79f, 0.3f), () => weapon?.Reload());
            Place(reloadButton, RaidHudLayout.ReloadRight, RaidHudLayout.ReloadBottom);
            // above the reload button, under the backpack; the position is checked in the play test
            flashlightButton = new HudButton(HudIcon.Flashlight, RaidHudLayout.FlashlightSize, new Color(1f, 0.92f, 0.6f), () => flashlight.Toggle());
            Place(flashlightButton, RaidHudLayout.FlashlightRight, RaidHudLayout.FlashlightBottom);

            extractBox = UiKit.Div("hud-extract");
            extractBox.pickingMode = PickingMode.Ignore;
            extractLabel = UiKit.Text("", "search-label");
            var track = UiKit.Div("bar-track", "tall");
            extractFill = UiKit.Div("bar-fill", "search-fill");
            track.Add(extractFill);
            extractBox.Add(extractLabel);
            extractBox.Add(track);
            controls.Add(extractBox);

            // next to the move stick, last: its fly-out lies over the stick's zone and must get its touches first
            healPicker = new HealPicker(controls, healer, Heal, toast);
            controls.Add(buffStrip);
            if (weapon != null)
                grenadePicker = new GrenadePicker(controls, weapon, toast);

            if (weapon != null)
            {
                weapon.PointerBlocked = IsOnHud;
                weapon.OutOfAmmo += OnOutOfAmmo;
            }

            health.Changed += RefreshHealth;
            health.Damaged += OnDamaged;
            inventory.Collected += OnCollected;
            inventory.NoRoom += OnNoRoom;
            manager.Ended += ShowResult;

            manager.Gear.Changed += RefreshArmor;
            RefreshArmor();
            RefreshHealth(health);
            if (manager.Result != null)
                ShowResult(manager.Result);
        }

        void Place(HudButton button, float right, float bottom)
        {
            button.style.right = right;
            button.style.bottom = bottom;
            controls.Add(button);
        }

        void Heal()
        {
            switch (healer.TryHeal())
            {
                case PlayerHealer.StartResult.FullHealth: toast("Already at full health"); break;
                case PlayerHealer.StartResult.NothingToUse: toast("No healing items left"); break;
            }
        }

        void RefreshArmor() => healthDisplay.SetArmor(manager.Gear.DamageReduction);

        public void Dispose()
        {
            clockView?.Dispose();
            questTracker?.Dispose();
            if (weapon != null)
            {
                weapon.PointerBlocked = null;
                weapon.OutOfAmmo -= OnOutOfAmmo;
            }

            if (health != null)
            {
                health.Changed -= RefreshHealth;
                health.Damaged -= OnDamaged;
            }

            if (inventory != null)
            {
                inventory.Collected -= OnCollected;
                inventory.NoRoom -= OnNoRoom;
            }

            if (manager != null)
            {
                manager.Ended -= ShowResult;
                manager.Gear.Changed -= RefreshArmor;
            }
        }

        // A click on a button or a stick must not fire the weapon.
        bool IsOnHud(Vector2 screenPosition)
        {
            IPanel panel = safe.panel;
            if (panel == null)
                return false;

            Vector2 flipped = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            VisualElement picked = panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, flipped));
            return picked != null && picked != panel.visualTree;
        }

        bool BlocksPinch(Vector2 screenPosition)
        {
            IPanel panel = safe.panel;
            return panel == null || VirtualJoystick.BlocksPinch(panel,
                RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y)));
        }

        Vector4 appliedSafeArea;
        float appliedWidth;

        // Keeps the HUD out of the notch and the rounded corners, like the camp does (HubScreen.ApplySafeArea).
        void ApplySafeArea()
        {
            VisualElement root = safe.parent;
            float width = root != null ? root.resolvedStyle.width : 0f;
            ScreenInsets edges = ScreenInsets.Current();
            // left and right change places when the phone is turned around
            var area = new Vector4(edges.Left, edges.Right, edges.Top, edges.Bottom);
            if (!(width > 0f) || Screen.width <= 0 || (area == appliedSafeArea && Mathf.Approximately(width, appliedWidth)))
                return;

            appliedSafeArea = area;
            appliedWidth = width;
            ScreenInsets inset = HudFit.Apply(safe, root);
            // the hit flash still reaches the real screen edges
            flash.style.left = -40f - inset.Left;
            flash.style.right = -40f - inset.Right;
            flash.style.top = -30f - inset.Top;
            flash.style.bottom = -30f - inset.Bottom;
            glare.style.left = flash.style.left;
            glare.style.right = flash.style.right;
            glare.style.top = flash.style.top;
            glare.style.bottom = flash.style.bottom;
        }

        public void Tick(bool windowOpen)
        {
            ApplySafeArea();
            healthDisplay.Tick(Time.unscaledDeltaTime);
            bossBar.Tick(Time.unscaledDeltaTime);
            if (flashAlpha > 0f)
            {
                // own value: resolvedStyle reads 1 before the first style pass, which painted the screen red at raid start;
                // real time, so a hit stop does not hold the red
                flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * flashFade);
                flash.style.opacity = flashAlpha;
            }

            float white = PlayerGlare.Alpha;
            if (white != glareAlpha)
            {
                glareAlpha = white;
                glare.style.opacity = white;
            }

            CameraRig.IsometricFollowCamera view = CameraRig.IsometricFollowCamera.Current;
            if (view != null && view.Pinch.Blocked == null)
                view.Pinch.Blocked = BlocksPinch;
            if (windowOpen || (view != null && view.Pinch.Active))
            {
                moveStick.Cancel();
                aimStick.Cancel();
            }

            if (controller != null)
                controller.ExternalInput = moveStick.Value;
            if (weapon != null)
            {
                weapon.ExternalAim = aimStick.Value;
                weapon.Holstered = windowOpen || manager.Result != null || healer.IsHealing;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.hKey.wasPressedThisFrame && !windowOpen && manager.Result == null)
                Heal();
            if (keyboard != null && keyboard.fKey.wasPressedThisFrame && !windowOpen && manager.Result == null)
                flashlight.Toggle();
            flashlightButton.style.opacity = flashlight.On ? 1f : 0.5f;
            healPicker.Tick(windowOpen || HealHidden || manager.Result != null);
            buffStrip.Tick(manager.Buffs, Time.time);
            if (grenadePicker != null)
            {
                grenadePicker.Tick(windowOpen || Tutorial || manager.Result != null);
                grenadePicker.Button.style.display = Tutorial ? DisplayStyle.None : DisplayStyle.Flex;
            }

            healPicker.Button.SetCooldown(healer.IsHealing ? 1f - healer.Progress : 0f);
            healPicker.Button.style.display = HealHidden ? DisplayStyle.None : DisplayStyle.Flex;

            UpdateAmmo();
            UpdateBoss();
            UpdateExtraction();
            dodgeButton.style.display = Tutorial ? DisplayStyle.None : DisplayStyle.Flex;
            if (Tutorial)
                flashlightButton.style.display = DisplayStyle.None;

            if (minimap != null)
            {
                bool shown = !Tutorial || MapShown;
                minimap.SetVisible(shown);
                if (shown)
                    minimap.Tick();
            }

            clockView.EventLine = minimap != null ? minimap.EventLine : "";
            clockView.Tick(!Tutorial && manager.State == RaidState.Running);
            questTracker.Tick(!Tutorial && manager.State == RaidState.Running);
            trackedList.Tick(!Tutorial && manager.State == RaidState.Running, GameSession.Current, manager);

            if (dodge != null)
                dodgeButton.SetCooldown(dodge.CooldownRemaining / Mathf.Max(0.1f, dodge.Cooldown));
        }

        void UpdateAmmo()
        {
            WeaponDefinition w = weapon != null ? weapon.Weapon : null;
            bool uses = weapon != null && weapon.UsesAmmo;
            ammo.style.display = uses ? DisplayStyle.Flex : DisplayStyle.None;
            reloadButton.style.display = uses ? DisplayStyle.Flex : DisplayStyle.None;
            if (!uses)
                return;

            bool reloading = weapon.IsReloading;
            // a broken weapon in the slot leaves you with the spare one, which has no picture of its own
            ItemDefinition item = manager.Gear.WeaponItem;
            ammo.SetWeapon(item != null && item.Weapon == w && item.Icon != null ? item.Icon : plainWeaponIcon);
            ammo.Set(weapon.Magazine, w.MagazineSize, weapon.Reserve, reloading, weapon.ReloadProgress);
            ammo.Tick(Time.unscaledDeltaTime);
            reloadButton.SetCooldown(reloading ? 1f - weapon.ReloadProgress : 0f);
        }

        void UpdateBoss()
        {
            RangedEnemy active = null;
            foreach (RangedEnemy boss in bosses)
                if (boss != null && boss.IsEngaged && !boss.Health.IsDead)
                    active = boss;

            bossBox.style.display = active != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (active == null)
                return;

            bossName.text = active.Definition.DisplayName.ToUpperInvariant();
            if (!Mathf.Approximately(bossBar.Value, active.Health.Fraction))
                bossBar.Set(active.Health.Fraction);
        }

        void UpdateExtraction()
        {
            ExtractionZone active = null;
            foreach (ExtractionZone zone in zones)
                if (zone != null && zone.PlayerInside && (active == null || zone.Progress01 > active.Progress01))
                    active = zone;

            bool show = active != null && manager.State == RaidState.Running;
            extractBox.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show)
                return;

            extractBox.style.bottom = Mathf.Max(ExtractRoom, PromptShown ? RaidHudLayout.ExtractAbovePrompt : RaidHudLayout.ExtractBottom);
            extractFill.style.width = Length.Percent(active.Progress01 * 100f);
            // a closed exit says when it opens, a call-in warns that it is loud
            if (!active.IsOpen)
                extractLabel.text = $"CLOSED  {active.Status.ToUpperInvariant()}";
            else if (active.Rule == ExitRule.CallIn && !RaidEscalation.ExitsForced)
                extractLabel.text = $"SIGNALLING  {active.HoldSeconds * (1f - active.Progress01):0.0}s  THEY CAN HEAR YOU";
            else
                extractLabel.text = $"EXTRACTING  {active.HoldSeconds * (1f - active.Progress01):0.0}s";
        }

        // Small steps that teach the first map.
        void RefreshHealth(Health source) => healthDisplay.Set(source.Current, source.Max);

        void OnDamaged(Health source, DamageInfo info)
        {
            float strength = FlashStrength(source.LastTaken, source.Max);
            if (strength <= flashAlpha)
                return;
            flashAlpha = strength;
            flashFade = strength / FlashSeconds;
            flash.style.opacity = flashAlpha;
        }

        // How strong the red rim of a hit is (0..1): a graze shows a hint of it, a hit for a quarter of the health or more
        // the full rim. The rim is see-through in the middle, so even the strongest never hides the fight.
        public static float FlashStrength(float damage, float maxHealth)
        {
            if (damage <= 0f)
                return 0f;
            float share = damage / Mathf.Max(1f, maxHealth);
            return Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(share * 4f));
        }

        // White at the edges, clear in the middle; the flash tints it red. Made once.
        static Texture2D EdgeTexture()
        {
            if (edgeTexture != null)
                return edgeTexture;

            const int size = 128;
            edgeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Hit Edge" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(EdgeAlpha((x + 0.5f) / size, (y + 0.5f) / size) * 255f));
            edgeTexture.SetPixels32(pixels);
            edgeTexture.Apply();
            return edgeTexture;
        }

        // Alpha of the rim at a point of the screen (0..1 on both axes): zero in the inner part, rising towards the edges.
        public static float EdgeAlpha(float u, float v)
        {
            float dx = u * 2f - 1f, dy = v * 2f - 1f;
            float r = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 0.6f + Mathf.Sqrt(dx * dx + dy * dy) * 0.4f;
            float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1.15f, r));
            return a * 0.7f;
        }

        void OnCollected(ItemDefinition item, int count) => toast($"+{count} {item.DisplayName}");

        void OnNoRoom(ItemDefinition item) => toast("Backpack is full");

        void OnOutOfAmmo() => toast("Out of ammo!");

        // The camp's next goal under the result (MVP check P1-2): tapping it goes home and opens the window there.
        void AddNextGoal(VisualElement panel)
        {
            GameState state = GameSession.Current;
            if (state == null || !state.TutorialDone)
                return;
            Progression.Goal goal = HubScreen.CurrentGoal(state, Resources.Load<Dustline.Hub.HubConfig>("HubConfig"));
            Button line = HubScreen.NextGoalLine(() =>
            {
                HubScreen.OpenOnArrival = goal;
                manager.ReturnToBase();
            });
            line.AddToClassList("in-result");
            HubScreen.ShowGoal(line, goal);
            panel.Add(line);
        }

        void ShowResult(RaidResult result)
        {
            bool extracted = result.Outcome == RaidState.Extracted;
            moveStick.Cancel();
            aimStick.Cancel();
            controls.style.display = DisplayStyle.None;
            if (extracted)
                Audio.Sfx.PlayFlat("sting_extracted");

            bool tutorialDone = extracted && manager.TutorialRun;
            string title = tutorialDone ? "TUTORIAL COMPLETE" : extracted ? "EXTRACTED" : "YOU DIED";
            string subtitle = extracted ? "Loot secured in storage, supplies stay packed" : "Everything in your backpack is lost";
            int gearLost = result.Gear?.Lost.Count ?? 0;
            if (gearLost > 0)
                subtitle += $", and {gearLost} worn {UiKit.Plural(gearLost, "piece", "pieces")}";
            if (result.ItemsNotStored > 0)
            {
                int packed = result.ItemsNotStored - result.ItemsLost;
                subtitle += $"\nStorage full: {(packed > 0 ? $"{packed} stay in your backpack" : "")}" +
                            $"{(packed > 0 && result.ItemsLost > 0 ? ", " : "")}{(result.ItemsLost > 0 ? $"{result.ItemsLost} left behind" : "")}";
            }
            if (tutorialDone)
                subtitle = $"LEVEL UP!  You are level {GameSession.Current.Profile.Level}  |  +1 skill point\n" +
                           $"+{RaidManager.TutorialCoins} coins   +{RaidManager.TutorialCrystals} crystals";

            var show = new RaidResultShow(result, title, subtitle, manager.ReturnToBase, reportBug);
            // what the raid did for the quests (Dustline.Quests) and the weapon: at most three
            if (!manager.TutorialRun)
            {
                string mastery = MasteryLine();
                List<string> quests = Quests.QuestRaidDirector.LastLines;
                List<string> givers = Quests.QuestRaidDirector.LastGivers;
                int shown = Mathf.Min(mastery != null ? 2 : 3, quests.Count);
                for (int i = 0; i < shown; i++)
                {
                    // whose quest it is: his face in front of the line
                    var row = UiKit.Div("result-quest-row");
                    row.style.flexDirection = FlexDirection.Row;
                    row.style.alignItems = Align.Center;
                    row.style.justifyContent = Justify.Center;
                    if (i < givers.Count && givers[i].Length > 0)
                        row.Add(Portraits.Round(givers[i], 52f));
                    var line = UiKit.Text(quests[i], "result-quests");
                    line.style.marginLeft = 12f;
                    line.style.flexShrink = 1f;
                    row.Add(line);
                    show.Middle.Add(row);
                }
                if (mastery != null)
                    show.Middle.Add(UiKit.Text($"<color=#8CD2FF>{mastery}</color>", "result-quests"));
            }
            foreach (string note in result.Notes)
                show.Middle.Add(UiKit.Text($"<color=#FFC45E>{note}</color>", "result-quests"));
            AchievementsView.AddNews(show.Middle);
            if (!manager.TutorialRun)
                AddNextGoal(show.FootLeft);
            safe.Add(show);
        }

        // How far the weapon that did most of the work is, null without a kill by a weapon.
        string MasteryLine()
        {
            WeaponDefinition best = null;
            foreach (KeyValuePair<WeaponDefinition, int> pair in manager.WeaponKills)
                if (best == null || pair.Value > manager.WeaponKills[best])
                    best = pair.Key;
            ItemDefinition item = Mastery.MasteryTracker.ItemOf(best);
            if (item == null)
                return null;
            int kills = Mastery.WeaponMastery.Kills(GameSession.Current, item);
            int level = Mastery.WeaponMastery.LevelFor(kills);
            return level == Mastery.WeaponMastery.MaxLevel
                ? $"{item.DisplayName}: mastered, {kills} kills"
                : $"{item.DisplayName} mastery {level + 1}: {kills} / {Mastery.WeaponMastery.NextAt(kills)} kills (+{manager.WeaponKills[best]})";
        }
    }
}
