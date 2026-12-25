using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The insulator of one mast. Under current a band around the foot of the mast glows at the height of a shot; when it is
    // shot through, the insulator above bursts and he falls off his rope.
    [RequireComponent(typeof(Health))]
    public sealed class LinemanFuse : MonoBehaviour
    {
        const float Wide = 2.7f, High = 2.6f, Band = 0.16f;

        Health health;
        Transform mast, insulator;
        Renderer[] lamp = new Renderer[0];
        readonly Transform[] bars = new Transform[4];

        public event System.Action<LinemanFuse> Broken;

        public Vector3 Ground { get; private set; }
        public bool Charged => gameObject.activeSelf && !health.IsDead;

        // mast: the placed pylon, or null where there is none (the test arena): then a plain pole is put up.
        public static LinemanFuse Create(Transform mast, Vector3 ground, Transform parent)
        {
            var go = new GameObject("Mast Fuse");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            // its feet are on the floor like those of a figure, so the aim finds it
            go.transform.SetPositionAndRotation(ground + Vector3.up * Storeys.CentreHeight, mast != null ? mast.rotation : Quaternion.identity);
            go.AddComponent<Health>();
            var fuse = go.AddComponent<LinemanFuse>();
            fuse.Build(mast, ground, parent);
            return fuse;
        }

        void Build(Transform placed, Vector3 ground, Transform parent)
        {
            Ground = ground;
            mast = placed;
            health = GetComponent<Health>();
            health.Configure(Team.Enemy, LinemanMath.FuseHealth);
            health.Died += OnDied;
            float wide = mast != null ? Wide : 0.9f, middle = High * 0.5f - Storeys.CentreHeight;
            // a little wider than the mast, so the bullet meets it first
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, middle, 0f);
            box.size = new Vector3(wide, High, wide);
            for (int i = 0; i < bars.Length; i++)
            {
                Vector3 side = Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward * (wide * 0.5f);
                bars[i] = EnemyAccents.Part(transform, "Glow " + i, PrimitiveType.Cube, side + Vector3.up * middle, new Vector3(wide, Band, Band), AbilityFx.Current, true);
                bars[i].localRotation = Quaternion.Euler(0f, 90f * i, 0f);
            }
            gameObject.AddComponent<EnemyHealthBar>();
            if (mast != null)
            {
                insulator = HazardParts.Find(mast, "Insulator");
                Transform light = HazardParts.Find(mast, "Light_Hit");
                if (light != null)
                    lamp = light.GetComponentsInChildren<Renderer>(true);
                QuarryModels.Switch(lamp, false);
                return;
            }
            Transform pole = EnemyAccents.Part(parent, "Mast", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.35f, 3.6f, 0.35f), new Color(0.4f, 0.43f, 0.46f));
            pole.position = ground + Vector3.up * 3.6f;
        }

        // Under current again, with a new insulator.
        public void Charge()
        {
            if (Charged)
                return;
            health.Configure(Team.Enemy, LinemanMath.FuseHealth);
            if (insulator != null)
                insulator.gameObject.SetActive(true);
            gameObject.SetActive(true);
            QuarryModels.Switch(lamp, true);
        }

        public void Quiet()
        {
            if (!gameObject.activeSelf)
                return;
            gameObject.SetActive(false);
            QuarryModels.Switch(lamp, false);
        }

        void Update()
        {
            float beat = Band * (1f + 0.5f * Mathf.Sin(Time.time * 9f));
            foreach (Transform bar in bars)
                bar.localScale = new Vector3(bar.localScale.x, beat, beat);
        }

        void OnDied(Health dead)
        {
            Vector3 top = insulator != null ? insulator.position : Ground + Vector3.up * 6.8f;
            if (insulator != null)
                insulator.gameObject.SetActive(false);
            CombatFx.Shatter(top, DestructibleKind.Wood, new Color(0.85f, 0.88f, 0.84f), 0.9f);
            CombatFx.Arc(top, Ground + Vector3.up, AbilityFx.Current);
            BorderSounds.Play(BorderSounds.LampBreak, Ground + Vector3.up * 2f);
            CombatFx.Shake(0.3f, 0.1f);
            Quiet();
            Broken?.Invoke(this);
        }

        void OnDestroy()
        {
            if (health != null)
                health.Died -= OnDied;
        }
    }
}
