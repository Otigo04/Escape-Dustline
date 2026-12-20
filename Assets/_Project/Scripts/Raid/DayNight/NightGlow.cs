using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Makes an enemy, container or loot item glow faintly in its own colours at night, so it can be found in the dark.
    // Works on its own copies of the materials (shared materials such as the Suburbs palette are never touched), and
    // only while it is dark: by day the renderers get their shared materials back and the copies are freed.
    // Updates when the darkness changes (about once per game minute), not every frame.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class NightGlow : MonoBehaviour
    {
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        const string GhostShaderName = "Dustline/Ghost";
        static readonly HashSet<Shader> warned = new HashSet<Shader>();

        NightGlowKind kind;
        Color tint = Color.white;
        // our copy -> the shared material it was made from
        readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<Material> slotBuffer = new List<Material>();
        bool pendingFirstRefresh;

        public static NightGlow Attach(GameObject target, NightGlowKind kind, Color tint)
        {
            NightGlow glow = target.GetComponent<NightGlow>();
            if (glow == null)
                glow = target.AddComponent<NightGlow>();
            glow.kind = kind;
            glow.tint = tint;
            glow.Refresh(DayNightCycle.CurrentDarkness);
            glow.pendingFirstRefresh = true;
            return glow;
        }

        void OnEnable()
        {
            DayNightCycle.DarknessChanged += Refresh;
            pendingFirstRefresh = true;
        }

        void OnDisable() => DayNightCycle.DarknessChanged -= Refresh;

        void LateUpdate()
        {
            if (!pendingFirstRefresh)
                return;
            pendingFirstRefresh = false;
            Refresh(DayNightCycle.CurrentDarkness);
        }

        void OnDestroy()
        {
            foreach (Material copy in copies.Keys)
                Destroy(copy);
            copies.Clear();
        }

        void Refresh(float darkness)
        {
            float strength = NightGlowStrength.For(kind, darkness);
            bool night = strength > 0.001f;
            // by day with nothing to give back there is nothing to do
            if (!night && copies.Count == 0)
                return;

            // collected every time: loot swaps its placeholder for a model, characters get baked, both after Attach
            GetComponentsInChildren(true, renderers);
            foreach (Renderer r in renderers)
            {
                // skip special renderers always
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer)
                    continue;

                // night: skip disabled or inactive renderers before touching their materials
                // (by day they are still visited, so copies are restored and freed)
                if (night && (!r.enabled || !r.gameObject.activeInHierarchy))
                    continue;

                r.GetSharedMaterials(slotBuffer);
                Material[] slots = null;
                for (int i = 0; i < slotBuffer.Count; i++)
                {
                    Material m = slotBuffer[i];
                    if (m == null)
                        continue;

                    bool ours = copies.TryGetValue(m, out Material shared);
                    if (!night)
                    {
                        // day: back to the shared material, free the copy
                        if (ours)
                        {
                            slots ??= slotBuffer.ToArray();
                            slots[i] = shared;
                            copies.Remove(m);
                            Destroy(m);
                        }

                        continue;
                    }

                    if (!ours)
                    {
                        if (!m.HasProperty(EmissionColorId))
                        {
                            Warn(m);
                            continue;
                        }

                        var copy = new Material(m) { name = m.name + " (Night Glow)" };
                        copies[copy] = m;
                        slots ??= slotBuffer.ToArray();
                        slots[i] = copy;
                        m = copy;
                    }

                    SetEmission(m, strength);
                }

                // the array is only built, and assigned, when a slot actually changed
                if (slots != null)
                    r.sharedMaterials = slots;
            }
        }

        // glows in its own colours: the base texture doubles as the emission map
        void SetEmission(Material m, float strength)
        {
            Texture baseMap = m.HasProperty(BaseMapId) ? m.GetTexture(BaseMapId) : null;
            Color baseColor = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (baseMap != null && m.HasProperty(EmissionMapId))
                m.SetTexture(EmissionMapId, baseMap);
            m.SetColor(EmissionColorId, tint * baseColor * strength);
        }

        static void Warn(Material m)
        {
            // the occlusion fader swaps in its ghost shader on purpose, no need to warn about it
            if (m.shader != null && m.shader.name != GhostShaderName && warned.Add(m.shader))
                Debug.LogWarning($"Night Glow: shader {m.shader.name} has no emission, skipped.");
        }
    }
}
