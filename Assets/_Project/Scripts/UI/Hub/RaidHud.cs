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
        readonly ExtractionZone[] zones;
        readonly List<RangedEnemy> bosses = new List<RangedEnemy>();
        float flashAlpha;
        float flashFade;

        // The hit flash: a red rim at the screen edges, the middle stays clear. How long it fades, in seconds.
        public const float FlashSeconds = 0.35f;
        static Texture2D edgeTexture;

        readonly VisualElement safe, controls, flash, bossBox, extractBox, ammoPanel, ammoFill, extractFill;
        readonly HealthDisplay healthDisplay;
        readonly SegmentBar bossBar;
        readonly Label bossName, ammoMag, ammoReserve, extractLabel;
        readonly VirtualJoystick moveStick, aimStick;
        readonly HudButton dodgeButton, grenadeButton, reloadButton, healButton;
        readonly PlayerHealer healer;
        readonly HudButton flashlightButton;
        readonly Dustline.Raid.PlayerFlashlight flashlight;
        readonly MinimapView minimap;
        readonly RaidClockView clockView;
        readonly QuestTracker questTracker;

        public PlayerHealer Healer => healer;

        // The reload button; the ammo read-out sits left of it.
        const float ReloadSize = 124f, ReloadRight = 180f, ReloadBottom = 382f;

        // The controls a tutorial can point at or hold back.
        public VisualElement HealButton => healButton;
        public VisualElement AimStick => aimStick.Ring;
        public bool HealHidden { get; set; }
        public bool Tutorial { get; set; }

        public RaidHud(VisualElement safeArea, RaidManager raid, System.Action<string> showToast)
        {
            safe = safeArea;
            manager = raid;
            toast = showToast;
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

            // top right next to the backpack; before the buttons, so they stay on top on very wide screens
            minimap = MinimapView.Create(controls, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, health.transform, zones);
            // the raid clock left of the minimap, its banners under the top edge (RaidEscalation)
            clockView = new RaidClockView(controls);
            // the tracked quests under the health bar (Dustline.Quests)
            questTracker = new QuestTracker(controls);

            dodgeButton = new HudButton(HudIcon.Dodge, 156f, new Color(0.36f, 0.78f, 1f), () => dodge?.RequestDodge());
            Place(dodgeButton, 380f, 24f);
            grenadeButton = new HudButton(HudIcon.Grenade, 136f, new Color(0.95f, 0.64f, 0.23f), () => weapon?.ThrowGrenade());
            Place(grenadeButton, 392f, 210f);
            reloadButton = new HudButton(HudIcon.Reload, ReloadSize, new Color(0.95f, 0.79f, 0.3f), () => weapon?.Reload());
            Place(reloadButton, ReloadRight, ReloadBottom);
            // above the reload button, under the backpack; the position is checked in the play test
            flashlightButton = new HudButton(HudIcon.Flashlight, 112f, new Color(1f, 0.92f, 0.6f), () => flashlight.Toggle());
            Place(flashlightButton, 190f, 524f);

            // next to the move stick: on the right it lay on top of the old ammo panel on every screen shape
            healButton = new HudButton(HudIcon.Heal, 124f, new Color(0.45f, 0.95f, 0.55f), Heal);
            healButton.style.left = 400f;
            healButton.style.bottom = 36f;
            controls.Add(healButton);

            // ammunition: a small read-out left of the reload button ("12 / 48" over a thin magazine bar), out of the way
            // of both sticks. Not a touch target (the reload button next to it is), so it never eats a touch of the aim zone.
            ammoPanel = UiKit.Div("hud-ammo");
            ammoPanel.pickingMode = PickingMode.Ignore;
            var count = UiKit.Div("hud-ammo-count");
            count.pickingMode = PickingMode.Ignore;
            ammoMag = UiKit.Text("", "hud-ammo-mag");
            ammoMag.pickingMode = PickingMode.Ignore;
            ammoReserve = UiKit.Text("", "hud-ammo-reserve");
            ammoReserve.pickingMode = PickingMode.Ignore;
            count.Add(ammoMag);
            count.Add(ammoReserve);
            ammoPanel.Add(count);
            var ammoTrack = UiKit.Div("hud-ammo-track");
            ammoTrack.pickingMode = PickingMode.Ignore;
            ammoFill = UiKit.Div("hud-ammo-fill");
            ammoFill.pickingMode = PickingMode.Ignore;
            ammoTrack.Add(ammoFill);
            ammoPanel.Add(ammoTrack);
            ammoPanel.style.right = ReloadRight + ReloadSize + 14f;
            ammoPanel.style.bottom = ReloadBottom + ReloadSize * 0.5f - 30f;
            controls.Add(ammoPanel);

            extractBox = UiKit.Div("hud-extract");
            extractBox.pickingMode = PickingMode.Ignore;
            extractLabel = UiKit.Text("", "search-label");
            var track = UiKit.Div("bar-track", "tall");
            extractFill = UiKit.Div("bar-fill", "search-fill");
            track.Add(extractFill);
            extractBox.Add(extractLabel);
            extractBox.Add(track);
            controls.Add(extractBox);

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
                case PlayerHealer.StartResult.NothingToUse: toast("No bandages or medkits left"); break;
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

        public void Tick(bool windowOpen)
        {
            healthDisplay.Tick(Time.unscaledDeltaTime);
            bossBar.Tick(Time.unscaledDeltaTime);
            if (flashAlpha > 0f)
            {
                // own value: resolvedStyle reads 1 before the first style pass, which painted the screen red at raid start;
                // real time, so a hit stop does not hold the red
                flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * flashFade);
                flash.style.opacity = flashAlpha;
            }

            if (windowOpen)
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
            healButton.SetCount(healer.Count);
            healButton.SetCooldown(healer.IsHealing ? 1f - healer.Progress : 0f);
            healButton.style.display = HealHidden ? DisplayStyle.None : DisplayStyle.Flex;

            UpdateAmmo();
            UpdateBoss();
            UpdateExtraction();
            dodgeButton.style.display = Tutorial ? DisplayStyle.None : DisplayStyle.Flex;
            if (Tutorial)
            {
                grenadeButton.style.display = DisplayStyle.None;
                flashlightButton.style.display = DisplayStyle.None;
            }

            if (minimap != null)
            {
                minimap.SetVisible(!Tutorial);
                if (!Tutorial)
                    minimap.Tick();
            }

            clockView.Tick(!Tutorial && manager.State == RaidState.Running);
            questTracker.Tick(!Tutorial && manager.State == RaidState.Running);

            if (dodge != null)
                dodgeButton.SetCooldown(dodge.CooldownRemaining / Mathf.Max(0.1f, dodge.Cooldown));
        }

        void UpdateAmmo()
        {
            WeaponDefinition w = weapon != null ? weapon.Weapon : null;
            bool uses = weapon != null && weapon.UsesAmmo;
            ammoPanel.style.display = uses ? DisplayStyle.Flex : DisplayStyle.None;
            reloadButton.style.display = uses ? DisplayStyle.Flex : DisplayStyle.None;
            if (weapon != null)
                grenadeButton.SetCount(weapon.GrenadeCount);
            if (!uses)
                return;

            int reserve = weapon.Reserve;
            int size = Mathf.Max(1, w.MagazineSize);
            bool reloading = weapon.IsReloading;
            bool empty = weapon.Magazine == 0 && reserve == 0;
            ammoMag.text = reloading ? "RELOAD" : empty ? "NO AMMO" : weapon.Magazine.ToString();
            ammoReserve.text = reloading || empty ? "" : "/" + reserve;
            ammoPanel.EnableInClassList("reloading", reloading);
            ammoPanel.EnableInClassList("empty", empty);
            // a quarter of the magazine left (or none): the number turns red, time to reload
            ammoPanel.EnableInClassList("low", !reloading && !empty && weapon.Magazine <= Mathf.Max(1, size / 4));
            float fill = reloading ? weapon.ReloadProgress : weapon.Magazine / (float)size;
            ammoFill.style.width = Length.Percent(Mathf.Clamp01(fill) * 100f);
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
            float strength = FlashStrength(info.Amount * source.DamageTakenMultiplier, source.Max);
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

            var panel = UiKit.Div("result");
            bool tutorialDone = extracted && manager.TutorialRun;
            var title = UiKit.Text(tutorialDone ? "TUTORIAL COMPLETE" : extracted ? "EXTRACTED" : "YOU DIED", "result-title");
            title.style.color = extracted ? new Color(0.4f, 0.9f, 0.5f) : new Color(0.95f, 0.3f, 0.3f);
            panel.Add(title);

            string subtitle = extracted ? "Loot secured in storage, supplies stay packed" : "Everything in your backpack is lost";
            if (result.ItemsNotStored > 0)
            {
                int packed = result.ItemsNotStored - result.ItemsLost;
                subtitle += $"\nStorage full: {(packed > 0 ? $"{packed} stay in your backpack" : "")}" +
                            $"{(packed > 0 && result.ItemsLost > 0 ? ", " : "")}{(result.ItemsLost > 0 ? $"{result.ItemsLost} left behind" : "")}";
            }
            if (result.XpEarned > 0)
                subtitle += $"\n+{result.XpEarned} XP   |   {result.Kills} {(result.Kills == 1 ? "kill" : "kills")}";
            if (tutorialDone)
                subtitle = $"LEVEL UP!  You are level {GameSession.Current.Profile.Level}  |  +1 skill point\n" +
                           $"+{RaidManager.TutorialCoins} coins   +{RaidManager.TutorialCrystals} crystals";
            panel.Add(UiKit.Text(subtitle, "result-sub"));
            // what the raid did for the quests (Dustline.Quests), at most three lines so the result keeps its size
            List<string> questLines = Quests.QuestRaidDirector.LastLines;
            if (!manager.TutorialRun && questLines.Count > 0)
            {
                var quest = UiKit.Text(string.Join("\n", questLines.GetRange(0, Mathf.Min(3, questLines.Count))), "result-sub");
                quest.style.color = new Color(1f, 0.84f, 0.47f);
                quest.style.fontSize = 26f;
                panel.Add(quest);
            }
            if (!manager.TutorialRun)
                AddNextGoal(panel);

            var items = UiKit.Div("result-items");
            foreach (ItemStack stack in StorageWindow.Group(new List<ItemStack>(result.Items)))
            {
                var tile = UiKit.Div("result-item");
                Color rarity = RarityColors.Get(stack.Item.Rarity);
                tile.style.borderTopColor = tile.style.borderBottomColor = tile.style.borderLeftColor = tile.style.borderRightColor = rarity;
                tile.Add(UiKit.ItemIcon(stack.Item, "result-item-icon"));
                if (stack.Count > 1)
                    tile.Add(UiKit.Text(stack.Count.ToString(), "result-item-count"));
                if (!extracted)
                    tile.style.opacity = 0.55f;
                items.Add(tile);
            }

            panel.Add(items);
            panel.Add(UiKit.Btn("Continue", manager.ReturnToBase, "btn-primary", "btn-big"));
            safe.Add(panel);
            UiKit.PopChildren(items);
        }
    }
}
