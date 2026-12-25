using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The crop duster: flies over the map once and lets a crate go over a field. It comes down on a parachute, flattens the
    // crop under it, and red smoke marks the place for a while.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SupplyPlane : MonoBehaviour
    {
        public const float FlySpeed = 26f, FlyHeight = 10f;
        // from the banner to the drop
        public const float Lead = 5f;
        public const float FallSeconds = 4f, SmokeSeconds = 75f;
        public const float FlatRadius = 2.4f;
        const float Noise = 24f;

        // the crates somebody called in this raid; they stay on the map until they are empty (MinimapView)
        static readonly List<LootContainer> called = new List<LootContainer>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => called.Clear();

        // The place of the called crate with this number, false when there is none or nothing is left in it. Also on its way down.
        public static bool CalledAt(int number, out Vector3 at)
        {
            at = default;
            if (number >= called.Count || called[number] == null || !called[number].HasLootLeft)
                return false;
            at = called[number].transform.position;
            at.y = 0f;
            return true;
        }

        Transform plane, propeller, canopy, crate;
        WarnMark mark;
        Vector3 target, way;
        ParticleSystem smoke;
        float started;
        bool landed;

        public static float Seconds => Lead + FallSeconds + SmokeSeconds;

        // Null when the map has no crate to copy. plain: a supply crate with what such a crate holds, nothing on top
        // (MapLife, where anybody can call the plane).
        public static SupplyPlane Create(EventLoot loot, Vector3 at, bool plain = false)
        {
            LootContainer box = loot.Make(plain ? EventLoot.Crate : EventLoot.Weapons, at + Vector3.up * FlyHeight, Quaternion.Euler(0f, 30f, 0f), null);
            if (box == null)
                return null;
            if (plain)
                box.SetBonus(null, 0, 0);
            if (plain)
            {
                called.RemoveAll(old => old == null || !old.HasLootLeft);
                called.Add(box);
            }
            var go = new GameObject("Supply Plane");
            var made = go.AddComponent<SupplyPlane>();
            made.target = at;
            made.crate = box.transform;
            box.gameObject.SetActive(false);
            made.Build();
            return made;
        }

        void Build()
        {
            started = Time.time;
            // against the wind, over the drop at the right moment
            Vector2 wind = Wheat.WindDirection;
            way = new Vector3(-wind.x, 0f, -wind.y);
            plane = new GameObject("Plane").transform;
            plane.SetParent(transform, false);
            plane.rotation = Quaternion.LookRotation(way);
            HarvestContent content = HarvestContent.Load();
            if (content != null && content.cropDuster != null)
            {
                Transform model = Instantiate(content.cropDuster, plane).transform;
                model.localPosition = Vector3.zero;
                HazardParts.DropColliders(model);
                foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
                {
                    part.renderingLayerMask |= NightFill.FillLayer;
                    if (part.name.StartsWith("COL_", System.StringComparison.Ordinal))
                        part.enabled = false;
                }
                propeller = HazardParts.Find(model, "Anim_Prop");
            }
            else
            {
                HazardParts.Box(plane, "Hull", new Vector3(0f, 1.2f, 0f), new Vector3(1f, 1.1f, 7f), HazardParts.Yellow);
                HazardParts.Box(plane, "Wing", new Vector3(0f, 0.8f, 1f), new Vector3(10.5f, 0.12f, 1.5f), HazardParts.Red);
                HazardParts.Box(plane, "Wing Top", new Vector3(0f, 2.3f, 1f), new Vector3(10.5f, 0.12f, 1.5f), HazardParts.Red);
                propeller = HazardParts.Box(plane, "Propeller", new Vector3(0f, 1.2f, 3.6f), new Vector3(2.4f, 0.2f, 0.08f), HazardParts.Dark).transform;
            }
            canopy = HazardParts.Box(transform, "Parachute", Vector3.zero, new Vector3(2.4f, 0.35f, 2.4f), HazardParts.Red).transform;
            canopy.gameObject.SetActive(false);
            mark = WarnMark.Disc(new Color(1f, 0.55f, 0.15f));
            MovePlane(0f);
            Audio.Sfx.PlayFlat("plane_flyby", 0.8f);
        }

        void OnDestroy() => mark?.Destroy();

        void MovePlane(float t)
        {
            plane.position = target + Vector3.up * FlyHeight + way * ((t - Lead) * FlySpeed);
            if (propeller != null)
                propeller.Rotate(plane.forward, 1300f * Time.deltaTime, Space.World);
        }

        void Update()
        {
            float t = Time.time - started;
            if (plane != null)
            {
                MovePlane(t);
                if ((t - Lead) * FlySpeed > 190f)
                {
                    Destroy(plane.gameObject);
                    plane = null;
                }
            }

            if (!landed)
            {
                float fall = (t - Lead) / FallSeconds;
                mark.ShowDisc(target + Vector3.up * Wheat.TopAt(target), FlatRadius, Mathf.Clamp01(fall));
                if (fall > 0f)
                    Fall(fall);
            }
            else if (smoke != null && t > Lead + FallSeconds + SmokeSeconds)
            {
                ParticleSystem.EmissionModule emission = smoke.emission;
                emission.enabled = false;
                smoke = null;
                Destroy(gameObject, 6f);
            }
        }

        void Fall(float k)
        {
            if (crate == null)
            {
                landed = true;
                mark.Hide();
                return;
            }
            if (!crate.gameObject.activeSelf)
            {
                crate.gameObject.SetActive(true);
                canopy.gameObject.SetActive(true);
            }
            float height = Mathf.Lerp(FlyHeight, 0f, Mathf.Clamp01(k));
            crate.position = target + Vector3.up * height;
            canopy.position = crate.position + Vector3.up * 2.6f;
            canopy.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 2.4f) * 8f, 0f, Mathf.Cos(Time.time * 2f) * 8f);
            if (k >= 1f)
                Land();
        }

        void Land()
        {
            landed = true;
            mark.Hide();
            Destroy(canopy.gameObject);
            Wheat.Cut(target, FlatRadius);
            // nobody ends up inside the crate
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead)
                    continue;
                Vector3 away = body.transform.position - target;
                away.y = 0f;
                if (away.sqrMagnitude < 1.7f)
                    KnockbackReceiver.Throw(body.gameObject, (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back) * 9f);
            }
            CombatFx.DodgeStarted(target + Vector3.up * 0.1f, Vector3.forward);
            Audio.Sfx.Play("crate_drop", target);
            // whoever is near comes and looks
            NoiseBus.Emit(target, Noise);
            FxAssets fx = FxAssets.Load();
            if (fx != null)
                smoke = AmbientParticles.Create(transform, "Marker Smoke", target + Vector3.up * 0.9f, 11f, 3.6f, 2.6f, 1.3f, new Color(0.95f, 0.3f, 0.14f, 0.6f), new Vector3(0.3f, 0.1f, 0.3f), fx.smoke, Wheat.WindDirection * 0.9f);
            else
                Destroy(gameObject, SmokeSeconds);
        }
    }
}
