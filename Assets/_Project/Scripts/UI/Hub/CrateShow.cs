using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The crate opening: the crate drops in, shakes while its glow climbs through the rarity colors, bursts, a reel of
    // rewards runs out slowly and stops on the main prize, then the other rewards flip in. The rewards are already
    // booked before this starts; this is only the show. Uses unscaled time.
    public class CrateShow : VisualElement
    {
        enum Phase { Drop, Charge, Burst, Reel, Reveal }

        const float DropSeconds = 0.8f;
        const float ChargeSeconds = 4.6f;
        const float BurstSeconds = 0.45f;
        const float ReelSeconds = 6f;
        const float CardWidth = 230f;
        const int PrizeIndex = 46;

        readonly CrateType crate;
        readonly List<CrateReward> rewards;
        readonly ItemCatalog items;
        readonly CosmeticCatalog cosmetics;
        readonly PlaceableCatalog placeables;
        readonly System.Random random = new System.Random();
        readonly Action<bool> closed;   // true: open another one

        readonly CrateGlow glow;
        readonly VisualElement box, flash, reelWindow, strip, result;
        readonly Label title, hint;

        Phase phase;
        float time, nextBeat;
        int stage;
        int lastCard = -1;
        float reelJitter;

        CrateReward Prize => rewards[rewards.Count - 1];

        public CrateShow(CrateType crate, List<CrateReward> rewards, ItemCatalog items, CosmeticCatalog cosmetics,
            PlaceableCatalog placeables, bool canAffordAnother, Action<bool> closed)
        {
            this.crate = crate;
            this.rewards = rewards;
            this.items = items;
            this.cosmetics = cosmetics;
            this.placeables = placeables;
            this.closed = closed;
            this.canAffordAnother = canAffordAnother;

            AddToClassList("crate-show");

            glow = new CrateGlow();
            glow.AddToClassList("crate-glow");
            Add(glow);

            title = UiKit.Text(crate.Name.ToUpperInvariant(), "crate-title");
            title.style.color = crate.Color;
            Add(title);

            box = UiKit.Icon(Resources.Load<Sprite>("Icons/crate_" + crate.Id), "crate-box");
            Add(box);

            hint = UiKit.Text("", "crate-hint");
            Add(hint);

            reelWindow = UiKit.Div("reel");
            strip = UiKit.Div("reel-strip");
            reelWindow.Add(strip);
            var marker = UiKit.Div("reel-marker");
            reelWindow.Add(marker);
            reelWindow.style.display = DisplayStyle.None;
            Add(reelWindow);

            result = UiKit.Div("crate-result");
            result.style.display = DisplayStyle.None;
            Add(result);

            var skip = UiKit.Btn("Skip", () => { if (phase != Phase.Reveal) Reveal(); }, "btn-small", "crate-skip");
            skip.name = "crate-skip";
            Add(skip);

            flash = UiKit.Div("crate-flash");
            flash.pickingMode = PickingMode.Ignore;
            flash.style.opacity = 0f;
            Add(flash);

            schedule.Execute(Tick).Every(16);
        }

        readonly bool canAffordAnother;
        float last = -1f;

        static void Sound(FxSynth.Sound sound, float volume = 1f, float pitch = 1f)
        {
            Camera camera = Camera.main;
            CombatFx.PlaySound(sound, camera != null ? camera.transform.position : Vector3.zero, volume, pitch);
        }

        void Tick()
        {
            float now = Time.unscaledTime;
            float dt = last < 0f ? 0f : Mathf.Min(0.05f, now - last);
            last = now;
            time += dt;

            if (flash.style.opacity.value > 0f)
                flash.style.opacity = Mathf.Max(0f, flash.style.opacity.value - dt * 2.2f);
            glow.Spin(dt);

            switch (phase)
            {
                case Phase.Drop: TickDrop(); break;
                case Phase.Charge: TickCharge(); break;
                case Phase.Burst: TickBurst(); break;
                case Phase.Reel: TickReel(); break;
            }
        }

        void Next(Phase next)
        {
            phase = next;
            time = 0f;
        }

        void TickDrop()
        {
            float t = Mathf.Clamp01(time / DropSeconds);
            // falls, lands, bounces once
            float height = t < 0.6f ? 1f - (t / 0.6f) * (t / 0.6f) : Mathf.Sin((t - 0.6f) / 0.4f * Mathf.PI) * 0.12f;
            box.style.translate = new Translate(0f, -620f * height);
            glow.Set(RarityColors.Get(Rarity.Common), 0.25f * t);
            if (t >= 1f)
            {
                Sound(FxSynth.Sound.ContainerOpen, 1f, 0.7f);
                Next(Phase.Charge);
                nextBeat = 0f;
                stage = -1;
            }
        }

        // The glow climbs one rarity at a time. Shortly before the end it teases the next one, which it may or may not reach.
        void TickCharge()
        {
            float t = Mathf.Clamp01(time / ChargeSeconds);
            int top = (int)Prize.Drop.Rarity;
            // the climb ends at 70 %, then it hangs
            int level = Mathf.Min(top, Mathf.FloorToInt(Mathf.Clamp01(t / 0.7f) * (top + 1)));
            bool tease = t > 0.78f && t < 0.93f && top < (int)Rarity.Legendary && Mathf.Repeat(t * 22f, 1f) < 0.5f;
            var rarity = (Rarity)(tease ? level + 1 : level);

            if (level != stage)
            {
                stage = level;
                Audio.Sfx.PlayFlat("crate_reveal", 0.9f, 0.8f + 0.12f * level);
                flash.style.backgroundColor = RarityColors.Get((Rarity)level);
                flash.style.opacity = 0.35f;
                UiKit.Bump(box);
            }

            float power = 0.25f + 0.75f * t;
            glow.Set(RarityColors.Get(rarity), power);
            float shake = 4f + 26f * t * t;
            box.style.translate = new Translate(UnityEngine.Random.Range(-shake, shake), UnityEngine.Random.Range(-shake, shake) * 0.4f);
            box.style.rotate = new Rotate(UnityEngine.Random.Range(-shake, shake) * 0.25f);
            float grow = 1f + 0.22f * t + 0.03f * Mathf.Sin(time * (8f + 18f * t));
            box.style.scale = new Scale(new Vector2(grow, grow));
            hint.text = t < 0.35f ? "..." : t < 0.7f ? "Something is in there..." : "COME ON...";

            if (time >= nextBeat)
            {
                nextBeat = time + Mathf.Lerp(0.6f, 0.16f, t);
                Sound(FxSynth.Sound.Heartbeat, 0.5f + 0.5f * t, 1f + 0.4f * t);
            }

            if (t >= 1f)
            {
                Next(Phase.Burst);
                Sound(FxSynth.Sound.Explosion, 0.7f, 1.3f);
                flash.style.backgroundColor = Color.white;
                flash.style.opacity = 1f;
                hint.text = string.Empty;
            }
        }

        void TickBurst()
        {
            float t = Mathf.Clamp01(time / BurstSeconds);
            box.style.scale = new Scale(Vector2.one * (1.3f + 1.4f * t));
            box.style.opacity = 1f - t;
            if (t >= 1f)
                BuildReel();
        }

        void BuildReel()
        {
            Next(Phase.Reel);
            box.style.display = DisplayStyle.None;
            reelWindow.style.display = DisplayStyle.Flex;
            glow.Set(crate.Color, 0.35f);
            reelJitter = ((float)random.NextDouble() - 0.5f) * CardWidth * 0.7f;

            strip.Clear();
            for (int i = 0; i < PrizeIndex + 6; i++)
            {
                CrateReward shown;
                if (i == PrizeIndex)
                    shown = Prize;
                else if (i == PrizeIndex + 1 || i == PrizeIndex - 2)
                    shown = Crates.Pick(crate, random, Rarity.Epic);   // so close
                else
                    shown = Crates.Pick(crate, random, Rarity.Common);
                strip.Add(Card(shown, "reel-card"));
            }
        }

        void TickReel()
        {
            float t = Mathf.Clamp01(time / ReelSeconds);
            // fast start, very long crawl at the end
            float eased = 1f - Mathf.Pow(1f - t, 4.2f);
            float width = reelWindow.layout.width;
            if (float.IsNaN(width) || width <= 0f)
                return;

            float target = PrizeIndex * CardWidth + CardWidth * 0.5f + reelJitter;
            float position = Mathf.Lerp(CardWidth * 0.5f, target, eased);
            strip.style.translate = new Translate(width * 0.5f - position, 0f);

            int card = Mathf.FloorToInt(position / CardWidth);
            if (card != lastCard)
            {
                lastCard = card;
                Sound(FxSynth.Sound.Casing, 0.8f, 1.1f + 0.3f * (1f - t));
                if (card >= 0 && card < strip.childCount)
                    UiKit.Bump(strip[card]);
            }

            if (time >= ReelSeconds + 0.7f)
                Reveal();
        }

        void Reveal()
        {
            Next(Phase.Reveal);
            box.style.display = DisplayStyle.None;
            reelWindow.style.display = DisplayStyle.None;
            hint.text = string.Empty;
            this.Q("crate-skip").style.display = DisplayStyle.None;
            title.style.display = DisplayStyle.None;

            CrateReward prize = Prize;
            Color color = RarityColors.Get(prize.Drop.Rarity);
            glow.Set(color, 1f);
            flash.style.backgroundColor = color;
            flash.style.opacity = 0.85f;
            Sound(FxSynth.Sound.Streak, 1f, 0.9f + 0.1f * (int)prize.Drop.Rarity);

            result.Clear();
            result.style.display = DisplayStyle.Flex;

            var label = UiKit.Text(prize.Drop.Rarity.ToString().ToUpperInvariant() + "!", "crate-rarity");
            label.style.color = color;
            result.Add(label);

            var row = UiKit.Div("crate-cards");
            var big = Card(prize, "prize-card");
            row.Add(big);
            UiKit.PopIn(big, 100);
            result.Add(row);

            var extras = UiKit.Div("crate-cards");
            for (int i = rewards.Count - 2; i >= 0; i--)
            {
                var small = Card(rewards[i], "reel-card");
                small.style.display = DisplayStyle.None;
                extras.Add(small);
                long delay = 900 + 700 * (rewards.Count - 2 - i);
                small.schedule.Execute(() =>
                {
                    small.style.display = DisplayStyle.Flex;
                    UiKit.PopIn(small);
                    Audio.Sfx.PlayFlat("crate_reveal");
                }).StartingIn(delay);
            }

            result.Add(extras);

            var buttons = UiKit.Div("crate-cards");
            buttons.Add(UiKit.Btn("Collect", () => closed(false), "btn-primary", "btn-big"));
            var again = UiKit.Btn($"Again ({crate.Price} crystals)", () => closed(true), "btn-accent", "btn-big");
            again.SetEnabled(canAffordAnother);
            buttons.Add(again);
            result.Add(buttons);
        }

        VisualElement Card(CrateReward reward, string cls)
        {
            var card = UiKit.Div(cls);
            Color color = RarityColors.Get(reward.Drop.Rarity);
            card.style.borderTopColor = card.style.borderBottomColor = card.style.borderLeftColor = card.style.borderRightColor = color;
            card.style.backgroundColor = Color.Lerp(new Color(0.11f, 0.09f, 0.08f), color, 0.22f);

            (string name, Sprite icon) = Describe(reward);
            card.Add(UiKit.Icon(icon, "card-icon"));
            card.Add(UiKit.Text(name, "card-name"));
            return card;
        }

        (string, Sprite) Describe(CrateReward reward)
        {
            CrateDrop drop = reward.Drop;
            switch (drop.Kind)
            {
                case CrateRewardKind.Coins:
                    return ($"{reward.Count} coins", UiKit.UiIcon("ui_coin"));
                case CrateRewardKind.Cosmetic:
                    CosmeticDefinition c = null;
                    cosmetics?.TryGet(drop.Id, out c);
                    return (c != null ? c.DisplayName : drop.Id, Resources.Load<Sprite>("Icons/" + drop.Id) ?? UiKit.UiIcon("ui_look"));
                case CrateRewardKind.Decoration:
                    PlaceableDefinition d = null;
                    placeables?.TryGetDefinition(drop.Id, out d);
                    return (d != null ? d.DisplayName : drop.Id, Resources.Load<Sprite>("Icons/deco_" + drop.Id));
                default:
                    ItemDefinition item = null;
                    items?.TryGet(drop.Id, out item);
                    string name = item != null ? item.DisplayName : drop.Id;
                    return (reward.Count > 1 ? $"{reward.Count}x {name}" : name, item != null ? item.Icon : null);
            }
        }
    }

    // Soft light and turning rays behind the crate.
    public class CrateGlow : VisualElement
    {
        Color color = Color.white;
        float power;
        float angle;

        public CrateGlow()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(Color newColor, float newPower)
        {
            color = newColor;
            power = Mathf.Clamp01(newPower);
        }

        public void Spin(float dt)
        {
            angle = (angle + dt * (12f + 90f * power * power)) % 360f;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            var c = new Vector2(contentRect.width * 0.5f, contentRect.height * 0.5f);
            float reach = Mathf.Max(contentRect.width, contentRect.height);

            const int rays = 14;
            p.fillColor = new Color(color.r, color.g, color.b, 0.16f * power);
            for (int i = 0; i < rays; i++)
            {
                float a = angle + i * 360f / rays;
                p.BeginPath();
                p.MoveTo(c);
                p.Arc(c, reach, a, a + 360f / rays * 0.45f);
                p.ClosePath();
                p.Fill();
            }

            // stacked discs make a soft halo
            for (int i = 6; i > 0; i--)
            {
                p.fillColor = new Color(color.r, color.g, color.b, 0.075f * power);
                p.BeginPath();
                p.Arc(c, 70f + i * 55f * (0.5f + power * 0.5f), 0f, 360f);
                p.Fill();
            }
        }
    }
}
