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

            BuildQueue(body);

            List<CraftingRecipe> list = recipes != null ? recipes.For(workshop) : new List<CraftingRecipe>();
            var column = DragScroll.Carousel("forge-row");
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

            var card = UiKit.Div("item-card", "craft");
            card.style.borderTopColor = RarityColors.Get(output.Rarity);
            card.Add(UiKit.ItemIcon(output, "item-card-icon"));
            var name = UiKit.Text(recipe.OutputCount > 1 ? $"{output.DisplayName} x{recipe.OutputCount}" : output.DisplayName, "item-card-name");
            name.style.color = RarityColors.Get(output.Rarity);
            card.Add(name);
            card.Add(UiKit.Text(WindowParts.StatsText(output), "item-card-sub"));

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

            var foot = UiKit.Div("item-card-foot");
            foot.Add(UiKit.Text($"Takes {Duration(recipe.Seconds)}", "item-card-sub"));
            foot.Add(needs);
            foot.Add(WindowParts.Price(recipe.CoinCost, 0, Ctx.State.Wallet.Coins >= recipe.CoinCost));
            var craft = UiKit.Btn("Craft", () => Craft(recipe), "btn-primary");
            craft.name = "craft-" + output.Id;
            craft.SetEnabled(check == CraftResult.Ok);
            foot.Add(craft);
            if (check != CraftResult.Ok)
                foot.Add(UiKit.Text(CraftingService.Describe(check), "row-warn"));
            card.Add(foot);
            return card;
        }

        // The places in the forge: what is being made, with the time left, or the button to take it out.
        void BuildQueue(VisualElement body)
        {
            var queue = UiKit.Div("jobs");
            int used = 0;
            long now = CraftingService.Now;
            foreach (CraftJob job in Ctx.State.CraftJobs)
            {
                if (job.Workshop != workshop)
                    continue;

                used++;
                queue.Add(CreateJob(job, now));
            }

            for (int i = used; i < CraftingService.SlotsPerWorkshop; i++)
            {
                var free = UiKit.Div("job", "free");
                free.Add(UiKit.Text("Free place", "item-card-sub"));
                queue.Add(free);
            }

            body.Add(queue);
        }

        VisualElement CreateJob(CraftJob job, long now)
        {
            var box = UiKit.Div("job");
            box.Add(UiKit.ItemIcon(job.Item, "job-icon"));
            var info = UiKit.Div("job-info");
            info.Add(UiKit.Text(job.Count > 1 ? $"{job.Item.DisplayName} x{job.Count}" : job.Item.DisplayName, "job-name"));

            if (job.IsReady(now))
            {
                var collect = UiKit.Btn("Collect", () => Collect(job), "btn-small", "btn-primary");
                collect.name = "collect-" + job.Item.Id;
                info.Add(collect);
                box.AddToClassList("ready");
                box.Add(info);
                return box;
            }

            var track = UiKit.Div("bar-track");
            var fill = UiKit.Div("bar-fill", "xp");
            track.Add(fill);
            info.Add(track);
            var time = UiKit.Text("", "item-card-sub");
            info.Add(time);
            box.Add(info);

            void Update()
            {
                long moment = CraftingService.Now;
                fill.style.width = Length.Percent(job.Progress(moment) * 100f);
                time.text = moment < job.StartAt ? "Waiting" : Duration(job.SecondsLeft(moment));
            }

            Update();
            IVisualElementScheduledItem ticker = null;
            ticker = box.schedule.Execute(() =>
            {
                if (!job.IsReady(CraftingService.Now))
                {
                    Update();
                    return;
                }

                ticker.Pause();
                Ctx.Host.Rebuild();
            }).Every(200);
            return box;
        }

        public static string Duration(long seconds)
        {
            if (seconds < 60)
                return seconds + " s";
            return seconds % 60 == 0 ? $"{seconds / 60} min" : $"{seconds / 60}:{seconds % 60:00} min";
        }

        void Collect(CraftJob job)
        {
            CraftResult result = CraftingService.Collect(Ctx.State, job, CraftingService.Now);
            Ctx.Toast(result == CraftResult.Ok ? $"Collected {job.Item.DisplayName}" : CraftingService.Describe(result));
        }

        void Craft(CraftingRecipe recipe)
        {
            CraftResult result = CraftingService.Start(Ctx.State, recipe, CraftingService.Now);
            Ctx.Toast(result == CraftResult.Ok ? $"Making {recipe.Output.DisplayName}" : CraftingService.Describe(result));
        }
    }
}
