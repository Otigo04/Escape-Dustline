using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Player;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // The living field of a raid on Harvest Fields: creates itself in that scene, owns grid, view and fire, and says who
    // the crop hides (CropHiding). The player sees that he is hidden by the crop around him turning darker.
    [DefaultExecutionOrder(500)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CropField : MonoBehaviour
    {
        const float BlastRadius = 3f;
        const float SeenEnemies = 18f;
        const int MostEnemies = 4;

        static CropField current;
        static bool hintShown;
        public static CropField Current => current;

        CropGrid grid;
        CropView view;
        CropFire fire;
        ParticleSystem chaff;
        Camera eye;

        Health player;
        PlayerWeapon weapon;
        Vector3 lastPlace;
        float speed;
        float lastShot = float.NegativeInfinity;
        float coverRange = float.PositiveInfinity;
        bool inCrop;
        float hiddenFor;
        float lastNoise;
        int chaffLeft;

        readonly RangedEnemy[] close = new RangedEnemy[MostEnemies];
        readonly float[] closeAt = new float[MostEnemies];

        public CropView View => view;
        public CropFire Fire => fire;
        // In the crop and unseen from more than a few steps away.
        public bool PlayerHidden => !float.IsPositiveInfinity(coverRange);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
            hintShown = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        static void Create(Scene scene)
        {
            RaidMap map = RaidMaps.ForScene(scene.name);
            if (map == null || map.Id != HarvestLayout.MapId || FindAnyObjectByType<CropField>() != null)
                return;
            var go = new GameObject("Crop Field");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<CropField>();
        }

        void Awake()
        {
            current = this;
            int seed = RaidVariants.LastSeed;
            grid = new CropGrid(HarvestLayout.Fields, HarvestLayout.IsBare, HarvestLayout.Half, seed);
            Wheat.Begin(grid);
            // out of the far corner of the screen, never twice quite the same
            float turn = (225f + new System.Random(seed).Next(-30, 31)) * Mathf.Deg2Rad;
            Wheat.WindDirection = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));

            view = new CropView(grid, HarvestLayout.Fields, HarvestContent.Load(), seed);
            fire = new CropFire(grid, transform);
            FxAssets fx = FxAssets.Load();
            if (fx != null)
            {
                chaff = AmbientParticles.Create(transform, "Chaff", Vector3.zero, 0f, 1.1f, 2.6f, 0.26f, new Color(0.9f, 0.72f, 0.34f, 0.9f), Vector3.one, fx.smoke, Wheat.WindDirection * 1.5f);
                ParticleSystem.MainModule main = chaff.main;
                main.maxParticles = 160;
            }
            Wheat.Mown += OnMown;
            RangedEnemy.CoverRange = CoverRange;
            EnemyHealthBar.Concealed = BarConcealed;
            lastNoise = Time.time;
        }

        void OnDestroy()
        {
            Watch(null);
            view?.Release();
            Wheat.Mown -= OnMown;
            if (current != this)
                return;
            current = null;
            Wheat.End();
            RangedEnemy.ForgetCover();
            EnemyHealthBar.ShowAll();
        }

        // ---------- hiding ----------

        void Watch(Health body)
        {
            if (weapon != null)
                weapon.Fired -= OnFired;
            player = body;
            weapon = null;
            if (body == null)
                return;
            lastPlace = body.transform.position;
            if (body.TryGetComponent(out weapon))
                weapon.Fired += OnFired;
        }

        void OnFired() => lastShot = Time.time;

        float CoverRange(Health body)
        {
            if (body == player)
                return coverRange;
            if (body == null || !Wheat.IsTall(body.transform.position))
                return float.PositiveInfinity;
            float pace = body.TryGetComponent(out CharacterController feet) ? feet.velocity.magnitude : 0f;
            return CropHiding.Range(true, pace, SinceShot(body));
        }

        static float SinceShot(Health body) => body.TryGetComponent(out RangedEnemy enemy) ? Time.time - enemy.LastShotAt : float.PositiveInfinity;

        bool BarConcealed(Health body)
        {
            // the Reaper under the wheat: his bar would give him away
            if (body != null && !body.enabled)
                return true;
            if (body == null || player == null || !Wheat.IsTall(body.transform.position))
                return false;
            Vector3 d = body.transform.position - player.transform.position;
            d.y = 0f;
            return CropHiding.BarHidden(true, d.magnitude, SinceShot(body));
        }

        void LateUpdate()
        {
            RaidManager manager = RaidManager.Instance;
            Health body = manager != null ? manager.Player : null;
            if (body != player)
                Watch(body);
            float dt = Time.deltaTime;

            if (player != null)
            {
                Vector3 place = player.transform.position;
                Vector3 moved = place - lastPlace;
                moved.y = 0f;
                lastPlace = place;
                if (dt > 0f)
                    speed = Mathf.Lerp(speed, moved.magnitude / dt, 1f - Mathf.Exp(-12f * dt));
                inCrop = !player.IsDead && Wheat.IsTall(place);
                coverRange = CropHiding.Range(inCrop, speed, Time.time - lastShot);
                Hint(dt);
            }

            // before the fire and the blasts, which may mow this frame
            chaffLeft = Mathf.RoundToInt(36 * GraphicsApplier.Knobs.ParticleDensity);
            HearBlasts();
            if (manager == null || manager.State == RaidState.Running)
                fire.Tick(dt, player);
            Show(dt);
        }

        // Once per start of the game a word over the player says what the darker crop means.
        void Hint(float dt)
        {
            hiddenFor = PlayerHidden ? hiddenFor + dt : 0f;
            if (hintShown || hiddenFor < 0.8f)
                return;
            hintShown = true;
            BarkBubbles.Show(player.transform, 1.5f, "HIDDEN", new Color(0.93f, 0.76f, 0.36f), false);
        }

        // ---------- blasts ----------

        // Every explosion is a noise that carries further than 25 m, no shot of an enemy does. The player's own place is
        // left out: that is his gun.
        void HearBlasts()
        {
            float since = lastNoise;
            lastNoise = Time.time;
            if (player == null || !NoiseBus.Heard(player.transform.position, since, out Vector3 at))
                return;
            Vector3 d = at - player.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.04f || !NoiseBus.Heard(at + new Vector3(25f, 0f, 0f), since, out Vector3 again) || again != at)
                return;
            Wheat.Cut(at, BlastRadius);
        }

        // ---------- show ----------

        void Show(float dt)
        {
            if (eye == null)
                eye = Camera.main;
            if (eye == null)
                return;

            view.ClearBodies();
            if (player != null)
            {
                Vector3 at = player.transform.position;
                bool low = at.y < 2.6f && !player.IsDead;
                view.Hero = at;
                Vector3 back = -eye.transform.forward;
                back.y = 0f;
                bool covered = low && (inCrop || Wheat.IsTall(at + back.normalized * 1.3f));
                view.Duck = Mathf.MoveTowards(view.Duck, covered ? 1f : 0f, dt * 4f);
                view.Dim = Mathf.MoveTowards(view.Dim, PlayerHidden ? speed > CropHiding.RunSpeed ? 0.55f : 1f : 0f, dt * 3f);
                if (low)
                    view.AddBody(at, 1.35f, 0.95f);
            }

            foreach (Wheat.Dent dent in Wheat.Dents)
            {
                float left = 1f - (Time.time - dent.Time) / Wheat.WakeSeconds;
                if (left <= 0f)
                    continue;
                view.AddBody(dent.At, dent.Radius, 1.25f * left);
                if ((dent.Tail - dent.At).sqrMagnitude > 0.25f)
                    view.AddBody(dent.Tail, dent.Radius * 0.8f, 0.8f * left);
            }
            AddEnemies();
            view.Draw(eye);
        }

        // The nearest few enemies part the crop, so one sees them coming before one sees them.
        void AddEnemies()
        {
            if (player == null)
                return;
            int found = 0;
            Vector3 here = player.transform.position;
            var all = RangedEnemy.Active;
            for (int i = 0; i < all.Count; i++)
            {
                RangedEnemy enemy = all[i];
                Vector3 at = enemy.transform.position;
                float dx = at.x - here.x, dz = at.z - here.z, sqr = dx * dx + dz * dz;
                if (sqr > SeenEnemies * SeenEnemies || at.y > 2.6f)
                    continue;
                int slot = found < MostEnemies ? found : MostEnemies - 1;
                if (found == MostEnemies && sqr >= closeAt[slot])
                    continue;
                while (slot > 0 && closeAt[slot - 1] > sqr)
                {
                    closeAt[slot] = closeAt[slot - 1];
                    close[slot] = close[slot - 1];
                    slot--;
                }
                closeAt[slot] = sqr;
                close[slot] = enemy;
                if (found < MostEnemies)
                    found++;
            }
            for (int i = 0; i < found; i++)
            {
                view.AddBody(close[i].transform.position, 1.25f * close[i].transform.lossyScale.y, 0.85f);
                close[i] = null;
            }
        }

        void OnMown(Vector3 center, float radius)
        {
            if (chaff == null || player == null)
                return;
            Vector3 d = center - player.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 20f * 20f)
                return;
            int count = Mathf.Min(chaffLeft, Mathf.CeilToInt(4f + radius * 4f));
            chaffLeft -= count;
            for (int i = 0; i < count; i++)
            {
                Vector2 off = Random.insideUnitCircle * radius;
                chaff.Emit(new ParticleSystem.EmitParams { position = new Vector3(center.x + off.x, Random.Range(0.3f, 1.4f), center.z + off.y) }, 1);
            }
        }
    }
}
