using System.Collections.Generic;
using Dustline.Economy;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Change the look: hair, hat, top, pants, skin and hair color, with a live 3D preview. Backpacks are gear, not looks.
    public class CharacterWindow : HubWindow
    {
        enum Tab { Hair, Hat, Top, Pants, Skin }

        readonly string speaker;
        readonly string speech;
        CharacterPreview preview;
        Tab tab = Tab.Hair;
        VisualElement previewElement;
        IVisualElementScheduledItem ticker;

        public CharacterWindow(string speaker = null, string speech = null)
        {
            this.speaker = speaker;
            this.speech = speech;
        }

        public override string Title => "Character";
        public override string Speaker => speaker;
        public override string Speech => speech;
        public override bool Wide => true;

        public override void OnOpen()
        {
            if (Ctx.Config != null && Ctx.Config.CharacterModel != null)
                preview = new CharacterPreview(Ctx.Config.CharacterModel, Ctx.State, Ctx.Cosmetics);
        }

        public override void OnClose()
        {
            ticker?.Pause();
            preview?.Dispose();
            preview = null;
        }

        public override void Build(VisualElement body)
        {
            // hats and hair are picked without the helmet on
            preview?.Refresh(tab != Tab.Hair && tab != Tab.Hat);

            ProfileWindow.AddStyle(body, "UI/Profile");
            var layout = UiKit.Div("char-layout", "char-look");
            PageFit.Fill(body, layout, 0f, 150f);

            // left: preview
            previewElement = UiKit.Div("char-preview");
            if (preview != null)
                previewElement.style.backgroundImage = new StyleBackground(Background.FromRenderTexture((RenderTexture)preview.Texture));
            previewElement.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pressedButtons != 0 || e.pointerType != UnityEngine.UIElements.PointerType.mouse)
                    preview?.Rotate(-e.deltaPosition.x * 0.6f);
            });
            previewElement.Add(UiKit.Text("Drag to turn", "hint", "preview-hint"));
            layout.Add(previewElement);

            ticker?.Pause();
            ticker = previewElement.schedule.Execute(() => preview?.Tick(Time.unscaledDeltaTime)).Every(16);

            // right: tabs and choices
            var right = UiKit.Div("char-right");
            var tabs = UiKit.Div("tabs");
            foreach (Tab t in System.Enum.GetValues(typeof(Tab)))
            {
                Tab value = t;
                var button = UiKit.Btn(value.ToString(), () => { tab = value; Ctx.Host.Rebuild(); }, "tab");
                button.EnableInClassList("selected", value == tab);
                tabs.Add(button);
            }
            right.Add(tabs);

            var grid = DragScroll.Carousel("look-" + tab);
            if (tab == Tab.Skin)
                BuildSkin(right);
            else
                BuildCosmetics(grid, SlotOf(tab));

            right.Add(grid);
            layout.Add(right);
            body.Add(layout);
            UiKit.PopChildren(grid, 25);
        }

        static CosmeticSlot SlotOf(Tab t)
        {
            switch (t)
            {
                case Tab.Hair: return CosmeticSlot.Hair;
                case Tab.Hat: return CosmeticSlot.Hat;
                case Tab.Top: return CosmeticSlot.Top;
                default: return CosmeticSlot.Pants;
            }
        }

        void BuildCosmetics(VisualElement grid, CosmeticSlot slot)
        {
            Wardrobe wardrobe = Ctx.State.Wardrobe;

            if (slot == CosmeticSlot.Hair || slot == CosmeticSlot.Hat)
            {
                bool none = string.IsNullOrEmpty(wardrobe.WornId(slot));
                var card = UiKit.Div("card");
                card.EnableInClassList("worn", none);
                card.Add(UiKit.Div("swatch", "none"));
                card.Add(UiKit.Text("None", "card-name"));
                card.Add(none ? WindowParts.Tag("Worn", "tag-ok") : UiKit.Btn("Wear", () => wardrobe.Unwear(slot), "btn-small"));
                grid.Add(card);
            }

            foreach (CosmeticDefinition cosmetic in Ctx.Cosmetics.InSlot(slot))
                grid.Add(CreateCard(cosmetic));
        }

        VisualElement CreateCard(CosmeticDefinition c)
        {
            Wardrobe wardrobe = Ctx.State.Wardrobe;
            bool owned = wardrobe.Owns(c);
            bool worn = wardrobe.IsWorn(c);

            var card = UiKit.Div("card");
            card.EnableInClassList("worn", worn);

            var swatch = UiKit.Div("swatch");
            swatch.style.backgroundColor = c.Slot == CosmeticSlot.Hair ? CharacterPalette.Hair(Ctx.State.Wardrobe.Look.hairColor) : c.Color;
            swatch.style.borderBottomColor = swatch.style.borderTopColor = swatch.style.borderLeftColor = swatch.style.borderRightColor = Dustline.Loot.RarityColors.Get(c.Rarity);
            // a painted icon replaces the plain color square
            Sprite art = Resources.Load<Sprite>("Icons/" + c.Id);
            if (art != null)
            {
                swatch.style.backgroundImage = new StyleBackground(art);
                swatch.style.backgroundColor = new StyleColor(Color.clear);
                swatch.AddToClassList("art");
            }
            card.Add(swatch);
            card.Add(UiKit.Text(c.DisplayName, "card-name"));

            if (worn)
            {
                card.Add(WindowParts.Tag("Worn", "tag-ok"));
            }
            else if (owned)
            {
                card.Add(UiKit.Btn("Wear", () => Wear(c), "btn-small"));
            }
            else if (c.StoreOnly)
            {
                card.Add(WindowParts.Tag(System.Array.Exists(Store.StoreBundles.All, b => System.Array.IndexOf(b.Outfit, c.Id) >= 0) ? "Shop bundle" : "Season Pass", ""));
            }
            else
            {
                bool affordable = Ctx.State.Wallet.CanAfford(Currency.Coins, c.CoinPrice) && Ctx.State.Wallet.CanAfford(Currency.Crystals, c.CrystalPrice);
                card.Add(WindowParts.Price(c.CoinPrice, c.CrystalPrice, affordable));
                var buy = UiKit.Btn("Buy", () => Buy(c), "btn-small", "btn-primary");
                buy.SetEnabled(affordable);
                card.Add(buy);
            }

            return card;
        }

        void BuildSkin(VisualElement parent)
        {
            Wardrobe wardrobe = Ctx.State.Wardrobe;

            parent.Add(WindowParts.Section("Skin tone"));
            var skins = UiKit.Div("swatch-row");
            for (int i = 0; i < CharacterPalette.SkinTones.Length; i++)
            {
                int index = i;
                skins.Add(ColorDot(CharacterPalette.SkinTones[i], wardrobe.Look.skinTone == i, () => wardrobe.SetSkinTone(index)));
            }
            parent.Add(skins);

            parent.Add(WindowParts.Section("Hair color"));
            var hair = UiKit.Div("swatch-row");
            for (int i = 0; i < CharacterPalette.HairColors.Length; i++)
            {
                int index = i;
                hair.Add(ColorDot(CharacterPalette.HairColors[i], wardrobe.Look.hairColor == i, () => wardrobe.SetHairColor(index)));
            }
            parent.Add(hair);
        }

        static VisualElement ColorDot(Color color, bool selected, System.Action onClick)
        {
            var dot = new Button(onClick);
            dot.AddToClassList("dot");
            dot.EnableInClassList("selected", selected);
            dot.style.backgroundColor = color;
            return dot;
        }

        void Wear(CosmeticDefinition c)
        {
            Ctx.State.Wardrobe.Wear(c);
        }

        void Buy(CosmeticDefinition c)
        {
            WardrobeResult result = Ctx.State.Wardrobe.Buy(c, Ctx.State.Wallet);
            if (result == WardrobeResult.Ok)
            {
                Ctx.State.Wardrobe.Wear(c);
                Ctx.Toast($"Bought {c.DisplayName}");
            }
            else
            {
                Ctx.Toast(Wardrobe.Describe(result));
            }
        }
    }
}
