using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // Eight hens run from the farm through the village, and four of them carry off something shiny. Step in their way to
    // catch them. Harmless, only the way leads past everybody who is about.
    public sealed class HenRun : PlaceEvent
    {
        public const int Hens = 8;
        public const float Speed = 2.7f, Gap = 1.3f, Reach = 1.15f, WarnSeconds = 4f, SideMost = 1f;
        const float CluckEvery = 1.7f;

        // what the four have in their beaks, one list per hen. Ids of the item catalog.
        static readonly string[][] beaks =
        {
            new[] { "soap", "sewing_kit", "toothpaste" }, new[] { "alarm_clock", "cigarettes", "comic_book" },
            new[] { "sewing_kit", "video_tape", "perfume_bottle" }, new[] { "silver_coins", "old_watch", "silver_locket" }
        };

        public static System.Collections.Generic.IEnumerable<string> Things()
        {
            foreach (string[] beak in beaks)
                foreach (string id in beak)
                    yield return id;
        }

        readonly Transform[] hens = new Transform[Hens];
        readonly bool[] caught = new bool[Hens];
        Quaternion rest = Quaternion.identity;
        StreetCourse course;
        float t, nextCluck, nextShine;
        bool used;

        public HenRun(PlaceDirector director) : base(director) { }

        public static StreetCourse Course() => new StreetCourse(ValeriaEventPlan.HenWay, 1.5f, 0.3f, 0.3f);
        public static float SecondsOf(StreetCourse way) => WarnSeconds + (way.Length + Hens * Gap) / Speed;
        public static bool Carries(int hen) => hen % 2 == 1;

        // meters along the way, and beside it
        public static float AlongOf(int hen, float t) => (t - WarnSeconds) * Speed - hen * Gap;
        public static float SideOf(int hen, float t) => Mathf.Sin(t * 1.3f + hen * 2.1f) * SideMost;

        public override Vector3 Place => course == null ? ValeriaEventPlan.HenWay[0] : course.Point(Mathf.Clamp(AlongOf(Hens / 2, t), 0f, course.Length));
        public override string Hud => Line("HENS ON THE RUN ", SecondsOf(course) - t);

        public override bool Begin(Health player)
        {
            LifeContent content = LifeContent.Load();
            if (used || content == null || content.hen == null)
                return false;
            used = Running = true;
            t = nextCluck = nextShine = 0f;
            course = Course();
            rest = content.hen.transform.rotation;
            for (int i = 0; i < Hens; i++)
            {
                hens[i] = Object.Instantiate(content.hen, on.transform).transform;
                HazardParts.DropColliders(hens[i]);
                foreach (Renderer r in hens[i].GetComponentsInChildren<Renderer>(true))
                {
                    r.renderingLayerMask |= NightFill.FillLayer;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                hens[i].gameObject.SetActive(false);
            }
            Audio.Sfx.PlayFlat("peanut_squawk", 0.5f, 1.4f);
            return true;
        }

        public override void Tick(float dt, Health player)
        {
            if (!Running)
                return;
            t += dt;
            bool shine = t >= nextShine;
            if (shine)
                nextShine = t + 0.6f;
            int left = 0;
            for (int i = 0; i < Hens; i++)
            {
                float s = AlongOf(i, t);
                bool runs = !caught[i] && s > 0f && s < course.Length;
                if (!caught[i] && s < course.Length)
                    left++;
                if (hens[i].gameObject.activeSelf != runs)
                {
                    hens[i].gameObject.SetActive(runs);
                    // out of the gate, or through some hole in a hedge
                    QuarryPuffs.Burst(course.Point(Mathf.Clamp(s, 0f, course.Length)), 0.3f, Color.white, 4);
                }
                if (!runs)
                    continue;
                Vector3 way = course.Way(s), at = course.Point(s) + new Vector3(way.z, 0f, -way.x) * SideOf(i, t);
                hens[i].SetPositionAndRotation(at + Vector3.up * Mathf.Abs(Mathf.Sin(t * 13f + i)) * 0.12f, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 13f + i) * 7f) * rest);
                if (shine && Carries(i))
                    CombatFx.Twinkle(at + Vector3.up * 0.6f, QuarryModels.Gold);
                if (!player.IsDead && Flat(player.transform.position, at) < Reach && World.Storeys.Same(QuarryModels.Feet(player), at.y))
                    Catch(i, at);
            }
            if (t >= nextCluck)
            {
                nextCluck = t + CluckEvery;
                Audio.Sfx.Play("peanut_squawk", Place, 0.45f, 1.5f);
            }
            if (left == 0)
                Running = false;
        }

        void Catch(int hen, Vector3 at)
        {
            caught[hen] = true;
            hens[hen].gameObject.SetActive(false);
            QuarryPuffs.Burst(at + Vector3.up * 0.3f, 0.4f, Color.white, 10);
            Audio.Sfx.Play("peanut_squawk", at, 0.8f, 1.7f);
            if (!Carries(hen))
                return;
            string[] beak = beaks[hen / 2];
            LuggageLook.Spill(at, beak[(on.Seed & 0x7fffffff) % beak.Length]);
        }

        public override void Stop()
        {
            base.Stop();
            foreach (Transform hen in hens)
                if (hen != null)
                    hen.gameObject.SetActive(false);
        }
    }
}
