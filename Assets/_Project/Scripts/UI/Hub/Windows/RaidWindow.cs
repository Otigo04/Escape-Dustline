using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The way out to the raids: a painted map of the whole region (Resources/UI/world_map, made by
    // tools/blender/make_world_map.py) with a signpost at every place. Tapping one shows it in the side panel: what waits
    // there, a last look at the loadout, day or night, deploy. Style in Resources/UI/WorldMap.uss.
    public class RaidWindow : HubWindow
    {
        const int StorageWarning = 12;
        const float MapAspect = WorldMapLayout.MapAspect;

        // the last pick of this session
        static string lastPick;

        RaidMap selected;
        // starts from the last pick of this session
        RaidTime time = RaidTimeChoice.Current;

        VisualElement root, map, panel, camp;
        Vector2 size;
        readonly Dictionary<string, Button> pins = new Dictionary<string, Button>();

        public override string Title => "Raid";
        public override bool FullScreen => true;

        // nobody stands here without any weapon that works (GameState.LendWeapon)
        public override void OnOpen()
        {
            ItemDefinition lent = Ctx.State.LendWeapon(Ctx.Items);
            if (lent != null)
                Ctx.Toast($"The camp lends you a {lent.DisplayName}");
        }

        public override void Build(VisualElement body)
        {
            var style = Resources.Load<StyleSheet>("UI/WorldMap");
            if (style != null && !body.styleSheets.Contains(style))
                body.styleSheets.Add(style);

            if (selected == null)
            {
                RaidMap last = System.Array.Find(RaidMaps.All, m => m.Id == lastPick);
                selected = last != null && RaidMapAccess.Of(Ctx.State, last).Open ? last : RaidMapAccess.Best(Ctx.State);
            }

            root = UiKit.Div("rs-root", "wm-root");
            PageFit.Fill(body, root, 0f, 110f);

            map = UiKit.Div("wm-map");
            var picture = Resources.Load<Texture2D>("UI/world_map");
            if (picture != null)
                root.style.backgroundImage = map.style.backgroundImage = new StyleBackground(picture);
            map.Add(Routes());
            map.Add(camp = Camp());
            pins.Clear();
            foreach (RaidMap place in RaidMaps.All)
                map.Add(Pin(place));
            root.Add(map);
            root.Add(Heading());

            panel = UiKit.Div("wm-panel");
            root.Add(panel);
            body.Add(root);

            root.RegisterCallback<GeometryChangedEvent>(e => Fit(e.newRect.size));
            // a rebuild starts with the size it had, so nothing jumps
            Fit(size);
            Select(selected);
        }

        void Fit(Vector2 room)
        {
            if (float.IsNaN(room.x) || float.IsNaN(room.y) || room.x <= 0f || room.y <= 0f)
                return;
            size = room;
            WorldMapLayout.Sizes fit = WorldMapLayout.Fit(room);
            map.style.width = fit.MapWidth;
            map.style.height = fit.MapHeight;
            var scale = new Scale(new Vector2(fit.Sign, fit.Sign));
            foreach (Button pin in pins.Values)
                pin.style.scale = scale;
            camp.style.scale = scale;
            panel.EnableInClassList("tight", RaidPanelLayout.Tight(room.y));
            panel.style.width = panelWidth = fit.Panel;
            // the title takes its letters from the width
            if (title != null)
                title.style.fontSize = TitleSize(selected);
        }

        float panelWidth = WorldMapLayout.PanelMin;
        Label title;

        // clear of the close button in the corner
        float TitleSize(RaidMap place) => WorldMapLayout.TitleSize(place.Name.Length, panelWidth - 140f, RaidPanelLayout.Tight(size.y) ? 54f : 62f);

        VisualElement Heading()
        {
            var head = UiKit.Div("wm-heading");
            head.pickingMode = PickingMode.Ignore;
            head.Add(UiKit.Text(RaidMaps.Region.ToUpperInvariant(), "wm-region"));
            int open = 0;
            foreach (RaidMap place in RaidMaps.All)
                if (RaidMapAccess.Of(Ctx.State, place).Open)
                    open++;
            head.Add(UiKit.Text($"Level {Ctx.State.Profile.Level}   |   {open} of {RaidMaps.All.Length} maps open", "wm-region-sub"));
            return head;
        }

        // ----- the map -----

        static void PlaceAt(VisualElement e, Vector2 pin)
        {
            e.style.left = Length.Percent(pin.x * 100f);
            e.style.top = Length.Percent(pin.y * 100f);
        }

        static VisualElement Camp()
        {
            var camp = UiKit.Div("wm-camp");
            camp.pickingMode = PickingMode.Ignore;
            PlaceAt(camp, RaidMaps.CampPin);
            camp.Add(UiKit.Icon(UiKit.UiIcon("deco_campfire"), "wm-camp-icon"));
            camp.Add(UiKit.Text("Your camp", "wm-camp-name"));
            return camp;
        }

        Button Pin(RaidMap place)
        {
            RaidMapStatus status = RaidMapAccess.Of(Ctx.State, place);
            var pin = new Button(() => Select(place)) { name = "map-" + place.Id };
            pin.AddToClassList("wm-pin");
            pin.AddToClassList("wm-" + place.Difficulty.Css());
            pin.EnableInClassList("locked", !status.Open && place.Available);
            pin.EnableInClassList("soon", !place.Available);
            PlaceAt(pin, place.Pin);

            // the name over the whole width, below it a strip in the colour of the difficulty
            var sign = UiKit.Div("wm-sign");
            sign.pickingMode = PickingMode.Ignore;
            sign.Add(UiKit.Text(place.Short, "wm-name"));
            var badge = UiKit.Div("wm-badge");
            badge.pickingMode = PickingMode.Ignore;
            badge.Add(UiKit.Icon(UiKit.UiIcon(status.Open ? "raid_skull" : place.Available ? "ui_lock" : "ui_build_time"), "wm-badge-icon"));
            badge.Add(UiKit.Text(status.Open ? place.Difficulty.Label() : status.Short, "wm-state"));
            sign.Add(badge);
            pin.Add(sign);

            var pole = UiKit.Div("wm-pole");
            pole.pickingMode = PickingMode.Ignore;
            pin.Add(pole);
            pins[place.Id] = pin;
            return pin;
        }

        // Dashed lines from the camp to the maps in the order they unlock: bright as far as the player has come.
        VisualElement Routes()
        {
            var routes = UiKit.Div("wm-routes");
            routes.pickingMode = PickingMode.Ignore;
            routes.generateVisualContent += context =>
            {
                Rect area = routes.contentRect;
                if (area.width <= 0f || area.height <= 0f)
                    return;
                Vector2 from = Vector2.Scale(RaidMaps.CampPin, area.size);
                foreach (RaidMap place in RaidMaps.All)
                {
                    Vector2 to = Vector2.Scale(place.Pin, area.size);
                    bool open = RaidMapAccess.Of(Ctx.State, place).Open;
                    Dashes(context.painter2D, from, to, 9f, new Color(0.12f, 0.09f, 0.07f, 0.75f));
                    Dashes(context.painter2D, from, to, 5f, open ? new Color(1f, 0.85f, 0.45f) : new Color(0.86f, 0.80f, 0.70f, 0.75f));
                    from = to;
                }
            };
            return routes;
        }

        static void Dashes(Painter2D painter, Vector2 from, Vector2 to, float width, Color color)
        {
            const float on = 14f, off = 12f;
            float length = Vector2.Distance(from, to);
            Vector2 step = length > 0f ? (to - from) / length : Vector2.zero;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Round;
            painter.strokeColor = color;
            painter.BeginPath();
            for (float at = 0f; at < length; at += on + off)
            {
                painter.MoveTo(from + step * at);
                painter.LineTo(from + step * Mathf.Min(length, at + on));
            }
            painter.Stroke();
        }

        // ----- the side panel -----

        // Only the panel is built anew, so the map stands still.
        void Select(RaidMap place)
        {
            selected = place;
            foreach (KeyValuePair<string, Button> pair in pins)
                pair.Value.EnableInClassList("selected", pair.Key == place.Id);

            panel.Clear();
            RaidMapStatus status = RaidMapAccess.Of(Ctx.State, place);
            panel.Add(Banner(place));

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("wm-scroll");
            // it ends after a whole line (KeepLinesWhole)
            scroll.AddToClassList(ScrollLook.NoFadeClass);
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(scroll);
            if (!status.Open)
                scroll.Add(LockNote(status));
            else
                foreach (string warning in Warnings())
                    scroll.Add(UiKit.Text(warning, "row-warn", "wm-warn"));
            scroll.Add(UiKit.Text(place.Description, "rs-desc", "wm-desc"));
            scroll.Add(Fact("Enemies", place.Enemies));
            scroll.Add(Fact("Boss", place.Boss));
            var text = UiKit.Div("wm-text");
            text.Add(scroll);
            KeepLinesWhole(text, scroll);
            panel.Add(text);

            // gear and day or night always stand there whole, only the text above gives way
            if (status.Open)
            {
                panel.Add(Loadout());
                panel.Add(TimeChoice());
            }

            var actions = UiKit.Div("wm-actions");
            if (status.Open)
            {
                var pick = UiKit.Btn("Pack backpack", () => Ctx.Host.Open(InventoryWindow.Loadout(Ctx)), "btn-small", "wm-pack");
                pick.name = "pack-backpack";
                actions.Add(pick);
            }

            var go = UiKit.Btn(status.Open ? "Deploy" : status.Short, () => Deploy(place), "btn-primary", "btn-big", "wm-deploy");
            go.name = "deploy";
            go.SetEnabled(RaidDeploy.Allowed(Ctx.State, place));
            actions.Add(go);
            panel.Add(actions);
        }

        // Ends the text after a whole line, however much room the screen leaves for it.
        static void KeepLinesWhole(VisualElement room, ScrollView scroll)
        {
            var breaks = new List<float>();
            void Fit()
            {
                float height = room.layout.height;
                if (!(height > 0f) || !(scroll.contentContainer.layout.height > 0f))
                    return;
                breaks.Clear();
                foreach (VisualElement part in scroll.Children())
                    AddBreaks(part, breaks);
                height = RaidPanelLayout.Snap(height, breaks);
                if (Mathf.Abs(height - scroll.resolvedStyle.height) > 0.5f)
                    scroll.style.height = height;
            }
            room.RegisterCallback<GeometryChangedEvent>(e => Fit());
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(e => Fit());
        }

        // The lower edges of the lines of a text, or of a whole row.
        static void AddBreaks(VisualElement part, List<float> breaks)
        {
            if (part is Label label && !string.IsNullOrEmpty(label.text))
            {
                float line = label.MeasureTextSize("X", 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).y;
                float top = part.layout.y + part.resolvedStyle.paddingTop;
                int lines = line > 0f ? Mathf.RoundToInt(part.contentRect.height / line) : 1;
                for (int i = 1; i < lines; i++)
                    breaks.Add(top + part.contentRect.height * i / lines);
            }
            breaks.Add(part.layout.yMax);
        }

        void Deploy(RaidMap place)
        {
            if (RaidDeploy.Start(Ctx.State, place, time))
                lastPick = place.Id;
            else
                Ctx.Host.Rebuild();
        }

        // The picture of the map with its name; a map that is not built yet shows its place on the world map, enlarged.
        VisualElement Banner(RaidMap place)
        {
            const float width = WorldMapLayout.PanelMax, height = 148f, zoom = 2600f;
            var banner = UiKit.Div("wm-banner");
            Texture2D art = Resources.Load<Texture2D>("UI/map_" + place.Id);
            if (art != null)
                banner.style.backgroundImage = new StyleBackground(art);
            else if ((art = Resources.Load<Texture2D>("UI/world_map")) != null)
            {
                banner.style.backgroundImage = new StyleBackground(art);
                banner.style.backgroundSize = new BackgroundSize(zoom, zoom / MapAspect);
                float x = Mathf.Clamp(place.Pin.x * zoom - width * 0.5f, 0f, zoom - width);
                float y = Mathf.Clamp(place.Pin.y * zoom / MapAspect - height * 0.45f, 0f, zoom / MapAspect - height);
                banner.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left, -x);
                banner.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top, -y);
            }

            banner.Add(UiKit.Div("wm-banner-shade"));
            title = UiKit.Text(place.Name, "wm-title");
            title.style.fontSize = TitleSize(place);
            banner.Add(title);
            var line = UiKit.Div("wm-banner-line");
            line.Add(UiKit.Text(place.Difficulty.Label().ToUpperInvariant(), "rs-diff", "rs-diff-" + place.Difficulty.Css()));
            line.Add(UiKit.Text(place.Tagline, "wm-tagline"));
            banner.Add(line);
            return banner;
        }

        static VisualElement LockNote(RaidMapStatus status)
        {
            var note = UiKit.Div("wm-lock");
            note.Add(UiKit.Icon(UiKit.UiIcon(status.Lock == RaidMapLock.ComingSoon ? "ui_build_time" : "ui_lock"), "wm-lock-icon"));
            note.Add(UiKit.Text(status.Text, "wm-lock-text"));
            return note;
        }

        // Day or night for the raid that is about to start.
        VisualElement TimeChoice()
        {
            var row = UiKit.Div("wm-time");
            var hint = UiKit.Text(StartsAt(time), "wm-time-hint");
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
            ? $"{RaidTimeChoice.StartHourOf(option):00}:00, tougher enemies, +25% loot and XP"
            : $"Starts {RaidTimeChoice.StartHourOf(option):00}:00";

        static VisualElement Fact(string label, string value)
        {
            var row = UiKit.Div("rs-fact");
            row.Add(UiKit.Text(label.ToUpperInvariant(), "rs-fact-label"));
            row.Add(UiKit.Text(value, "rs-fact-value"));
            return row;
        }

        // What you take along.
        VisualElement Loadout()
        {
            var equipment = Ctx.State.Equipment;
            var box = UiKit.Div("rs-loadout");
            var slots = UiKit.Div("rs-slots");
            foreach (EquipSlot slot in new[] { EquipSlot.Weapon, EquipSlot.Optic, EquipSlot.Muzzle, EquipSlot.Head, EquipSlot.Body, EquipSlot.Feet, EquipSlot.Backpack })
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
                : $"Armor {Mathf.RoundToInt(equipment.DamageReduction * 100f)}%  |  {rounds} rounds  |  {grenades} {(grenades == 1 ? "grenade" : "grenades")}  |  {meds} {(meds == 1 ? "med" : "meds")}  |  backpack {pack.UsedCells}/{pack.Capacity}";
            box.Add(UiKit.Text(summary, weapon == null || rounds == 0 ? "row-warn" : "rs-summary"));
            box.Add(UiKit.Text(Dustline.Profile.GearLoss.Hint(Ctx.State.Profile.Level), "rs-risk"));
            return box;
        }

        // What is wrong with the loadout, above the description so it is seen without scrolling.
        List<string> Warnings()
        {
            var lines = new List<string>();
            var weapon = Ctx.State.Equipment.Weapon;
            if (weapon != null && weapon.AmmoType != AmmoType.None && Ctx.State.Backpack.CountAmmo(weapon.AmmoType) == 0)
                lines.Add("No rounds packed for this weapon.");

            // loot that finds no room at the end is only kept as far as the backpack goes
            GridInventory storage = Ctx.State.Storage;
            int free = storage.Capacity - storage.UsedCells;
            if (free <= StorageWarning)
                lines.Add(free <= 0 ? "Storage is full! Sell something at a trader first." : $"Storage almost full: {free} cells left.");

            List<string> worn = Dustline.Profile.GearWear.Warnings(Ctx.State.Equipment);
            if (worn.Count > 2)
                lines.Add($"{worn.Count} pieces of your gear are worn out - repair at the Forge");
            else
                lines.AddRange(worn);
            return lines;
        }
    }
}
