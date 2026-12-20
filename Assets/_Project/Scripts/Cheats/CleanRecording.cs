using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Cheats
{
    // "Clean recording": makes the game's UI invisible without switching it off, so the touch controls keep working
    // (an element with opacity 0 still takes touches). The sticks can stay visible. Enemy health bars can be hidden.
    // Applied again twice a second while on, so UI that appears later (result screen, new enemies) is caught too.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CleanRecording
    {
        static readonly Dictionary<VisualElement, StyleFloat> hidden = new Dictionary<VisualElement, StyleFloat>();
        static readonly List<Canvas> bars = new List<Canvas>();

        public static bool On { get; private set; }
        public static bool ShowSticks { get; set; }
        public static bool HideEnemyBars { get; set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            hidden.Clear();
            bars.Clear();
            On = false;
            ShowSticks = false;
            HideEnemyBars = true;
        }

        public static void Set(bool on, UIDocument except)
        {
            if (!on)
            {
                Restore();
                On = false;
                return;
            }

            On = true;
            Apply(except);
        }

        // Hides everything of every other UIDocument except the sticks (which follow ShowSticks).
        public static void Apply(UIDocument except)
        {
            if (!On)
                return;

            foreach (UIDocument document in Object.FindObjectsByType<UIDocument>())
            {
                if (document == except || document.rootVisualElement == null)
                    continue;
                // the loading screen stays as it is
                if (document.gameObject.name == "Loading Screen")
                    continue;
                foreach (VisualElement child in document.rootVisualElement.Children())
                    Hide(child);
            }

            if (HideEnemyBars)
            {
                foreach (EnemyHealthBar bar in Object.FindObjectsByType<EnemyHealthBar>())
                {
                    foreach (Canvas canvas in bar.GetComponentsInChildren<Canvas>(true))
                    {
                        if (canvas.enabled)
                        {
                            canvas.enabled = false;
                            bars.Add(canvas);
                        }
                    }
                }
            }
        }

        // An element holding a stick is opened up, everything else goes invisible as a whole.
        static void Hide(VisualElement element)
        {
            if (element is VirtualJoystick)
            {
                SetOpacity(element, ShowSticks ? 1f : 0f);
                return;
            }

            if (element.Q<VirtualJoystick>() != null)
            {
                foreach (VisualElement child in element.Children())
                    Hide(child);
                return;
            }

            SetOpacity(element, 0f);
        }

        // Some HUD buttons set their own opacity every frame (counts, cooldowns): set it again after them (LateUpdate).
        public static void Enforce()
        {
            if (!On)
                return;
            foreach (VisualElement element in hidden.Keys)
            {
                float wanted = element is VirtualJoystick && ShowSticks ? 1f : 0f;
                if (element.style.opacity != wanted)
                    element.style.opacity = wanted;
            }
        }

        static void SetOpacity(VisualElement element, float value)
        {
            if (!hidden.ContainsKey(element))
                hidden[element] = element.style.opacity;
            element.style.opacity = value;
        }

        static void Restore()
        {
            foreach (var pair in hidden)
                if (pair.Key != null)
                    pair.Key.style.opacity = pair.Value;
            hidden.Clear();

            foreach (Canvas canvas in bars)
                if (canvas != null)
                    canvas.enabled = true;
            bars.Clear();
        }

        // Called when a scene changes: the old elements are gone.
        public static void Forget()
        {
            hidden.Clear();
            bars.Clear();
        }
    }
}
