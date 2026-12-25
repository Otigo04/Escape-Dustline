using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Building blocks the windows share.
    public static class WindowParts
    {
        public static VisualElement Section(string text)
        {
            var e = UiKit.Div("section");
            e.Add(UiKit.Text(text, "section-title"));
            return e;
        }

        public static Label Hint(string text) => UiKit.Text(text, "hint");

        // Not enough crystals: the number that is missing, and a way to the crystal page (where there is a camp).
        public static void AddMissingCrystals(VisualElement panel, VisualElement buttons, int missing, HubContext ctx)
        {
            panel.Add(UiKit.Text($"You need {missing} more {UiKit.Plural(missing, "crystal", "crystals")}.", "popup-text", "pass-missing"));
            if (ctx.OpenCrystals == null)
                return;
            var get = UiKit.Btn("Get crystals", () => { ctx.Host.HidePopup(); ctx.OpenCrystals(); }, "btn-small", "plain");
            get.name = "get-crystals";
            buttons.Add(get);
        }

        public static void ShowMissingCrystals(HubContext ctx, string what, int price)
        {
            var panel = UiKit.Div("popup-card", "pass-popup");
            panel.Add(UiKit.Text(what, "popup-name"));
            panel.Add(UiKit.Text($"Costs {price} crystals.", "popup-text"));
            var buttons = UiKit.Div("pass-popup-buttons");
            buttons.Add(UiKit.Btn("Not now", ctx.Host.HidePopup, "btn-small", "plain"));
            AddMissingCrystals(panel, buttons, price - ctx.State.Wallet.Crystals, ctx);
            panel.Add(buttons);
            ctx.Host.ShowPopup(panel);
        }

        // Thin durability bar of worn gear (GearWear). Green, yellow under 50 %, red under 25 %, empty and red when broken.
        // Absolute inside slots and grid items (class "overlay"), so it never changes the size of what it sits on.
        public static VisualElement DurabilityBar(float wear, bool overlay = false)
        {
            float left = 1f - Mathf.Clamp01(wear);
            var track = UiKit.Div("dura-track");
            track.EnableInClassList("overlay", overlay);
            track.pickingMode = PickingMode.Ignore;
            var fill = UiKit.Div("dura-fill");
            fill.pickingMode = PickingMode.Ignore;
            fill.style.width = Length.Percent(left * 100f);
            fill.EnableInClassList("low", left < 0.5f);
            fill.EnableInClassList("bad", left < 0.25f);
            track.EnableInClassList("broken", Dustline.Profile.GearWear.IsBroken(wear));
            track.Add(fill);
            return track;
        }

        // Short stats line of an item: weapon numbers, armor value, healing, or its description.
        public static string StatsText(ItemDefinition item)
        {
            if (item == null)
                return string.Empty;

            if (item.Weapon != null)
            {
                var w = item.Weapon;
                float rate = w.RoundsPerSecond;
                string extra = w.BurnDamage > 0f ? $"  |  Burns {w.BurnDamage:0} per s" : w.ChainTargets > 0 ? $"  |  Jumps to {w.ChainTargets} more"
                    : w.BlastRadius > 0f ? $"  |  Blast {w.BlastRadius:0.#} m" : string.Empty;
                // several weak pellets: what one trigger pull does
                float damage = w.Damage < 3f ? w.Damage * w.Pellets : w.Damage;
                return $"Damage {damage:0}  |  {rate:0.0} shots/s  |  Range {w.Range:0} m{extra}";
            }

            if (item.EquipSlot == EquipSlot.Backpack)
                return $"Carries {item.CarrySize.x} x {item.CarrySize.y} cells" + Effect(item);

            if (item.Grenade != null && item.Grenade.Kind != GrenadeKind.Ordinary)
                return GadgetText(item.Grenade);
            if (item.Grenade != null && item.Grenade.StunSeconds > 0f)
                return $"Stuns {item.Grenade.StunSeconds:0.#} s  |  radius {item.Grenade.Radius:0.#} m";
            if (item.Grenade != null && item.Grenade.BurnDamage > 0f)
                return $"Burns {item.Grenade.BurnDamage:0} per s for {item.Grenade.BurnSeconds:0} s  |  radius {item.Grenade.Radius:0.#} m";
            if (item.Grenade != null)
                return $"Blast damage {item.Grenade.Damage:0}  |  radius {item.Grenade.Radius:0.#} m";

            if (WeaponFit.IsAttachment(item.EquipSlot))
            {
                string does = item.EffectText;
                if (item.Suppression > 0f)
                    does = $"-{Mathf.RoundToInt(item.Suppression * 100f)}% shot noise, no flash" + (does.Length > 0 ? "  |  " + does : string.Empty);
                if (item.Thermal)
                    does += "  |  Warm bodies glow in the dark";
                return does + "  |  " + WeaponFit.Text(item.Fits);
            }

            if (item.EquipSlot != EquipSlot.None)
                return $"Absorbs {Mathf.RoundToInt(item.DamageReduction * 100f)}% of damage" + (item.FireProof ? "  |  Fireproof" : string.Empty) + Effect(item);

            if (item.HealAmount > 0)
                return $"Heals {item.HealAmount} HP" + Effect(item);

            return item.Description ?? string.Empty;
        }

        // What a smoke grenade, a flashbang, a decoy, a mine or a sticky bomb does, in one line.
        public static string GadgetText(GrenadeDefinition g)
        {
            switch (g.Kind)
            {
                case GrenadeKind.Smoke: return $"Nobody sees through it for {g.EffectSeconds:0} s  |  radius {g.Radius:0.#} m";
                case GrenadeKind.Flash: return $"Blinds enemies for {g.EffectSeconds:0.#} s  |  radius {g.Radius:0.#} m";
                case GrenadeKind.Decoy: return $"Rings for {g.EffectSeconds:0} s and lures enemies within {g.NoiseRadius:0} m";
                case GrenadeKind.Mine: return $"Goes off when an enemy comes close  |  Damage {g.Damage:0}  |  radius {g.Radius:0.#} m";
                default: return $"Sticks to an enemy, goes off after {g.EffectSeconds:0.#} s  |  Damage {g.Damage:0}  |  radius {g.Radius:0.#} m";
            }
        }

        // What an item does and what is written about it, for a side panel: whole at any length, it scrolls if there is too
        // little room. Guns and ammunition say first what belongs together (AmmoLine).
        public static ScrollView About(ItemDefinition item, string textClass, HubContext ctx)
        {
            var view = new ScrollView(ScrollViewMode.Vertical);
            view.AddToClassList("about");
            view.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            view.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            view.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(view);

            VisualElement ammo = AmmoLine(item, ctx);
            if (ammo != null)
                view.Add(ammo);
            string stats = StatsText(item);
            if (!string.IsNullOrEmpty(stats) && stats != item.Description)
                view.Add(UiKit.Text(stats, "about-stats", textClass));
            if (!string.IsNullOrEmpty(item.Description))
                view.Add(UiKit.Text(item.Description, textClass));
            return view;
        }

        // A gun: the picture and name of its ammunition. Ammunition: the player's guns that fire it, or the kinds of guns.
        // Null for everything else.
        public static VisualElement AmmoLine(ItemDefinition item, HubContext ctx)
        {
            if (item == null || ctx == null)
                return null;

            var line = UiKit.Div("ammo-line");
            ItemDefinition round = AmmoGuide.RoundFor(ctx.Items, item);
            if (round != null)
            {
                line.Add(UiKit.ItemIcon(round, "ammo-line-icon"));
                line.Add(UiKit.Text("Uses " + round.DisplayName, "ammo-line-text"));
                return line;
            }

            if (item.AmmoType == AmmoType.None)
                return null;
            List<ItemDefinition> guns = AmmoGuide.OwnedGuns(ctx.State, item.AmmoType);
            string text = AmmoGuide.UsersText(guns, AmmoGuide.Users(ctx.Items, item.AmmoType));
            if (text.Length == 0)
                return null;
            for (int i = 0; i < guns.Count && i < 2; i++)
                line.Add(UiKit.ItemIcon(guns[i], "ammo-line-icon"));
            line.Add(UiKit.Text(text, "ammo-line-text"));
            return line;
        }

        // The ammunition of a gun in the corner of its card: small, on top, so no card grows. Null if it is no gun.
        public static VisualElement AmmoCorner(ItemDefinition item, HubContext ctx)
        {
            ItemDefinition round = AmmoGuide.RoundFor(ctx.Items, item);
            if (round == null)
                return null;
            var corner = UiKit.Div("ammo-corner");
            corner.pickingMode = PickingMode.Ignore;
            corner.Add(UiKit.ItemIcon(round, "ammo-corner-icon"));
            corner.Add(UiKit.Text(round.DisplayName, "ammo-corner-text"));
            return corner;
        }

        // What gear or a stim changes, as the end of a stats line.
        static string Effect(ItemDefinition item) => item.EffectText.Length > 0 ? "  |  " + item.EffectText : string.Empty;

        // The standard row: rarity bar, icon, name and sub line on the left, content on the right.
        public static VisualElement ItemRow(ItemDefinition item, string subLine, params VisualElement[] right)
        {
            var row = UiKit.Div("row");

            var bar = UiKit.Div("row-rarity");
            bar.style.backgroundColor = RarityColors.Get(item.Rarity);
            row.Add(bar);

            row.Add(UiKit.ItemIcon(item, "row-icon"));

            var info = UiKit.Div("row-info");
            var name = UiKit.Text(item.DisplayName, "row-name");
            name.style.color = RarityColors.Get(item.Rarity);
            info.Add(name);
            if (!string.IsNullOrEmpty(subLine))
                info.Add(UiKit.Text(subLine, "row-sub"));
            row.Add(info);

            var side = UiKit.Div("row-side");
            foreach (VisualElement element in right)
                side.Add(element);
            row.Add(side);
            return row;
        }

        // The same as a standing card, for rows that are swiped sideways.
        public static VisualElement ItemCard(ItemDefinition item, string subLine, params VisualElement[] bottom)
        {
            var card = UiKit.Div("item-card");
            UiKit.Frame(card, item.Rarity);
            card.Add(UiKit.ItemIcon(item, "item-card-icon"));
            var name = UiKit.Text(item.DisplayName, "item-card-name");
            name.style.color = RarityColors.Get(item.Rarity);
            card.Add(name);
            if (!string.IsNullOrEmpty(subLine))
                card.Add(UiKit.Text(subLine, "item-card-sub"));
            var foot = UiKit.Div("item-card-foot");
            foreach (VisualElement element in bottom)
                foot.Add(element);
            card.Add(foot);
            return card;
        }

        // A price tag with the currency icon.
        public static VisualElement Price(int coins, int crystals = 0, bool affordable = true)
        {
            var e = UiKit.Div("price");
            if (!affordable)
                e.AddToClassList("poor");

            if (coins > 0 || crystals == 0)
            {
                e.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "price-icon"));
                e.Add(UiKit.Text(coins.ToString(), "price-value"));
            }

            if (crystals > 0)
            {
                e.Add(UiKit.Icon(UiKit.UiIcon("ui_crystal"), "price-icon"));
                e.Add(UiKit.Text(crystals.ToString(), "price-value", "crystals"));
            }

            return e;
        }

        public static VisualElement Tag(string text, string cls)
        {
            var e = UiKit.Text(text, "tag", cls);
            return e;
        }
    }
}
