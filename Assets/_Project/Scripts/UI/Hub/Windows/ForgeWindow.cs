using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Weapon and armor forge: turn materials and coins into gear.
    public class ForgeWindow : HubWindow
    {
        readonly Workshop workshop;
        readonly RecipeCatalog recipes;

        public ForgeWindow(Workshop workshop, RecipeCatalog recipes)
        {
            this.workshop = workshop;
            this.recipes = recipes;
        }

        public override string Title => workshop == Workshop.WeaponForge ? "Weapon Forge" : "Armor Forge";
        public override bool Wide => true;

        public override void Build(VisualElement body)
        {
            body.Add(WindowParts.Hint(workshop == Workshop.WeaponForge
                ? "Bring scrap, metal and electronics from the raids. Better guns need rarer parts."
                : "Armor soaks up a part of every hit. Combine pieces for more protection."));

            List<CraftingRecipe> list = recipes != null ? recipes.For(workshop) : new List<CraftingRecipe>();
            var column = UiKit.Div("list");
            foreach (CraftingRecipe recipe in list)
                column.Add(CreateCard(recipe));

            body.Add(column);
            if (list.Count == 0)
                body.Add(WindowParts.Hint("Nothing to craft yet."));
            else
                UiKit.PopChildren(column);
        }

        VisualElement CreateCard(CraftingRecipe recipe)
        {
            CraftResult check = CraftingService.Check(Ctx.State, recipe);
            ItemDefinition output = recipe.Output;

            var card = UiKit.Div("row", "craft");
            var bar = UiKit.Div("row-rarity");
            bar.style.backgroundColor = RarityColors.Get(output.Rarity);
            card.Add(bar);
            card.Add(UiKit.ItemIcon(output, "row-icon", "big"));

            var info = UiKit.Div("row-info");
            var name = UiKit.Text(output.DisplayName, "row-name");
            name.style.color = RarityColors.Get(output.Rarity);
            info.Add(name);
            info.Add(UiKit.Text(WindowParts.StatsText(output), "row-sub"));

            var needs = UiKit.Div("needs");
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                int have = Ctx.State.Storage.CountOf(ingredient.item);
                var chip = UiKit.Div("need");
                chip.EnableInClassList("missing", have < ingredient.count);
                chip.Add(UiKit.ItemIcon(ingredient.item, "need-icon"));
                chip.Add(UiKit.Text($"{Mathf.Min(have, 999)}/{ingredient.count}", "need-text"));
                needs.Add(chip);
            }
            info.Add(needs);
            card.Add(info);

            var side = UiKit.Div("row-side", "column");
            side.Add(WindowParts.Price(recipe.CoinCost, 0, Ctx.State.Wallet.Coins >= recipe.CoinCost));
            var craft = UiKit.Btn("Craft", () => Craft(recipe), "btn-primary");
            craft.name = "craft-" + output.Id;
            craft.SetEnabled(check == CraftResult.Ok);
            side.Add(craft);
            if (check != CraftResult.Ok)
                side.Add(UiKit.Text(CraftingService.Describe(check), "row-warn"));
            card.Add(side);
            return card;
        }

        void Craft(CraftingRecipe recipe)
        {
            CraftResult result = CraftingService.Craft(Ctx.State, recipe);
            if (result == CraftResult.Ok)
                Ctx.State.NoteCrafted();
            Ctx.Toast(result == CraftResult.Ok ? $"Crafted {recipe.Output.DisplayName}" : CraftingService.Describe(result));
        }
    }
}
