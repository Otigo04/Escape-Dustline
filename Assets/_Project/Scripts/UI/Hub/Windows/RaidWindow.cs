using Dustline.Combat;
using Dustline.Core;
using Dustline.Loot;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The way out to the raids: pick the map, take a last look at the loadout, deploy. Full screen over a painted backdrop
    // (Resources/UI/bg_raid_select if it exists, else the loading picture) and a card per map.
    public class RaidWindow : HubWindow
    {
        const int StorageWarning = 12;

        RaidMap selected = RaidMaps.All[0];
        // starts from the last pick of this session
        RaidTime time = RaidTimeChoice.Current;

        public override string Title => "Raid";
        public override bool FullScreen => true;

        public override void Build(VisualElement body)
        {
            var root = UiKit.Div("rs-root");
            var background = UiKit.Div("rs-bg");
            Texture2D picture = Resources.Load<Texture2D>("UI/bg_raid_select") ?? Resources.Load<Texture2D>("UI/splash");
            if (picture != null)
                background.style.backgroundImage = new StyleBackground(picture);
            background.pickingMode = PickingMode.Ignore;
            root.Add(background);
            var shade = UiKit.Div("rs-shade");
            shade.pickingMode = PickingMode.Ignore;
            root.Add(shade);

            var content = UiKit.Div("rs-content");
            content.Add(UiKit.Text("SELECT RAID", "rs-heading"));

            var columns = UiKit.Div("rs-columns");
            columns.Add(MapList());
            columns.Add(Detail());
            content.Add(columns);
            root.Add(content);
            body.Add(root);
        }

        VisualElement MapList()
        {
            var list = UiKit.Div("rs-list");
            foreach (RaidMap map in RaidMaps.All)
            {
                RaidMap value = map;
                var card = new Button(() => { selected = value; Ctx.Host.Rebuild(); }) { name = "map-" + map.Id };
                card.AddToClassList("rs-card");
                card.EnableInClassList("selected", map == selected);
                card.EnableInClassList("locked", !map.Available);

                var thumb = UiKit.Div("rs-thumb");
                Texture2D art = Resources.Load<Texture2D>("UI/map_" + map.Id) ?? Resources.Load<Texture2D>("UI/splash");
                if (art != null)
                    thumb.style.backgroundImage = new StyleBackground(art);
                thumb.pickingMode = PickingMode.Ignore;
                card.Add(thumb);

                var text = UiKit.Div("rs-card-text");
                text.pickingMode = PickingMode.Ignore;
                text.Add(UiKit.Text(map.Name, "rs-name"));
                text.Add(UiKit.Text(map.Available ? map.Tagline : map.UnlockText, "rs-tag"));
                card.Add(text);
                card.Add(Difficulty(map));
                list.Add(card);
            }

            return list;
        }

        static VisualElement Difficulty(RaidMap map)
        {
            var chip = UiKit.Text(map.Difficulty.ToString().ToUpperInvariant(), "rs-diff", "rs-diff-" + map.Difficulty.ToString().ToLowerInvariant());
            chip.pickingMode = PickingMode.Ignore;
            return chip;
        }

        VisualElement Detail()
        {
            var detail = UiKit.Div("rs-detail");
            RaidMap map = selected;

            var head = UiKit.Div("rs-detail-head");
            head.Add(UiKit.Text(map.Name, "rs-title"));
            head.Add(Difficulty(map));
            detail.Add(head);
            detail.Add(UiKit.Text(map.Description, "rs-desc"));

            var facts = UiKit.Div("rs-facts");
            facts.Add(Fact("Enemies", map.Enemies));
            facts.Add(Fact("Boss", map.Boss));
            facts.Add(Fact("Loot", map.Loot));
            detail.Add(facts);

            detail.Add(Loadout());

            detail.Add(TimeChoice());

            var equipment = Ctx.State.Equipment;
            bool armed = equipment.Weapon != null;
            var go = UiKit.Btn(map.Available ? "Deploy" : "Coming soon", () =>
            {
                RaidTimeChoice.Current = time;
                LoadingScreen.Load(map.Scene);
            }, "btn-primary", "btn-big");
            go.name = "deploy";
            go.SetEnabled(armed && map.Available);
            detail.Add(go);
            return detail;
        }

        // Day or night for the raid that is about to start.
        VisualElement TimeChoice()
        {
            var row = UiKit.Div("rs-time");
            row.Add(UiKit.Text("TIME", "rs-fact-label"));

            var hint = UiKit.Text(StartsAt(time), "rs-fact-value");
            var group = UiKit.Div("segments");
            RaidTime[] options = { RaidTime.Day, RaidTime.Night };
            var buttons = new Button[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                RaidTime option = options[i];
                int index = i;
                buttons[i] = UiKit.Btn(option.ToString(), () =>
                {
                    time = option;
                    for (int k = 0; k < buttons.Length; k++)
                        buttons[k].EnableInClassList("selected", k == index);
                    hint.text = StartsAt(option);
                }, "segment");
                buttons[i].EnableInClassList("selected", option == time);
                group.Add(buttons[i]);
            }

            row.Add(group);
            row.Add(hint);
            return row;
        }

        // the night is the hard way in (NightRaid): say what it pays
        static string StartsAt(RaidTime option) => option == RaidTime.Night
            ? $"{RaidTimeChoice.StartHourOf(option):00}:00, more enemies, +25% loot and XP"
            : $"Starts {RaidTimeChoice.StartHourOf(option):00}:00";

        static VisualElement Fact(string label, string value)
        {
            var row = UiKit.Div("rs-fact");
            row.Add(UiKit.Text(label.ToUpperInvariant(), "rs-fact-label"));
            row.Add(UiKit.Text(value, "rs-fact-value"));
            return row;
        }

        // What you take along, and what is wrong with it.
        VisualElement Loadout()
        {
            var equipment = Ctx.State.Equipment;
            var box = UiKit.Div("rs-loadout");
            var slots = UiKit.Div("rs-slots");
            foreach (EquipSlot slot in new[] { EquipSlot.Weapon, EquipSlot.Head, EquipSlot.Body, EquipSlot.Feet, EquipSlot.Backpack })
            {
                ItemDefinition item = equipment.Get(slot);
                var cell = UiKit.Div("inv-slot", "gear", "rs-slot");
                if (item == null)
                {
                    cell.AddToClassList("empty");
                    Sprite outline = UiKit.UiIcon(StorageWindow.SlotIconName(slot));
                    if (outline != null)
                        cell.Add(UiKit.Icon(outline, "inv-icon", "outline"));
                }
                else
                {
                    UiKit.Frame(cell, item.Rarity);
                    cell.Add(UiKit.ItemIcon(item, "inv-icon"));
                }

                slots.Add(cell);
            }

            box.Add(slots);

            var weapon = equipment.Weapon;
            GridInventory pack = Ctx.State.Backpack;
            int rounds = weapon != null ? pack.CountAmmo(weapon.AmmoType) : 0;
            int grenades = 0, meds = 0;
            foreach (GridInventory.Entry e in pack.Entries)
            {
                if (e.Item.Grenade != null)
                    grenades += e.Count;
                if (e.Item.HealAmount > 0)
                    meds += e.Count;
            }

            string summary = weapon == null
                ? "No weapon equipped. Open the storage and put one on first."
                : $"Armor {Mathf.RoundToInt(equipment.DamageReduction * 100f)}%   |   {rounds} rounds   |   {grenades} {(grenades == 1 ? "grenade" : "grenades")}   |   {meds} {(meds == 1 ? "med" : "meds")}   |   backpack {pack.UsedCells}/{pack.Capacity}";
            box.Add(UiKit.Text(summary, weapon == null || rounds == 0 ? "row-warn" : "rs-summary"));
            if (weapon != null && rounds == 0 && weapon.AmmoType != AmmoType.None)
                box.Add(UiKit.Text("No rounds packed for this weapon.", "row-warn"));

            foreach (string line in Dustline.Profile.GearWear.Warnings(equipment))
                box.Add(UiKit.Text(line, "row-warn"));

            // loot that finds no room at the end is only kept as far as the backpack goes
            GridInventory storage = Ctx.State.Storage;
            int free = storage.Capacity - storage.UsedCells;
            if (free <= StorageWarning)
                box.Add(UiKit.Text(free <= 0
                    ? "Storage is full! Loot has to stay in your backpack or is left behind. Sell something at a trader first."
                    : $"Storage almost full: {free} cells left. Sell loot at a trader before you go.", "row-warn"));

            var pick = UiKit.Btn("Pack backpack", () => Ctx.Host.Open(InventoryWindow.Loadout(Ctx)), "btn-accent", "btn-small");
            pick.name = "pack-backpack";
            box.Add(pick);
            return box;
        }
    }
}
