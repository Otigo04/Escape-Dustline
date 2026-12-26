using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Searching containers in the raid: a "Search" button shows up near a container, tapping it starts the search (the player
    // crouches and rummages, a bar fills), then the lid opens and the container window shows what is inside, item by item.
    // Walking away, aiming or getting killed cancels a search. Created by RaidInventoryScreen, uses its UI layer.
    public class ContainerInteraction : MonoBehaviour
    {
        const float PromptRange = 1.7f;    // metres from the container's edge
        const float CancelRange = 2.6f;
        const float CloseRange = 3.4f;

        RaidInventoryScreen screen;
        RaidManager manager;
        PlayerInventory inventory;
        PlayerSkills skills;
        PlayerAvatar avatar;
        PlayerController controller;
        PlayerWeapon weapon;
        Health health;

        Button prompt;
        Label promptTitle, promptAction;
        VisualElement searchBox, searchFill;
        Label searchLabel;

        LootContainer nearest;
        LootContainer searching;
        float elapsed, duration, nextRustle;

        // SEARCH shows or runs: the doors wait (DoorInteraction)
        public DoorInteraction Doors { private get; set; }
        // a quest action runs: nothing else is offered (QuestInteraction)
        public QuestInteraction Quests { private get; set; }
        public bool Searching => searching != null;
        public bool Busy => searching != null || nearest != null || Quests != null && Quests.Working;

        // aiming, shooting or just hit: no button of the world shows (FightPause)
        readonly FightPause pause = new FightPause();
        public bool Fighting => pause.Active(Time.time);

        InventoryWindow window;
        LootContainer windowContainer;

        public void Init(RaidInventoryScreen owner, RaidManager raid)
        {
            screen = owner;
            manager = raid;
            inventory = raid.PlayerInventory;
            health = raid.Player;
            skills = GameSession.Current.Skills;
            avatar = health != null ? health.GetComponent<PlayerAvatar>() : null;
            controller = health != null ? health.GetComponent<PlayerController>() : null;
            weapon = health != null ? health.GetComponent<PlayerWeapon>() : null;
            if (weapon != null)
                weapon.Fired += OnFired;
            if (health != null)
                health.Damaged += OnDamaged;

            skills.SearchingLevelUp += OnLevelUp;
            Codex.CodexTracker.NewEntry += OnNewEntry;
            Mastery.MasteryTracker.LevelUp += OnMastery;
            BuildUi(owner.Safe);
        }

        void OnDestroy()
        {
            Codex.CodexTracker.NewEntry -= OnNewEntry;
            Mastery.MasteryTracker.LevelUp -= OnMastery;
            if (skills != null)
                skills.SearchingLevelUp -= OnLevelUp;
            if (weapon != null)
                weapon.Fired -= OnFired;
            if (health != null)
                health.Damaged -= OnDamaged;
        }

        void OnFired() => pause.Note(Time.time);

        // bullets only: the storm, gas and falls are no fight
        void OnDamaged(Health who, DamageInfo info)
        {
            if (info.Weapon != null && info.SourceTeam != health.Team)
                pause.Note(Time.time);
        }

        void BuildUi(VisualElement safe)
        {
            prompt = new Button(Interact) { name = "container-prompt" };
            prompt.AddToClassList("interact");
            prompt.AddToClassList("raid-interact");
            var icon = UiKit.Div("interact-icon");
            icon.pickingMode = PickingMode.Ignore;
            icon.style.backgroundImage = new StyleBackground(UiKit.UiIcon("act_search"));
            var text = UiKit.Div("interact-text");
            text.pickingMode = PickingMode.Ignore;
            promptTitle = UiKit.Text("", "interact-title");
            promptAction = UiKit.Text("Search", "interact-action");
            text.Add(promptTitle);
            text.Add(promptAction);
            prompt.Add(icon);
            prompt.Add(text);
            // under the right thumb, clear of every other control (RaidHudLayout)
            prompt.style.right = RaidHudLayout.PromptRight;
            prompt.style.bottom = RaidHudLayout.PromptBottom;
            prompt.style.width = RaidHudLayout.PromptWidth;
            prompt.style.height = RaidHudLayout.PromptHeight;
            safe.Add(prompt);

            searchBox = UiKit.Div("search-box");
            searchBox.pickingMode = PickingMode.Ignore;
            searchLabel = UiKit.Text("Searching...", "search-label");
            var track = UiKit.Div("bar-track", "tall");
            searchFill = UiKit.Div("bar-fill", "search-fill");
            track.Add(searchFill);
            searchBox.Add(searchLabel);
            searchBox.Add(track);
            searchBox.style.display = DisplayStyle.None;
            safe.Add(searchBox);
        }

        void Update()
        {
            if (screen == null || screen.Modal == null || manager == null || health == null)
                return;

            bool over = manager.Result != null || health.IsDead;
            if (over)
            {
                CancelSearch();
                // on the ground in co-op: the crate is free for the others
                if (windowContainer != null && manager.Result == null)
                {
                    if (screen.Modal.IsOpen)
                        screen.Modal.Close();
                    UpdateWindow();
                }
                ShowPrompt(false);
                return;
            }

            UpdateWindow();
            if (weapon != null && weapon.IsAiming)
                pause.Note(Time.time);

            if (searching != null)
            {
                UpdateSearch();
                return;
            }

            // the choice of a grenade or a bandage opens over the same place and goes first
            nearest = Fighting || Quests != null && Quests.Working || screen.WindowOpen || screen.Hud != null && screen.Hud.ChoiceOpen ? null : FindNearest();
            bool show = nearest != null;
            bool was = prompt.ClassListContains("visible");
            if (show)
            {
                promptTitle.text = nearest.Definition != null ? nearest.Definition.DisplayName : "Container";
                promptAction.text = nearest.IsOpened ? "Open" : "Search";
            }

            ShowPrompt(show);
            if (show && !was)
                UiKit.Bump(prompt);

            Keyboard keyboard = Keyboard.current;
            if (show && keyboard != null && keyboard.eKey.wasPressedThisFrame)
                Interact();
        }

        void ShowPrompt(bool show)
        {
            prompt.EnableInClassList("visible", show);
            if (screen.Hud != null)
                screen.Hud.PromptShown = show || Doors != null && Doors.Showing;
        }

        LootContainer FindNearest()
        {
            LootContainer best = null;
            float bestDistance = PromptRange;
            Vector3 position = health.transform.position;
            foreach (LootContainer c in LootContainer.Active)
            {
                if (c == null || !c.HasLootLeft)
                    continue;

                float d = c.DistanceFrom(position);
                if (d < bestDistance && c.ReachableFrom(position))
                {
                    bestDistance = d;
                    best = c;
                }
            }

            return best;
        }

        void Interact()
        {
            if (nearest == null || searching != null || screen.WindowOpen)
                return;

            LootContainer container = nearest;
            if (Coop.CoopRaid.Current != null)
                Coop.CoopRaid.Current.Ask(container, () => Use(container), screen.Toast);
            else
                Use(container);
        }

        void Use(LootContainer container)
        {
            if (container.IsOpened)
                OpenWindow(container);
            else
                StartSearch(container);
        }

        // ----- Search -----

        void StartSearch(LootContainer container)
        {
            searching = container;
            elapsed = 0f;
            duration = container.Definition.SearchTime(GameSession.Current.SearchTimeMultiplier);
            nextRustle = 0f;
            if (avatar != null && avatar.Visual != null)
                avatar.Visual.SetSearching(true);

            ShowPrompt(false);
            searchLabel.text = container.Definition.DisplayName;
            searchFill.style.width = Length.Percent(0f);
            searchBox.style.display = DisplayStyle.Flex;
        }

        void UpdateSearch()
        {
            // face the container
            Vector3 toContainer = searching.transform.position - health.transform.position;
            toContainer.y = 0f;
            if (toContainer.sqrMagnitude > 0.01f)
            {
                Quaternion want = Quaternion.LookRotation(toContainer, Vector3.up);
                health.transform.rotation = Quaternion.RotateTowards(health.transform.rotation, want, 540f * Time.deltaTime);
            }

            bool moved = controller != null && controller.MoveDirection.sqrMagnitude > 0.25f;
            bool aiming = weapon != null && weapon.IsAiming;
            if (moved || aiming || searching.DistanceFrom(health.transform.position) > CancelRange)
            {
                CancelSearch();
                return;
            }

            elapsed += Time.deltaTime;
            searchFill.style.width = Length.Percent(Mathf.Clamp01(elapsed / duration) * 100f);
            if (Time.time >= nextRustle)
            {
                nextRustle = Time.time + 0.45f;
                CombatFx.Rustle(searching.transform.position);
            }

            if (elapsed >= duration)
                FinishSearch();
        }

        void FinishSearch()
        {
            LootContainer container = searching;
            EndSearchVisuals();
            if (Coop.CoopRaid.Current != null)
                Coop.CoopRaid.Current.Open(container, GameSession.Current.Tree.ExtraItemChance, () => Opened(container));
            else
            {
                container.Open(null, GameSession.Current.Tree.ExtraItemChance);
                Opened(container);
            }
        }

        void Opened(LootContainer container)
        {
            PlayerStats stats = GameSession.Current.Stats;
            if (container.IsCorpse)
                stats.bodiesSearched++;
            else
                stats.containersSearched++;
            Pass.Progress.Emit("search");
            skills.AddSearchingXp(PlayerSkills.XpForOpening);
            OpenWindow(container);
        }

        void CancelSearch()
        {
            if (searching == null)
                return;

            LootContainer left = searching;
            EndSearchVisuals();
            Coop.CoopRaid.Current?.Done(left);
            screen.Toast("Search interrupted");
        }

        void EndSearchVisuals()
        {
            searching = null;
            searchBox.style.display = DisplayStyle.None;
            if (avatar != null && avatar.Visual != null)
                avatar.Visual.SetSearching(false);
        }

        // ----- Window -----

        void OpenWindow(LootContainer container)
        {
            if (container.Loot == null)
                return;

            windowContainer = container;
            container.Loot.Revealed += OnRevealed;
            string name = container.Definition != null ? container.Definition.DisplayName : "Container";
            InventoryWindow.FitRows(container.Loot.Grid, 3, InventoryWindow.OtherRowsMost);
            window = new InventoryWindow(name, inventory.Inventory, container.Loot.Grid, name)
            {
                Loot = container.Loot,
                Health = health,
                Gear = manager.Gear,
                Safe = manager.Safe,
                OtherGrows = true,
                MoveToOtherLabel = "Put in",
                MoveToMineLabel = "Take",
                Equip = entry => manager.EquipGear(entry, container.Loot.Grid),
                TakeOff = slot => manager.TakeOffGear(slot, container.Loot.Grid),
                Pauses = false,
            };
            screen.Modal.Open(window);
        }

        // Runs every frame: lets the items show up while the window is open and closes it when the player walks away.
        void UpdateWindow()
        {
            if (windowContainer == null)
                return;

            bool stillOpen = screen.Modal.IsOpen && screen.Modal.Current == window;
            bool tooFar = windowContainer.DistanceFrom(health.transform.position) > CloseRange;
            if (!stillOpen || tooFar)
            {
                windowContainer.Loot.Revealed -= OnRevealed;
                Coop.CoopRaid.Current?.Done(windowContainer);
                if (stillOpen)
                {
                    screen.Modal.Close();
                    screen.Toast("Too far away");
                }

                windowContainer = null;
                window = null;
                return;
            }

            float seconds = windowContainer.Definition.RevealTime(GameSession.Current.SearchTimeMultiplier);
            windowContainer.Loot.Tick(Time.deltaTime, seconds);
            window.Tick(seconds);
        }

        void OnRevealed(GridInventory.Entry entry)
        {
            if (windowContainer == null)
                return;

            Rarity rarity = entry.Item.Rarity;
            GameSession.Current.Stats.itemsLooted++;
            Codex.CodexTracker.Found(entry.Item);
            skills.AddSearchingXp(PlayerSkills.XpForFind(rarity));
            CombatFx.LootRevealed(windowContainer.transform.position + Vector3.up * 0.6f, RarityColors.Get(rarity), (int)rarity);
            Audio.Sfx.Found(rarity);
        }

        void OnNewEntry(string name) => screen.Toast($"New in the codex: {name}");

        void OnMastery(ItemDefinition weapon, int level)
        {
            screen.Toast($"{weapon.DisplayName} mastery {level}: {Mastery.WeaponMastery.RewardText(level)}!");
            CombatFx.Shake(0.05f);
        }

        void OnLevelUp(int level)
        {
            screen.Toast($"Searching level {level}! Faster search");
            CombatFx.Shake(0.05f);
        }
    }
}
