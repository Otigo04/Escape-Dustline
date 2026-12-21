using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The magazine: weapon picture, rounds in the magazine (big), rounds in the backpack (small) and a row of cartridges that
    // empties shot by shot. While reloading the row is a bar that fills. Takes no touches. Texts and drawing change only
    // when a number does, so a quiet frame costs nothing.
    public class AmmoDisplay : VisualElement
    {
        public enum State
        {
            Normal,
            Low,
            Reloading,
            Empty
        }

        // More rounds than this and one cartridge stands for several.
        public const int MaxPips = 30;
        const float PulseSeconds = 0.9f;
        const float PipGap = 3f, MaxPipWidth = 14f;

        static readonly Color Brass = new Color(0.95f, 0.79f, 0.3f);
        static readonly Color Alarm = new Color(1f, 0.42f, 0.32f);
        static readonly Color Spent = new Color(1f, 1f, 1f, 0.13f);

        readonly VisualElement icon, count, pips, reloadTrack, reloadFill;
        readonly Label mag, reserve;

        State state = (State)(-1);
        Sprite sprite;
        int shownMag = -1, shownSize = -1, shownReserve = -1;
        float pulse;

        public AmmoDisplay()
        {
            name = "ammo-display";
            AddToClassList("hud-ammo");
            pickingMode = PickingMode.Ignore;
            style.width = RaidHudLayout.AmmoWidth;
            style.height = RaidHudLayout.AmmoHeight;
            style.right = RaidHudLayout.AmmoRight;
            style.bottom = RaidHudLayout.AmmoBottom;

            var row = Part("hud-ammo-row");
            icon = UiKit.Icon(null, "hud-ammo-icon");
            count = Part("hud-ammo-count");
            mag = UiKit.Text("", "hud-ammo-mag");
            mag.name = "ammo-magazine";
            reserve = UiKit.Text("", "hud-ammo-reserve");
            reserve.name = "ammo-reserve";
            count.Add(mag);
            count.Add(reserve);
            row.Add(icon);
            row.Add(count);
            Add(row);

            var strip = Part("hud-ammo-strip");
            pips = Part("hud-ammo-pips");
            pips.generateVisualContent += DrawPips;
            strip.Add(pips);
            reloadTrack = Part("hud-ammo-track");
            reloadFill = Part("hud-ammo-fill");
            reloadTrack.Add(reloadFill);
            strip.Add(reloadTrack);
            Add(strip);
        }

        static VisualElement Part(string className)
        {
            VisualElement e = UiKit.Div(className);
            e.pickingMode = PickingMode.Ignore;
            return e;
        }

        // A quarter of the magazine left (or none) is low, nothing left anywhere is empty.
        public static State StateOf(int magazine, int size, int reserveRounds, bool reloading)
        {
            if (reloading)
                return State.Reloading;
            if (magazine <= 0 && reserveRounds <= 0)
                return State.Empty;
            return magazine <= Mathf.Max(1, size / 4) ? State.Low : State.Normal;
        }

        static int RoundsPerPip(int size) => (Mathf.Max(1, size) + MaxPips - 1) / MaxPips;

        public static int PipCount(int size)
        {
            int per = RoundsPerPip(size);
            return (Mathf.Max(1, size) + per - 1) / per;
        }

        // The last cartridge stays until its last round is fired.
        public static int PipsFull(int magazine, int size)
        {
            int per = RoundsPerPip(size);
            return Mathf.Clamp((magazine + per - 1) / per, 0, PipCount(size));
        }

        public void SetWeapon(Sprite weapon)
        {
            if (weapon == sprite)
                return;

            sprite = weapon;
            icon.style.backgroundImage = weapon != null ? new StyleBackground(weapon) : new StyleBackground(StyleKeyword.None);
        }

        public void Set(int magazine, int size, int reserveRounds, bool reloading, float progress)
        {
            State next = StateOf(magazine, size, reserveRounds, reloading);
            bool changed = next != state;
            if (changed)
            {
                // a short pulse when it gets low, then only the colour stays
                if (next == State.Low || next == State.Empty)
                    pulse = PulseSeconds;
                state = next;
                EnableInClassList("low", next == State.Low);
                EnableInClassList("reloading", next == State.Reloading);
                EnableInClassList("empty", next == State.Empty);
                reloadTrack.style.display = reloading ? DisplayStyle.Flex : DisplayStyle.None;
                pips.style.display = reloading ? DisplayStyle.None : DisplayStyle.Flex;
            }

            if (changed || magazine != shownMag || size != shownSize)
            {
                shownMag = magazine;
                shownSize = size;
                mag.text = next == State.Reloading ? "RELOAD" : next == State.Empty ? "NO AMMO" : magazine.ToString();
                pips.MarkDirtyRepaint();
            }

            if (changed || reserveRounds != shownReserve)
            {
                shownReserve = reserveRounds;
                reserve.text = next == State.Empty ? "" : "/ " + reserveRounds;
            }

            if (reloading)
                reloadFill.style.width = Length.Percent(Mathf.Clamp01(progress) * 100f);
        }

        public void Tick(float dt)
        {
            if (pulse <= 0f)
                return;

            pulse = Mathf.Max(0f, pulse - dt);
            // three beats that die down
            float beat = Mathf.Abs(Mathf.Sin(pulse / PulseSeconds * Mathf.PI * 3f)) * (pulse / PulseSeconds);
            float scale = 1f + 0.16f * beat;
            count.style.scale = new Scale(new Vector2(scale, scale));
        }

        void DrawPips(MeshGenerationContext context)
        {
            if (shownSize <= 0)
                return;

            Rect r = pips.contentRect;
            int total = PipCount(shownSize), full = PipsFull(shownMag, shownSize);
            float width = Mathf.Min(MaxPipWidth, (r.width - PipGap * (total - 1)) / total);
            Painter2D p = context.painter2D;
            Cartridges(p, r, width, full, total, Spent);
            Cartridges(p, r, width, 0, full, state == State.Low ? Alarm : Brass);
        }

        // Upright cartridges with a pointed tip, all of one colour in one path.
        static void Cartridges(Painter2D p, Rect r, float width, int from, int to, Color color)
        {
            if (from >= to)
                return;

            float tip = Mathf.Min(r.height * 0.4f, width);
            p.fillColor = color;
            p.BeginPath();
            for (int i = from; i < to; i++)
            {
                float x = r.x + i * (width + PipGap);
                p.MoveTo(new Vector2(x, r.yMax));
                p.LineTo(new Vector2(x, r.y + tip));
                p.LineTo(new Vector2(x + width * 0.3f, r.y));
                p.LineTo(new Vector2(x + width * 0.7f, r.y));
                p.LineTo(new Vector2(x + width, r.y + tip));
                p.LineTo(new Vector2(x + width, r.yMax));
                p.ClosePath();
            }

            p.Fill();
        }
    }
}
