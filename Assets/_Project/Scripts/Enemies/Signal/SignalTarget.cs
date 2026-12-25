using Dustline.Combat;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // Something in the fight of a boss that the player has to shoot: a box at the height of a shot with a glowing band
    // around it. Off until it is needed (Charge), whole again every time.
    [RequireComponent(typeof(Health))]
    public class SignalTarget : MonoBehaviour
    {
        const float High = 2.6f, Band = 0.16f;

        readonly Transform[] bars = new Transform[4];
        Health health;
        float hitPoints;

        public event System.Action<SignalTarget> Broken;

        public bool Charged => gameObject.activeSelf && !health.IsDead;
        public Vector3 Ground => transform.position - Vector3.up * Storeys.CentreHeight;
        // how fast the band beats; 0: it glows evenly
        public float Beat { get; set; } = 9f;

        public static T Create<T>(string name, Transform parent, Vector3 ground, Quaternion turn, float wide, float hitPoints, Color color) where T : SignalTarget
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.transform.rotation = turn;
            go.AddComponent<Health>();
            var made = go.AddComponent<T>();
            made.Place(ground);
            made.Build(wide, hitPoints, color);
            return made;
        }

        // Its feet are on the floor like those of a figure, so the aim finds it.
        public void Place(Vector3 ground) => transform.position = ground + Vector3.up * Storeys.CentreHeight;

        void Build(float wide, float points, Color color)
        {
            hitPoints = points;
            health = GetComponent<Health>();
            health.Configure(Team.Enemy, points);
            health.Died += OnDied;
            float middle = High * 0.5f - Storeys.CentreHeight;
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, middle, 0f);
            box.size = new Vector3(wide, High, wide);
            for (int i = 0; i < bars.Length; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 90f * i, 0f);
                bars[i] = EnemyAccents.Part(transform, "Glow " + i, PrimitiveType.Cube, turn * Vector3.forward * (wide * 0.5f) + Vector3.up * middle, new Vector3(wide, Band, Band), color, true);
                bars[i].localRotation = turn;
            }
            gameObject.AddComponent<EnemyHealthBar>();
        }

        public void Charge()
        {
            if (Charged)
                return;
            health.Configure(Team.Enemy, hitPoints);
            gameObject.SetActive(true);
            Switched(true);
        }

        public void Quiet()
        {
            if (!gameObject.activeSelf)
                return;
            gameObject.SetActive(false);
            Switched(false);
        }

        protected virtual void Switched(bool on) { }

        protected virtual void Burst() { }

        void Update()
        {
            float thick = Band * (1f + 0.5f * Mathf.Sin(Time.time * Beat));
            foreach (Transform bar in bars)
                bar.localScale = new Vector3(bar.localScale.x, thick, thick);
        }

        void OnDied(Health dead)
        {
            Burst();
            Quiet();
            Broken?.Invoke(this);
        }

        protected virtual void OnDestroy()
        {
            if (health != null)
                health.Died -= OnDied;
        }
    }
}
