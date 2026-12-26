using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Audio
{
    // A small pop for every tap in the UI Toolkit panels, without touching the windows: one click listener on each panel's
    // root catches all buttons. Cards and rows that can be tapped but are no buttons say so with Taps. Panels are looked up on scene load and again when a click arrives on a new
    // one (windows are built at runtime), so new panels are hooked the first time the service sees them.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UiSounds
    {
        const string TapClass = "taps";
        // closing something sounds lower than opening it
        const float ClosePitch = 0.8f;

        static readonly HashSet<IPanel> hooked = new HashSet<IPanel>();
        static float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            hooked.Clear();
            nextScan = 0f;
        }

        public static void Hook()
        {
            foreach (UIDocument doc in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                VisualElement root = doc.rootVisualElement;
                IPanel panel = root?.panel;
                if (panel == null || !hooked.Add(panel))
                    continue;
                panel.visualTree.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
            }
        }

        // Cheap re-scan, called by the service now and then.
        public static void Poll()
        {
            if (Time.unscaledTime < nextScan)
                return;
            nextScan = Time.unscaledTime + 1.5f;
            hooked.RemoveWhere(p => p == null || p.visualTree == null);
            Hook();
        }

        // Lets a card, a row or a slot that is no button sound like one.
        public static void Taps(VisualElement element) => element.AddToClassList(TapClass);

        public static void Tap(float pitch = 1f)
        {
            if (AudioService.Exists)
                AudioService.Instance.PlayFlat("ui_tap", 1f, pitch, 0.05f);
        }

        static void OnClick(ClickEvent evt)
        {
            if (!(evt.target is VisualElement element))
                return;
            for (int i = 0; i < 4 && element != null; i++, element = element.parent)
            {
                if (element is Button || element is Toggle || element.ClassListContains(TapClass))
                {
                    if (element.enabledInHierarchy)
                        Tap(element.ClassListContains("btn-close") ? ClosePitch : 1f);
                    return;
                }
            }
        }
    }
}
