using UnityEngine;

namespace Dustline.Core
{
    // Short, weak buzzes of the phone, on purpose only for the rare big moments: a heavy hit, a boss that falls, the own
    // death. Never for shots, loot or buttons. There is a long pause between two of them, whatever happens.
    public static class Haptics
    {
        public enum Moment { HeavyHit, BossDown, Death }

        // a hit for this share of the full health is heavy
        public const float HeavyShare = 0.3f;
        // seconds of peace after a buzz; the own death may cut in
        public const float Pause = 25f;

        static float last = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init() => last = float.NegativeInfinity;

        public static bool IsHeavy(float damage, float maxHealth) => maxHealth > 0f && damage / maxHealth >= HeavyShare;

        public static bool Allowed(Moment moment, float now, float lastAt, bool enabled) =>
            enabled && (moment == Moment.Death ? now - lastAt > 1f : now - lastAt >= Pause);

        // Milliseconds and strength (1 to 255) on Android.
        public static (int ms, int strength) Shape(Moment moment)
        {
            switch (moment)
            {
                case Moment.BossDown: return (35, 70);
                case Moment.Death: return (45, 80);
                default: return (20, 55);
            }
        }

        public static void Play(Moment moment)
        {
            float now = Time.unscaledTime;
            if (!Allowed(moment, now, last, Save.GameSession.Current?.Settings.vibration ?? false))
                return;
            last = now;
            Buzz(moment);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void Buzz(Moment moment)
        {
            (int ms, int strength) = Shape(moment);
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null || !vibrator.Call<bool>("hasVibrator"))
                    return;
                using var effects = new AndroidJavaClass("android.os.VibrationEffect");
                // a phone that only knows on and off gets an even shorter one
                bool fine = vibrator.Call<bool>("hasAmplitudeControl");
                using var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", (long)(fine ? ms : ms / 2), fine ? strength : -1);
                vibrator.Call("vibrate", effect);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning($"No vibration: {e.Message}");
            }
        }

        // Never called: Unity adds the VIBRATE permission to the manifest because this line exists.
        [UnityEngine.Scripting.Preserve]
        static void AskForPermission() => Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void DustlineHapticTap(int strong);

        static void Buzz(Moment moment) => DustlineHapticTap(moment == Moment.HeavyHit ? 0 : 1);
#else
        static void Buzz(Moment moment) { }
#endif
    }
}
