using System.Collections.Generic;
using UnityEngine;

namespace Dustline.World
{
    // Whoever and whatever the player must not see right now: everything drawn below it is switched off, its bars and
    // lamps too. OcclusionFader and FloorTracker decide, what draws something beside the body (health bars, bubbles) asks Is.
    // Hide again as long as it holds: an aim line or a new weapon that turned up since goes as well.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Unseen
    {
        sealed class Entry
        {
            public readonly List<Renderer> Renderers = new List<Renderer>();
            public readonly List<Canvas> Canvases = new List<Canvas>();
            public readonly List<Light> Lights = new List<Light>();
        }

        static readonly Dictionary<GameObject, Entry> hidden = new Dictionary<GameObject, Entry>();
        static readonly List<Renderer> renderers = new List<Renderer>();
        static readonly List<Canvas> canvases = new List<Canvas>();
        static readonly List<Light> lights = new List<Light>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => hidden.Clear();

        public static bool Is(GameObject go) => hidden.Count > 0 && go != null && hidden.ContainsKey(go);

        public static void Hide(GameObject go)
        {
            if (!hidden.TryGetValue(go, out Entry e))
                hidden[go] = e = new Entry();
            go.GetComponentsInChildren(true, renderers);
            foreach (Renderer r in renderers)
                if (!r.forceRenderingOff)
                {
                    r.forceRenderingOff = true;
                    e.Renderers.Add(r);
                }
            go.GetComponentsInChildren(true, canvases);
            foreach (Canvas c in canvases)
                if (c.enabled)
                {
                    c.enabled = false;
                    if (!e.Canvases.Contains(c))
                        e.Canvases.Add(c);
                }
            go.GetComponentsInChildren(true, lights);
            foreach (Light l in lights)
                if (l.enabled)
                {
                    l.enabled = false;
                    if (!e.Lights.Contains(l))
                        e.Lights.Add(l);
                }
        }

        // go may be destroyed already
        public static void Show(GameObject go)
        {
            if (ReferenceEquals(go, null) || !hidden.TryGetValue(go, out Entry e))
                return;
            hidden.Remove(go);
            foreach (Renderer r in e.Renderers)
                if (r != null)
                    r.forceRenderingOff = false;
            foreach (Canvas c in e.Canvases)
                if (c != null)
                    c.enabled = true;
            foreach (Light l in e.Lights)
                if (l != null)
                    l.enabled = true;
        }
    }
}
