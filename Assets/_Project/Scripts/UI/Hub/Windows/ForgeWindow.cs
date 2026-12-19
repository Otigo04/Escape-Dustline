using Dustline.Economy;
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
        enum Kind { All, Ammo, Weapons, Grenades, Armor, Packs }

        readonly Workshop workshop;
        readonly RecipeCatalog recipes;
        Kind kind = Kind.All;
        bool bestFirst;

        public ForgeWindow(Workshop workshop, RecipeCatalog recipes)
        {
            this.workshop = workshop;
            this.recipes = recipes;
        }

        public override string Title => workshop == Workshop.WeaponForge ? "Weapon Forge" : "Armor Forge";
        public override bool Wide => true;

        public override void Build(VisualElement body)
        {
            BuildQueue(body);

            List<CraftingRecipe> list = recipes != null ? recipes.For(workshop) : new List<CraftingRecipe>();
            body.Add(CreateFilter(list));
            list.RemoveAll(r => kind != Kind.All && KindOf(r.Output) != kind);
            // by tier; the order of the catalog stays inside a tier
            var order = new List<CraftingRecipe>(list);
            list.Sort((a, b) =>
            {
                int tier = a.Output.Rarity.CompareTo(b.Output.Rarity);
                if (bestFirst)
                    tier = -tier;
                return tier != 0 ? tier : order.IndexOf(a).CompareTo(order.IndexOf(b));
            });

            var column = DragScroll.Carousel("forge-" + kind + bestFirst);
            foreach (CraftingRecipe recipe in list)
                column.Add(CreateCard(recipe));

            body.Add(column);
            if (list.Count == 0)
                body.Add(WindowParts.Hint("Nothing to craft yet."));
            else
                UiKit.PopChildren(column);
        }

        static Kind KindOf(ItemDefinition item)
        {
            if (item.Category == ItemCategory.Ammo)
                return Kind.Ammo;
            if (item.Category == ItemCategory.Throwable)
                return Kind.Grenades;
            if (item.EquipSlot == EquipSlot.Weapon)
                return Kind.Weapons;
            return item.EquipSlot == EquipSlot.Backpack ? Kind.Packs : Kind.Armor;
        }

        VisualElement CreateFilter(List<CraftingRecipe> list)
        {
            var bar = UiKit.Div("inv-bar");
            var tabs = UiKit.Div("tabs");
            foreach (Kind value in System.Enum.GetValues(typeof(Kind)))
            {
                Kind wanted = value;
                if (wanted != Kind.All && !list.Exists(r => KindOf(r.Output) == wanted))
                    continue;

                var tab = UiKit.Btn(wanted.ToString(), () => { kind = wanted; Ctx.Host.Rebuild(); }, "tab", "plain");
                tab.EnableInClassList("selected", wanted == kind);
                tabs.Add(tab);
            }

            bar.Add(tabs);
            bar.Add(UiKit.Div("spacer"));
            bar.Add(UiKit.Btn(bestFirst ? "Tier: best first" : "Tier: low first", () => { bestFirst = !bestFirst; Ctx.Host.Rebuild(); }, "tab"));
            return bar;
        }

        VisualElement CreateCard(CraftingRecipe recipe)
        {
            CraftResult check = CraftingService.Check(Ctx.State, recipe);
            ItemDefinition output = recipe.Output;

            var card = UiKit.Div("item-card", "craft");
            UiKit.Frame(card, output.Rarity);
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

            // the coins sit with the materials and the time on the button: the card stays flat enough for big letters
            var coins = UiKit.Div("need");
            coins.EnableInClassList("missing", Ctx.State.Wallet.Coins < recipe.CoinCost);
            coins.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "need-icon"));
            coins.Add(UiKit.Text(recipe.CoinCost.ToString(), "need-text"));
            needs.Add(coins);

            var foot = UiKit.Div("item-card-foot");
            foot.Add(needs);
            var craft = UiKit.Btn($"Craft  {Duration(recipe.Seconds)}", () => Craft(recipe), "btn-primary");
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
            var cancel = UiKit.Btn("X", () => Cancel(job), "job-cancel");
            cancel.name = "cancel-" + job.Item.Id;
            box.Add(cancel);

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

        void Cancel(CraftJob job)
        {
            CraftingRecipe recipe = recipes != null ? recipes.For(workshop).Find(r => r.Output == job.Item) : null;
            CraftResult result = CraftingService.Cancel(Ctx.State, job, recipe, CraftingService.Now);
            Ctx.Toast(result == CraftResult.Ok ? "Cancelled, materials are back" : CraftingService.Describe(result));
        }

        void Craft(CraftingRecipe recipe)
        {
            CraftResult result = CraftingService.Start(Ctx.State, recipe, CraftingService.Now);
            Ctx.Toast(result == CraftResult.Ok ? $"Making {recipe.Output.DisplayName}" : CraftingService.Describe(result));
        }
    }
}
