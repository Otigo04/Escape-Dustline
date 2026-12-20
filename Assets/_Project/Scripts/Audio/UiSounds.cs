using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Audio
{
    // A very soft tick for every button press in the UI Toolkit panels, without touching the windows: one click listener
    // on each panel's root catches all buttons. Panels are looked up on scene load and again when a click arrives on a new
    // one (windows are built at runtime), so new panels are hooked the first time the service sees them.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UiSounds
    {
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

        static void OnClick(ClickEvent evt)
        {
            if (!(evt.target is VisualElement element))
                return;
            for (int i = 0; i < 4 && element != null; i++, element = element.parent)
            {
                if (element is Button || element is Toggle)
                {
                    if (element.enabledInHierarchy && AudioService.Exists)
                        AudioService.Instance.PlayFlat("ui_tap", 1f, 1f, 0.05f);
                    return;
                }
            }
        }
    }
}
