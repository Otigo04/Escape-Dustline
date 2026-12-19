using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Money coming in: a short yellow flash, a counter with the amount and coins that fly into it.
    public static class CoinFx
    {
        const int Coins = 12;
        const float FlightSeconds = 0.55f;

        public static void Play(VisualElement layer, Vector2 from, int amount)
        {
            if (layer == null || layer.panel == null || amount <= 0)
                return;

            var flash = UiKit.Div("coin-flash");
            flash.pickingMode = PickingMode.Ignore;
            layer.Add(flash);
            flash.schedule.Execute(() => flash.AddToClassList("gone")).StartingIn(40);
            flash.schedule.Execute(() => flash.RemoveFromHierarchy()).StartingIn(460);

            var counter = UiKit.Div("coin-counter");
            counter.pickingMode = PickingMode.Ignore;
            counter.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "coin-counter-icon"));
            var value = UiKit.Text("+0", "coin-counter-value");
            counter.Add(value);
            layer.Add(counter);
            UiKit.PopIn(counter);
            UiKit.CountTo(value, 0, amount, "+{0}", 700);
            counter.schedule.Execute(() => counter.AddToClassList("gone")).StartingIn(1300);
            counter.schedule.Execute(() => counter.RemoveFromHierarchy()).StartingIn(1650);

            float width = layer.layout.width;
            var goal = new Vector2(width * 0.5f - 60f, 96f);
            for (int i = 0; i < Coins; i++)
                Fly(layer, from, goal, i * 0.035f);
        }

        static void Fly(VisualElement layer, Vector2 from, Vector2 to, float delay)
        {
            var coin = UiKit.Icon(UiKit.UiIcon("ui_coin"), "coin-flying");
            coin.pickingMode = PickingMode.Ignore;
            coin.style.opacity = 0f;
            layer.Add(coin);

            // first a little burst to the side, then in a curve to the counter
            Vector2 burst = from + Random.insideUnitCircle * 150f;
            float start = Time.unscaledTime + delay;
            IVisualElementScheduledItem step = null;
            step = coin.schedule.Execute(() =>
            {
                float t = (Time.unscaledTime - start) / FlightSeconds;
                if (t < 0f)
                    return;

                if (t >= 1f)
                {
                    step.Pause();
                    coin.RemoveFromHierarchy();
                    return;
                }

                float k = t * t * (3f - 2f * t);
                Vector2 a = Vector2.Lerp(from, burst, k);
                Vector2 b = Vector2.Lerp(burst, to, k);
                Vector2 p = Vector2.Lerp(a, b, k);
                coin.style.opacity = 1f;
                coin.style.left = p.x - 28f;
                coin.style.top = p.y - 28f;
            }).Every(16);
        }
    }
}
