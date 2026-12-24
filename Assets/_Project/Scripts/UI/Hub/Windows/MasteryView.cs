using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Mastery;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The weapons page of the Character screen: every weapon with its mastery level on the left, on the right the chosen
    // one in 3D, its progress and its skins. A locked skin can be tried on, but not worn. Styled in
    // Resources/UI/Mastery.uss.
    public sealed class MasteryView
    {
        ItemDefinition selected;
        // a locked skin the player is looking at
        WeaponSkin tried;
        WeaponPreview preview;
        IVisualElementScheduledItem ticker;

        public void Dispose()
        {
            ticker?.Pause();
            ticker = null;
            preview?.Dispose();
            preview = null;
            tried = null;
        }

        public void Build(VisualElement body, HubContext ctx)
        {
            var style = Resources.Load<StyleSheet>("UI/Mastery");
            if (style != null && !body.styleSheets.Contains(style))
                body.styleSheets.Add(style);

            GameState state = ctx.State;
            List<ItemDefinition> weapons = Weapons(state);
            if (weapons.Count == 0)
                return;
            if (selected == null)
                selected = state.Equipment.WeaponItem != null ? state.Equipment.WeaponItem : weapons[0];

            var root = UiKit.Div("mastery");
            PageFit.Fill(body, root, 96f, 150f);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            DragScroll.Keep(scroll, "mastery-weapons");
            scroll.AddToClassList("mastery-scroll");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(scroll);
            var grid = UiKit.Div("mastery-grid");
            foreach (ItemDefinition weapon in weapons)
                grid.Add(Tile(ctx, weapon));
            scroll.Add(grid);
            root.Add(scroll);

            root.Add(Detail(ctx));
            body.Add(root);
        }

        // The most used first, the rest in the order of the catalog.
        static List<ItemDefinition> Weapons(GameState state)
        {
            var list = new List<ItemDefinition>();
            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            if (items == null)
                return list;
            foreach (ItemDefinition item in items.Items)
            {
                if (item == null || item.Weapon == null)
                    continue;
                int kills = WeaponMastery.Kills(state, item);
                int at = list.FindIndex(other => WeaponMastery.Kills(state, other) < kills);
                list.Insert(at < 0 ? list.Count : at, item);
            }
            return list;
        }

        VisualElement Tile(HubContext ctx, ItemDefinition weapon)
        {
            int level = WeaponMastery.Level(ctx.State, weapon);
            var tile = UiKit.Btn("", () => { selected = weapon; tried = null; ctx.Host.Rebuild(); }, "plain", "mastery-tile");
            tile.name = "mastery-" + weapon.Id;
            tile.EnableInClassList("selected", weapon == selected);
            tile.Add(UiKit.ItemIcon(weapon, "mastery-icon"));
            tile.Add(UiKit.Text(weapon.DisplayName, "mastery-tile-name"));
            tile.Add(Pips(level));
            return tile;
        }

        static VisualElement Pips(int level)
        {
            var pips = UiKit.Div("mastery-pips");
            for (int i = 1; i <= WeaponMastery.MaxLevel; i++)
            {
                var pip = UiKit.Div("mastery-pip");
                pip.EnableInClassList("on", i <= level);
                pip.EnableInClassList("max", level == WeaponMastery.MaxLevel);
                pips.Add(pip);
            }
            return pips;
        }

        VisualElement Detail(HubContext ctx)
        {
            GameState state = ctx.State;
            int kills = WeaponMastery.Kills(state, selected);
            int level = WeaponMastery.LevelFor(kills);
            WeaponSkin worn = WeaponMastery.SkinOf(state, selected);
            WeaponSkin shown = tried ?? worn;

            var detail = UiKit.Div("mastery-detail");
            detail.Add(Stage(shown));

            var head = UiKit.Div("mastery-head");
            head.Add(UiKit.Text(selected.DisplayName, "mastery-name"));
            head.Add(UiKit.Text(level == WeaponMastery.MaxLevel ? "Mastered" : $"Mastery {level} / {WeaponMastery.MaxLevel}", "mastery-level"));
            detail.Add(head);

            var track = UiKit.Div("bar-track", "mastery-track");
            var fill = UiKit.Div("bar-fill", "xp");
            fill.style.width = Length.Percent(100f * WeaponMastery.Progress(kills));
            track.Add(fill);
            detail.Add(track);
            detail.Add(UiKit.Text(level == WeaponMastery.MaxLevel
                ? $"{kills} kills   -   title \"{WeaponMastery.Title(selected)}\""
                : $"{kills} / {WeaponMastery.NextAt(kills)} kills   -   next: {WeaponMastery.RewardText(level + 1)}", "mastery-next"));

            var skins = UiKit.Div("mastery-skins");
            skins.Add(Skin(ctx, null, worn, shown));
            foreach (WeaponSkin skin in WeaponSkins.All)
                skins.Add(Skin(ctx, skin, worn, shown));
            foreach (WeaponSkin skin in WeaponSkins.Bought)
                skins.Add(Skin(ctx, skin, worn, shown));
            detail.Add(skins);
            // a bought skin is for all weapons, so it can be put on all of them at once
            foreach (WeaponSkin skin in WeaponSkins.Bought)
                if (state.StoreSave.OwnsSkin(skin.Id))
                    detail.Add(AllWeapons(ctx, skin));
            return detail;
        }

        VisualElement Stage(WeaponSkin skin)
        {
            preview ??= new WeaponPreview();
            preview.Show(selected, skin);

            var stage = UiKit.Div("mastery-stage");
            stage.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(preview.Texture));
            stage.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pressedButtons != 0 || e.pointerType != UnityEngine.UIElements.PointerType.mouse)
                    preview?.Rotate(-e.deltaPosition.x * 0.6f);
            });
            stage.Add(UiKit.Text("Drag to turn", "hint", "mastery-hint"));

            ticker?.Pause();
            ticker = stage.schedule.Execute(() => preview?.Tick(Time.unscaledDeltaTime)).Every(16);
            return stage;
        }

        static VisualElement AllWeapons(HubContext ctx, WeaponSkin skin)
        {
            bool on = WeaponMastery.OnAll(ctx.State, skin);
            var button = UiKit.Btn(on ? $"Take {skin.Name} off all weapons" : $"{skin.Name} on all weapons", () =>
            {
                WeaponMastery.WearOnAll(ctx.State, on ? null : skin);
                ctx.Toast(on ? $"{skin.Name} is off" : $"Every weapon wears {skin.Name} now, new ones too");
                ctx.Host.Rebuild();
            }, "btn-small", "plain", "mastery-all");
            button.name = "skin-all-" + skin.Id;
            return button;
        }

        VisualElement Skin(HubContext ctx, WeaponSkin skin, WeaponSkin worn, WeaponSkin shown)
        {
            bool open = WeaponMastery.Unlocked(ctx.State, selected, skin);
            var card = UiKit.Btn("", () =>
            {
                tried = open ? null : skin;
                if (open)
                    WeaponMastery.Wear(ctx.State, selected, skin);
                ctx.Host.Rebuild();
            }, "plain", "mastery-skin");
            card.name = "skin-" + (skin != null ? skin.Id : "none");
            card.EnableInClassList("selected", skin == shown);
            card.EnableInClassList("locked", !open);

            var swatch = UiKit.Div("mastery-swatch");
            swatch.style.backgroundColor = skin != null ? skin.Main : new Color(0.42f, 0.42f, 0.40f);
            var accent = UiKit.Div("mastery-accent");
            accent.style.backgroundColor = skin != null ? skin.Accent : new Color(0.27f, 0.26f, 0.25f);
            swatch.Add(accent);
            card.Add(swatch);
            card.Add(UiKit.Text(skin != null ? skin.Name : "Standard", "mastery-skin-name"));

            string status = skin == worn ? "Worn"
                : open ? "Tap to wear"
                : WeaponSkins.IsBought(skin) ? Store.StoreBundles.WithSkin(skin.Id)?.Name ?? "Season Pass"
                : WeaponMastery.Steps[WeaponMastery.LevelOf(skin.Id) - 1].Kills + " kills";
            card.Add(UiKit.Text(status, "mastery-skin-state"));
            return card;
        }
    }
}
