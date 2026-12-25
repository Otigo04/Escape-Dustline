using Dustline.Economy;
using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Loot;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Weapon and armor forge: turn materials and coins into gear.
    public class ForgeWindow : HubWindow
    {
        enum Kind { All, Ammo, Weapons, Grenades, Armor, Packs, Repair }

        readonly Workshop workshop;
        readonly RecipeCatalog recipes;
        Kind kind = Kind.All;
        bool bestFirst;
        // how many of each recipe the player wants, as set with - and +
        readonly Dictionary<CraftingRecipe, int> batches = new Dictionary<CraftingRecipe, int>();
        // the place in the queue that was just emptied: what stood behind it slides over
        int emptied = -1;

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

            if (kind == Kind.Repair)
            {
                body.Add(CreateFilter(recipes != null ? recipes.For(workshop) : new List<CraftingRecipe>()));
                BuildRepair(body);
                return;
            }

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
            if (item.EquipSlot == EquipSlot.Weapon || WeaponFit.IsAttachment(item.EquipSlot))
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
                if (wanted == Kind.Repair || (wanted != Kind.All && !list.Exists(r => KindOf(r.Output) == wanted)))
                    continue;

                var tab = UiKit.Btn(wanted.ToString(), () => { kind = wanted; Ctx.Host.Rebuild(); }, "tab", "plain");
                tab.EnableInClassList("selected", wanted == kind);
                tabs.Add(tab);
            }

            // the repair tab is always there: worn gear comes back from every raid
            int damaged = GearRepair.Damaged(Ctx.State, workshop).Count;
            var repair = UiKit.Btn(damaged > 0 ? $"Repair ({damaged})" : "Repair", () => { kind = Kind.Repair; Ctx.Host.Rebuild(); }, "tab", "plain");
            repair.name = "tab-repair";
            repair.EnableInClassList("selected", kind == Kind.Repair);
            tabs.Add(repair);

            bar.Add(tabs);
            bar.Add(UiKit.Div("spacer"));
            if (kind == Kind.Repair)
                return bar;
            bar.Add(UiKit.Btn(bestFirst ? "Tier: best first" : "Tier: low first", () => { bestFirst = !bestFirst; Ctx.Host.Rebuild(); }, "tab"));
            return bar;
        }

        VisualElement CreateCard(CraftingRecipe recipe)
        {
            int most = CraftingService.MaxBatch(Ctx.State, recipe);
            int batch = BatchOf(recipe);
            CraftResult check = CraftingService.Check(Ctx.State, recipe, batch);
            ItemDefinition output = recipe.Output;

            var card = UiKit.Div("item-card", "craft");
            UiKit.Frame(card, output.Rarity);
            card.Add(UiKit.ItemIcon(output, "item-card-icon"));
            var name = UiKit.Text(recipe.OutputCount * batch > 1 ? $"{output.DisplayName} x{recipe.OutputCount * batch}" : output.DisplayName, "item-card-name");
            name.style.color = RarityColors.Get(output.Rarity);
            card.Add(name);
            card.Add(UiKit.Text(WindowParts.StatsText(output), "item-card-sub"));
            VisualElement ammo = WindowParts.AmmoCorner(output, Ctx);
            if (ammo != null)
                card.Add(ammo);
            if (check == CraftResult.Blueprint)
            {
                card.Add(LockedFoot(Blueprints.For(output)));
                return card;
            }

            var needs = UiKit.Div("needs");
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                int have = Ctx.State.CountOwned(ingredient.item);
                var chip = UiKit.Div("need");
                chip.EnableInClassList("missing", have < ingredient.count * batch);
                chip.Add(UiKit.ItemIcon(ingredient.item, "need-icon"));
                chip.Add(UiKit.Text($"{Mathf.Min(have, 999)}/{ingredient.count * batch}", "need-text"));
                ItemInfoCard.Opens(chip, Ctx, ingredient.item, ingredient.count * batch);
                needs.Add(chip);
            }

            // the coins sit with the materials and the time on the button: the card stays flat enough for big letters
            var coins = UiKit.Div("need");
            coins.EnableInClassList("missing", Ctx.State.Wallet.Coins < recipe.CoinCost * batch);
            coins.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "need-icon"));
            coins.Add(UiKit.Text((recipe.CoinCost * batch).ToString(), "need-text"));
            needs.Add(coins);

            var foot = UiKit.Div("item-card-foot");
            foot.Add(needs);
            foot.Add(Stepper(recipe, batch, most));
            var craft = UiKit.Btn($"Craft  {Duration(CraftingService.Seconds(Ctx.State, recipe, batch))}", () => Craft(recipe, batch), "btn-primary");
            craft.name = "craft-" + output.Id;
            craft.SetEnabled(check == CraftResult.Ok);
            foot.Add(craft);
            if (check != CraftResult.Ok)
                foot.Add(UiKit.Text(CraftingService.Describe(check, recipe), "row-warn"));
            card.Add(foot);
            return card;
        }

        // Instead of materials and buttons: the lock and where the blueprint comes from, or that it waits to be learned.
        VisualElement LockedFoot(BlueprintPlan.Blueprint blueprint)
        {
            var foot = UiKit.Div("item-card-foot");
            var row = UiKit.Div("needs");
            row.Add(UiKit.Icon(UiKit.UiIcon("ui_lock"), "job-lock"));
            row.Add(UiKit.Text("Needs blueprint", "row-warn"));
            foot.Add(row);
            string text = !Blueprints.Holds(Ctx.State, blueprint) ? blueprint.Source
                : Ctx.State.Buildings.Level(CraftingService.BuildingId(workshop)) >= blueprint.Level ? "You have it. Learn it in your storage"
                : $"You have it. Learn it at {Blueprints.Requirement(blueprint)}";
            foot.Add(UiKit.Text(text, "item-card-sub"));
            return foot;
        }

        // Ammunition, grenades and the like start with three at once, gear with one.
        int BatchOf(CraftingRecipe recipe)
        {
            int most = CraftingService.MaxBatch(Ctx.State, recipe);
            if (batches.TryGetValue(recipe, out int wanted))
                return Mathf.Clamp(wanted, 1, most);
            return recipe.Output.MaxStack > 1 ? Mathf.Clamp(CraftingService.Affordable(Ctx.State, recipe), 1, 3) : 1;
        }

        // minus, how many at once, plus and the most that can be paid
        VisualElement Stepper(CraftingRecipe recipe, int batch, int most)
        {
            void Set(int value)
            {
                batches[recipe] = value;
                Ctx.Host.Rebuild();
            }

            int payable = Mathf.Max(1, CraftingService.Affordable(Ctx.State, recipe));
            var row = UiKit.Div("craft-qty");
            var minus = UiKit.Btn("-", () => Set(batch - 1), "btn-small");
            minus.name = "less-" + recipe.Output.Id;
            minus.SetEnabled(batch > 1);
            var plus = UiKit.Btn("+", () => Set(batch + 1), "btn-small");
            plus.name = "more-" + recipe.Output.Id;
            plus.SetEnabled(batch < most);
            var max = UiKit.Btn("Max", () => Set(payable), "btn-small", "btn-accent");
            max.name = "most-" + recipe.Output.Id;
            max.SetEnabled(batch != payable);
            row.Add(minus);
            row.Add(UiKit.Text($"{batch}/{most}", "craft-qty-value"));
            row.Add(plus);
            row.Add(max);
            return row;
        }

        // Worn gear this forge repairs: durability and price, one tap makes it like new.
        void BuildRepair(VisualElement body)
        {
            List<GearRepair.Piece> pieces = GearRepair.Damaged(Ctx.State, workshop);
            if (pieces.Count == 0)
            {
                body.Add(WindowParts.Hint(workshop == Workshop.WeaponForge
                    ? "Your weapons are in good shape. Every raid wears them down a little, a death a lot, and it can cost you the piece."
                    : "Your armor is in good shape. Every raid wears it down a little, a death a lot, and it can cost you the piece."));
                return;
            }

            var column = DragScroll.Carousel("forge-repair");
            foreach (GearRepair.Piece piece in pieces)
                column.Add(CreateRepairCard(piece));
            body.Add(column);
            UiKit.PopChildren(column);
        }

        VisualElement CreateRepairCard(GearRepair.Piece piece)
        {
            ItemDefinition item = piece.Item;
            int cost = piece.Cost;
            bool broken = GearWear.IsBroken(piece.Wear);

            var card = UiKit.Div("item-card", "craft");
            UiKit.Frame(card, item.Rarity);
            card.Add(UiKit.ItemIcon(item, "item-card-icon"));
            var name = UiKit.Text(item.DisplayName, "item-card-name");
            name.style.color = RarityColors.Get(item.Rarity);
            card.Add(name);
            string where = piece.IsWorn ? "worn" : piece.Grid == Ctx.State.Backpack ? "in the backpack" : "in storage";
            var state = UiKit.Text(broken ? $"Broken  |  {where}" : $"Durability {GearWear.Percent(piece.Wear)}%  |  {where}", "item-card-sub");
            if (broken)
                state.AddToClassList("row-warn");
            card.Add(state);
            card.Add(WindowParts.DurabilityBar(piece.Wear));

            var needs = UiKit.Div("needs");
            var coins = UiKit.Div("need");
            coins.EnableInClassList("missing", Ctx.State.Wallet.Coins < cost);
            coins.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "need-icon"));
            coins.Add(UiKit.Text(cost.ToString(), "need-text"));
            needs.Add(coins);

            var foot = UiKit.Div("item-card-foot");
            foot.Add(needs);
            var button = UiKit.Btn("Repair", () => Repair(piece), "btn-primary");
            button.name = "repair-" + item.Id;
            button.SetEnabled(Ctx.State.Wallet.Coins >= cost);
            foot.Add(button);
            card.Add(foot);
            return card;
        }

        void Repair(GearRepair.Piece piece)
        {
            RepairResult result = GearRepair.Repair(Ctx.State, piece);
            Ctx.Toast(result == RepairResult.Ok ? $"{piece.Item.DisplayName} is like new" : GearRepair.Describe(result));
            Ctx.Host.Rebuild();
        }

        // The queue: a row to swipe through. First what is being made or waits to be collected, then the free places, then the
        // ones that can be unlocked. Taking something out moves everything behind it up.
        void BuildQueue(VisualElement body)
        {
            var bar = UiKit.Div("jobs-bar");
            var queue = DragScroll.Carousel("forge-queue-" + workshop);
            queue.AddToClassList("jobs");
            var moved = new List<VisualElement>();
            int used = 0, ready = 0;
            long now = CraftingService.Now;
            foreach (CraftJob job in Ctx.State.CraftJobs)
            {
                if (job.Workshop != workshop)
                    continue;

                VisualElement box = CreateJob(job, now);
                if (emptied >= 0 && used >= emptied)
                    moved.Add(box);
                used++;
                if (job.IsReady(now))
                    ready++;
                queue.Add(box);
            }

            int unlocked = CraftPlaces.Unlocked(Ctx.State);
            for (int i = used; i < unlocked; i++)
            {
                var free = UiKit.Div("job", "free");
                free.Add(UiKit.Text("Free place", "item-card-sub"));
                queue.Add(free);
            }

            for (int number = unlocked + 1; number <= CraftPlaces.Max; number++)
                queue.Add(CreateLocked(number, number == unlocked + 1));

            foreach (VisualElement box in moved)
                box.AddToClassList("job-behind");
            if (moved.Count > 0)
                queue.schedule.Execute(() => moved.ForEach(box => box.RemoveFromClassList("job-behind"))).StartingIn(30);
            emptied = -1;

            bar.Add(queue);
            var side = UiKit.Div("jobs-side");
            side.Add(UiKit.Text($"{used}/{unlocked} places", "jobs-count"));
            var all = UiKit.Btn(ready > 1 ? $"Collect all ({ready})" : "Collect all", CollectAll, "btn-primary", "btn-small");
            all.name = "collect-all";
            all.SetEnabled(ready > 0);
            side.Add(all);
            bar.Add(side);
            body.Add(bar);
        }

        // A place that has to be unlocked. Only the next one can be bought, the others show what is still to come.
        VisualElement CreateLocked(int number, bool next)
        {
            var (currency, amount) = CraftPlaces.Price(number);
            var box = UiKit.Div("job", "locked");
            box.EnableInClassList("next", next);
            box.Add(UiKit.Icon(UiKit.UiIcon("ui_lock"), "job-lock"));
            var info = UiKit.Div("job-info");
            info.Add(UiKit.Text($"Place {number}", "job-name"));
            info.Add(WindowParts.Price(currency == Currency.Coins ? amount : 0, currency == Currency.Crystals ? amount : 0, Ctx.State.Wallet.CanAfford(currency, amount)));
            box.Add(info);
            if (!next)
                return box;

            var unlock = UiKit.Btn("Unlock", Unlock, "btn-small", "btn-accent", "plain");
            unlock.name = "unlock-place";
            unlock.SetEnabled(CraftPlaces.CanUnlock(Ctx.State));
            box.Add(unlock);
            return box;
        }

        void Unlock()
        {
            if (!CraftPlaces.Unlock(Ctx.State))
                return;
            Ctx.Toast($"Place {CraftPlaces.Unlocked(Ctx.State)} is yours, in both forges");
            Ctx.Host.Rebuild();
        }

        int PlaceOf(CraftJob wanted)
        {
            int place = 0;
            foreach (CraftJob job in Ctx.State.CraftJobs)
            {
                if (job == wanted)
                    return place;
                if (job.Workshop == workshop)
                    place++;
            }

            return -1;
        }

        void CollectAll()
        {
            int taken = CraftingService.CollectAll(Ctx.State, workshop, CraftingService.Now, out int left);
            if (taken > 0)
                emptied = 0;
            Ctx.Toast(left > 0 ? $"Collected {taken}, your storage is full for {left}" : $"Collected {taken}");
            Ctx.Host.Rebuild();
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
            int place = PlaceOf(job);
            CraftResult result = CraftingService.Collect(Ctx.State, job, CraftingService.Now);
            if (result == CraftResult.Ok)
                emptied = place;
            Ctx.Toast(result == CraftResult.Ok ? $"Collected {job.Item.DisplayName}" : CraftingService.Describe(result));
        }

        void Cancel(CraftJob job)
        {
            CraftingRecipe recipe = recipes != null ? recipes.For(workshop).Find(r => r.Output == job.Item) : null;
            int place = PlaceOf(job);
            CraftResult result = CraftingService.Cancel(Ctx.State, job, recipe, CraftingService.Now);
            if (result == CraftResult.Ok)
                emptied = place;
            Ctx.Toast(result == CraftResult.Ok ? "Cancelled, materials are back" : CraftingService.Describe(result));
        }

        void Craft(CraftingRecipe recipe, int batch)
        {
            CraftResult result = CraftingService.Start(Ctx.State, recipe, CraftingService.Now, batch);
            Ctx.Toast(result == CraftResult.Ok ? $"Making {recipe.Output.DisplayName}{(recipe.OutputCount * batch > 1 ? " x" + recipe.OutputCount * batch : "")}" : CraftingService.Describe(result));
        }
    }
}
