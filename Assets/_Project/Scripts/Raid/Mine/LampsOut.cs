using UnityEngine;

namespace Dustline.Raid
{
    // Lamps out: for 45 s every lamp of the mine is dark (MineGloom), only crystals, mushrooms and the own flashlight shine.
    public sealed class LampsOut
    {
        public const float Seconds = 45f, Dark = 0.9f;
        const float FlickerIn = 1.2f, FlickerOut = 1.6f;
        const string Wish = "lamps_out";

        float t;

        public bool Running { get; private set; }
        public float Left => Running ? Mathf.Max(0f, Seconds - t) : 0f;

        // How dark it wants to be after t seconds: a flicker, dark, a flicker, as before.
        public static float Amount(float t)
        {
            if (t < 0f || t >= Seconds)
                return 0f;
            if (t < FlickerIn)
                return Dark * Flicker(t / FlickerIn);
            float left = Seconds - t;
            return left < FlickerOut ? Dark * Flicker(left / FlickerOut) : Dark;
        }

        // 0 to 1 with two falls back
        static float Flicker(float u) => u < 0.2f ? 0.55f : u < 0.4f ? 0.1f : u < 0.6f ? 0.8f : u < 0.75f ? 0.3f : 1f;

        public void Begin()
        {
            t = 0f;
            Running = true;
            Audio.Sfx.PlayFlat(MineSounds.LampsOut);
        }

        public void Tick(float dt)
        {
            if (!Running)
                return;
            t += dt;
            MineGloom.Ask(Wish, Amount(t));
            if (t < Seconds)
                return;
            Stop();
            Audio.Sfx.PlayFlat(MineSounds.LampsOn);
        }

        // Whatever happened: the light comes back.
        public void Stop()
        {
            Running = false;
            MineGloom.Ask(Wish, 0f);
        }
    }
}
