using System.Collections.Generic;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The end of a raid as a small show: the loot appears piece by piece with the best last, the value counts up, records
    // get a stamp, the XP bar runs. Everything has its place from the start, so nothing jumps. A tap finishes the show;
    // the Continue button works at any time. Uses unscaled time.
    public class RaidResultShow : VisualElement
    {
        // two rows of nine
        const int MaxTiles = 18;
        const float XpSeconds = 1.3f;

        readonly RaidResult result;
        readonly bool extracted;
        readonly List<VisualElement> tiles = new List<VisualElement>();
        readonly List<ItemStack> shown = new List<ItemStack>();
        readonly VisualElement flash, xpFill, lootRecord, killRecord;
        readonly Label lootLabel, xpLabel, levelLabel;
        readonly float[] times;
        readonly float xpStart;

        float time, last = -1f;
        int next;
        float value, valueTarget;
        int level;
        bool recordsShown, done;

        public bool Done => done;

        // Extra lines between the numbers and the items (quests, next goal).
        public VisualElement Middle { get; }

        public RaidResultShow(RaidResult result, string title, string subtitle, System.Action onContinue, System.Action onReport = null)
        {
            this.result = result;
            extracted = result.Outcome == RaidState.Extracted;
            AddToClassList("result");

            flash = UiKit.Div("crate-flash");
            flash.pickingMode = PickingMode.Ignore;
            flash.style.opacity = 0f;
            Add(flash);

            var head = UiKit.Text(title, "result-title");
            head.style.color = extracted ? new Color(0.4f, 0.9f, 0.5f) : new Color(0.95f, 0.3f, 0.3f);
            Add(head);
            UiKit.PopIn(head);
            Add(UiKit.Text(subtitle, "result-sub"));

            var numbers = UiKit.Div("result-numbers");
            if (extracted)
                (lootLabel, lootRecord) = Number(numbers, "LOOT VALUE", "0 c");
            (_, killRecord) = Number(numbers, result.Kills == 1 ? "KILL" : "KILLS", result.Kills.ToString());
            Add(numbers);

            var xp = UiKit.Div("result-xp");
            levelLabel = UiKit.Text("", "result-level");
            var track = UiKit.Div("bar-track", "tall", "result-xp-track");
            xpFill = UiKit.Div("bar-fill", "xp", "result-xp-fill");
            track.Add(xpFill);
            xpLabel = UiKit.Text("", "result-xp-gain");
            xp.Add(levelLabel);
            xp.Add(track);
            xp.Add(xpLabel);
            Add(xp);

            Middle = UiKit.Div("result-middle");
            Add(Middle);

            shown.AddRange(StorageWindow.Group(new List<ItemStack>(result.Items)));
            RaidShowMath.SortForShow(shown);
            Add(BuildItems());

            var button = UiKit.Btn("Continue", onContinue, "btn-primary", "btn-big");
            button.name = "result-continue";
            Add(button);
            if (onReport != null)
            {
                var report = UiKit.Btn("Report a bug", onReport, "btn-small");
                report.name = "result-report";
                report.style.position = Position.Absolute;
                report.style.right = 24f;
                report.style.bottom = 24f;
                Add(report);
            }

            var rarities = new List<Rarity>();
            foreach (ItemStack stack in shown)
                rarities.Add(stack.Item.Rarity);
            times = RaidShowMath.Times(rarities);
            xpStart = (times.Length > 0 ? times[times.Length - 1] : RaidShowMath.FirstItem) + 0.5f;

            level = result.LevelBefore;
            ShowXp(0f);
            // what is lost needs no show
            if (!extracted)
                while (next < tiles.Count)
                    Reveal(false);

            RegisterCallback<PointerDownEvent>(e =>
            {
                if (!(e.target is Button))
                    Finish();
            });
            schedule.Execute(Tick).Every(16).Until(() => done);
        }

        static (Label, VisualElement) Number(VisualElement parent, string caption, string text)
        {
            var box = UiKit.Div("result-number");
            box.Add(UiKit.Text(caption, "result-number-caption"));
            var label = UiKit.Text(text, "result-number-value");
            box.Add(label);
            var record = UiKit.Text("NEW RECORD!", "result-record");
            record.AddToClassList("pop");
            box.Add(record);
            parent.Add(box);
            return (label, record);
        }

        VisualElement BuildItems()
        {
            var items = UiKit.Div("result-items");
            // too many: the cheapest ones share one tile
            int hidden = shown.Count > MaxTiles ? shown.Count - (MaxTiles - 1) : 0;
            for (int i = 0; i < shown.Count; i++)
            {
                if (hidden > 0 && i > 0 && i < hidden)
                {
                    tiles.Add(tiles[0]);
                    continue;
                }

                var tile = UiKit.Div("result-item", "pop");
                if (hidden > 0 && i == 0)
                    tile.Add(UiKit.Text($"+{hidden}", "result-item-more"));
                else
                {
                    ItemStack stack = shown[i];
                    Color rarity = RarityColors.Get(stack.Item.Rarity);
                    tile.style.borderTopColor = tile.style.borderBottomColor = tile.style.borderLeftColor = tile.style.borderRightColor = rarity;
                    tile.Add(UiKit.ItemIcon(stack.Item, "result-item-icon"));
                    if (stack.Count > 1)
                        tile.Add(UiKit.Text(stack.Count.ToString(), "result-item-count"));
                    if (!extracted)
                        tile.AddToClassList("lost");
                }
                tiles.Add(tile);
                items.Add(tile);
            }
            return items;
        }

        void Tick()
        {
            float now = Time.unscaledTime;
            float dt = last < 0f ? 0f : Mathf.Min(0.05f, now - last);
            last = now;
            Advance(dt);
        }

        // One step of the show. Public for tests, which have no running clock.
        public void Advance(float dt)
        {
            time += dt;

            if (flash.style.opacity.value > 0f)
                flash.style.opacity = Mathf.Max(0f, flash.style.opacity.value - dt * 1.6f);

            while (next < tiles.Count && time >= times[next])
                Reveal(true);

            if (extracted)
            {
                // loot from the safe container has no tile, the total catches up at the end
                if (next >= tiles.Count)
                    valueTarget = result.LootValue;
                value = Mathf.MoveTowards(value, valueTarget, Mathf.Max(30f, Mathf.Abs(valueTarget - value) * 9f) * dt);
                lootLabel.text = $"{Mathf.RoundToInt(value)} c";
            }

            if (time < xpStart)
                return;

            if (!recordsShown)
                ShowRecords(true);
            float k = Mathf.Clamp01((time - xpStart) / XpSeconds);
            ShowXp(1f - (1f - k) * (1f - k));
            if (k >= 1f && flash.style.opacity.value <= 0f && Mathf.Approximately(value, valueTarget))
                done = true;
        }

        void Reveal(bool loud)
        {
            ItemStack stack = shown[next];
            VisualElement tile = tiles[next];
            next++;
            tile.RemoveFromClassList("pop");
            if (extracted && !stack.Item.IsSupply)
                valueTarget = Mathf.Min(result.LootValue, valueTarget + (float)stack.Item.SellValue * stack.Count);
            if (!loud)
                return;

            int rarity = (int)stack.Item.Rarity;
            Sound(FxSynth.Sound.Reveal, 0.6f, 0.85f + 0.09f * rarity);
            if (stack.Item.Rarity < Rarity.Epic)
                return;
            flash.style.backgroundColor = RarityColors.Get(stack.Item.Rarity);
            flash.style.opacity = 0.2f + 0.05f * rarity;
            UiKit.Bump(tile);
        }

        void ShowRecords(bool loud)
        {
            recordsShown = true;
            if (result.LootRecord)
                lootRecord?.RemoveFromClassList("pop");
            if (result.KillRecord)
                killRecord.RemoveFromClassList("pop");
            if (loud && (result.LootRecord || result.KillRecord))
                Sound(FxSynth.Sound.Streak, 1f, 1f);
        }

        void ShowXp(float share)
        {
            int gained = Mathf.RoundToInt(result.XpEarned * share);
            (int now, int xp, int toNext) = RaidShowMath.XpAt(result.LevelBefore, result.XpBefore, gained);
            xpFill.style.width = Length.Percent(toNext > 0 ? xp * 100f / toNext : 100f);
            levelLabel.text = $"LEVEL {now}";
            if (now == level)
            {
                xpLabel.text = now > result.LevelBefore ? $"LEVEL UP!  +{gained} XP" : $"+{gained} XP";
                return;
            }

            level = now;
            xpLabel.text = $"LEVEL UP!  +{gained} XP";
            xpLabel.AddToClassList("level-up");
            UiKit.Bump(levelLabel);
            flash.style.backgroundColor = new Color(0.47f, 0.78f, 1f);
            flash.style.opacity = 0.3f;
            Sound(FxSynth.Sound.Streak, 1f, 1.15f);
        }

        // Jumps to the end.
        void Finish()
        {
            if (done)
                return;
            while (next < tiles.Count)
                Reveal(false);
            if (extracted)
            {
                value = valueTarget = result.LootValue;
                lootLabel.text = $"{result.LootValue} c";
            }
            if (!recordsShown)
                ShowRecords(false);
            ShowXp(1f);
            flash.style.opacity = 0f;
            done = true;
        }

        static void Sound(FxSynth.Sound sound, float volume, float pitch)
        {
            Camera camera = Camera.main;
            if (camera != null)
                CombatFx.PlaySound(sound, camera.transform.position, volume, pitch);
        }
    }
}
