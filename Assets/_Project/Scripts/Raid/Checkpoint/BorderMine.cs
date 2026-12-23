using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Player;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // A mine one can see: it blinks. Whoever steps on it hears a click and has 0.6 s. Shots and blasts set it off at once,
    // and it sets off its neighbours a moment later (BorderMineRules). Enemies walk around it on their ways, but whoever
    // chases the player does not look that closely. BorderMines drives them all.
    public sealed class BorderMine : MonoBehaviour, IBorderTarget, IKillCreditRelay
    {
        Destructible prop;
        Transform model;
        Renderer[] blink = new Renderer[0];
        WarnMark mark;
        float fuse = -1f, fullFuse;
        BorderMines field;

        public bool Gone { get; private set; }
        public bool Armed => fuse >= 0f;
        // the player shot it, stepped on it or lured somebody onto it, or a mine he set off did
        public bool CreditsPlayer { get; private set; }
        public Vector3 At => transform.position;
        public bool CanBeShot => !Gone && !Armed;
        public bool OnGround => true;
        public Vector3 Aim => transform.position + Vector3.up * 0.12f;
        public Transform Root => transform;

        internal static BorderMine Create(BorderMines field, Transform parent, Vector3 at, float yaw)
        {
            Transform root = QuarryModels.Empty("Border Mine", parent, at, yaw);
            var made = root.gameObject.AddComponent<BorderMine>();
            made.field = field;
            made.Build(yaw);
            return made;
        }

        void Build(float yaw)
        {
            // what the Destructible takes away when it is hit; the mine itself stays until it goes off
            Transform nothing = QuarryModels.Empty("Fuse", transform, transform.position);
            model = CheckpointModels.Make(CheckpointContent.Mine, transform, transform.position, yaw);
            if (model != null)
            {
                Transform lamp = HazardParts.Find(model, "Light_Blink");
                if (lamp != null)
                    blink = lamp.GetComponentsInChildren<Renderer>(true);
            }
            else
            {
                model = QuarryModels.Empty("Strip_Mine", transform, transform.position, yaw);
                HazardParts.Box(model, "Disc", new Vector3(0f, 0.09f, 0f), new Vector3(0.62f, 0.18f, 0.62f), CheckpointModels.Olive);
                HazardParts.Box(model, "Disc", new Vector3(0f, 0.09f, 0f), new Vector3(0.62f, 0.17f, 0.62f), CheckpointModels.Olive).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                blink = new Renderer[] { HazardParts.Box(model, "Light_Blink", new Vector3(0f, 0.22f, 0f), Vector3.one * 0.13f, CheckpointModels.Red, true) };
            }
            var box = gameObject.AddComponent<BoxCollider>();
            // nobody stumbles over it: only shots that are meant for it hit it
            box.center = Vector3.up * 0.12f;
            box.size = new Vector3(0.7f, 0.24f, 0.7f);
            QuarryModels.Block(transform, Vector3.up * 0.5f, new Vector3(0.9f, 1f, 0.9f));
            prop = gameObject.AddComponent<Destructible>();
            prop.Configure(DestructibleKind.Explosive, 1f, nothing, new Color(0.3f, 0.32f, 0.22f), 0f);
            prop.Broken += OnBroken;
        }

        void OnBroken(Destructible hit)
        {
            // the blast of a neighbour: Spread lights it in its turn, the nearest first
            GameObject source = hit.LastDamage.Source;
            if (source == null || !source.TryGetComponent(out BorderMine _))
                Light(0.12f, KillCredit.IsPlayerKill(hit.LastDamage));
        }

        // Goes off after this time. It never takes longer than it was already going to.
        public void Light(float seconds, bool byPlayer)
        {
            if (Gone)
                return;
            CreditsPlayer |= byPlayer;
            if (Armed && fuse <= seconds)
                return;
            fuse = fullFuse = Mathf.Max(0.02f, seconds);
        }

        // Somebody stands on it.
        internal void Step(bool byPlayer)
        {
            if (Gone || Armed)
                return;
            BorderSounds.Play(BorderSounds.MineClick, transform.position, 1f, 1.25f);
            BarkBubbles.Show(transform, 1.1f, "CLICK", CheckpointModels.Red, true);
            mark = WarnMark.Disc(AbilityFx.Danger);
            Light(BorderMineRules.StepFuse, byPlayer);
        }

        // on: the common beat of all lamps
        internal void Tick(float dt, bool on)
        {
            if (Gone)
                return;
            if (Armed)
            {
                fuse -= dt;
                on = Mathf.Repeat(Time.time, 0.12f) < 0.06f;
                mark?.ShowDisc(transform.position, BorderMineRules.BlastRadius, 1f - Mathf.Clamp01(fuse / fullFuse));
                if (fuse <= 0f)
                {
                    Blow();
                    return;
                }
            }
            QuarryModels.Switch(blink, on);
        }

        void Blow()
        {
            Gone = true;
            fuse = -1f;
            mark?.Destroy();
            mark = null;
            Vector3 at = transform.position;
            // first out of the way, or its own blast would hit it
            if (!prop.IsBroken)
            {
                prop.Broken -= OnBroken;
                prop.Break();
            }
            model.gameObject.SetActive(false);
            if (TryGetComponent(out UnityEngine.AI.NavMeshObstacle obstacle))
                obstacle.enabled = false;

            Blast.Explode(at + Vector3.up * 0.3f, BorderMineRules.Damage, BorderMineRules.BlastRadius, gameObject);
            // enemies wear more than a jacket: for them it is meant to be the end
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || body.Team != Team.Enemy || QuarryModels.IsBoss(body) || QuarryModels.Feet(body) > 1.5f)
                    continue;
                float amount = BlastMath.DamageAt(BossMath.FlatDistance(body.transform.position, at), BorderMineRules.EnemyExtra, BorderMineRules.BlastRadius);
                if (amount > 0f && !Blast.Shielded(at, body))
                    body.TakeDamage(new DamageInfo(amount, Team.Player, body.transform.position, gameObject, DamageFlags.Explosive));
            }
            CombatFx.BigExplosion(at + Vector3.up * 0.35f, BorderMineRules.BlastRadius, false);
            QuarryPuffs.Burst(at, 1.2f, new Color(0.36f, 0.27f, 0.18f, 0.8f), 7, 2f);
            // a cloud of petals
            QuarryPuffs.Burst(at, 1.6f, new Color(0.86f, 0.13f, 0.1f, 0.9f), 6, 2.6f);
            Scorch(at);
            field.Spread(this);
        }

        void Scorch(Vector3 at)
        {
            MeshRenderer burnt = BorderLight.Shape("Scorch", transform, AbilityFx.Disc, AbilityFx.Clear(new Color(0.09f, 0.07f, 0.06f, 0.6f)));
            burnt.transform.position = at + Vector3.up * 0.03f;
            burnt.transform.localScale = new Vector3(1.3f, 1f, 1.3f);
        }

        void OnDestroy() => mark?.Destroy();
    }

    // The mine fields of the strip: lays them out (the same rules every raid, other places), looks who steps on one, and
    // lets the events set them off.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class BorderMines
    {
        // the lamps blink together, and only near the player
        const float BlinkEvery = 1.1f, BlinkOn = 0.32f, BlinkWithin = 34f;
        // an enemy this near is one the player lured
        const float LuredWithin = 26f;
        const float SignEvery = 11f;

        static BorderMines current;
        public static BorderMines Current => current;

        readonly List<BorderMine> mines = new List<BorderMine>();
        public IReadOnlyList<BorderMine> Mines => mines;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        public BorderMines(Transform parent, int seed, BorderShots shots)
        {
            current = this;
            Transform root = QuarryModels.Empty("Border Mines", parent, Vector3.zero);
            var random = new System.Random(seed ^ 0x3A1E);
            foreach (Rect field in CheckpointPlan.MineFields)
            {
                foreach (Vector2 at in BorderMineRules.Lay(field, random, Free))
                {
                    BorderMine mine = BorderMine.Create(this, root, new Vector3(at.x, 0f, at.y), random.Next(0, 360));
                    mines.Add(mine);
                    shots.Add(mine);
                }
                Signs(root, field);
            }
        }

        public void Close()
        {
            if (current == this)
                current = null;
        }

        static bool Free(Vector2 at) => BorderMineRules.OffThePaths(at) && !Occupied(at, 0.55f);

        // Does something stand there already?
        static bool Occupied(Vector2 at, float radius) =>
            Physics.CheckCapsule(new Vector3(at.x, radius + 0.15f, at.y), new Vector3(at.x, 1.6f, at.y), radius, ~0, QueryTriggerInteraction.Ignore);

        // Skulls along the edge of the field, looking out.
        static void Signs(Transform root, Rect field)
        {
            Side(root, new Vector2(field.xMin, field.yMin), new Vector2(field.xMax, field.yMin), 0f);
            Side(root, new Vector2(field.xMin, field.yMax), new Vector2(field.xMax, field.yMax), 180f);
            Side(root, new Vector2(field.xMin, field.yMin), new Vector2(field.xMin, field.yMax), 90f);
            Side(root, new Vector2(field.xMax, field.yMin), new Vector2(field.xMax, field.yMax), 270f);
        }

        static void Side(Transform root, Vector2 from, Vector2 to, float yaw)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / SignEvery));
            for (int i = 0; i < count; i++)
            {
                Vector2 p = Vector2.Lerp(from, to, (i + 0.5f) / count);
                // a path begins here, or something else is in the way
                if (CheckpointLayout.OnSafePath(p, 0.4f) || Occupied(p, 0.3f))
                    continue;
                var at = new Vector3(p.x, 0f, p.y);
                if (CheckpointModels.Make(CheckpointContent.MineSign, root, at, yaw) != null)
                    continue;
                Transform sign = QuarryModels.Empty(CheckpointContent.MineSign, root, at, yaw);
                HazardParts.Box(sign, "Post", new Vector3(0f, 0.55f, 0f), new Vector3(0.07f, 1.1f, 0.07f), CheckpointModels.Steel);
                HazardParts.Box(sign, "Plate", new Vector3(0f, 1.05f, -0.05f), new Vector3(0.6f, 0.45f, 0.04f), HazardParts.Red);
                HazardParts.Box(sign, "Mark", new Vector3(0f, 1.05f, -0.08f), new Vector3(0.12f, 0.28f, 0.03f), Color.white);
            }
        }

        // Every mine in this circle goes off, the nearest first. For the events.
        public static void TriggerAround(Vector3 at, float radius)
        {
            if (current == null)
                return;
            foreach (BorderMine mine in current.mines)
            {
                float far = BossMath.FlatDistance(mine.At, at);
                if (!mine.Gone && far <= radius)
                    mine.Light(BorderMineRules.ChainDelay(far), false);
            }
        }

        internal void Spread(BorderMine from)
        {
            foreach (BorderMine mine in mines)
            {
                float far = BossMath.FlatDistance(mine.At, from.At);
                if (mine != from && !mine.Gone && far <= BorderMineRules.ChainReach)
                    mine.Light(BorderMineRules.ChainDelay(far), from.CreditsPlayer);
            }
        }

        public void Tick(float dt, Health player)
        {
            Vector3 middle = player.transform.position;
            Steps(player);
            bool on = Mathf.Repeat(Time.time, BlinkEvery) < BlinkOn;
            for (int i = 0; i < mines.Count; i++)
                mines[i].Tick(dt, on && BossMath.FlatDistance(mines[i].At, middle) < BlinkWithin);
        }

        void Steps(Health player)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || body.transform.position.x < CheckpointPlan.ApronEast || body.transform.position.x > CheckpointPlan.RiverWest)
                    continue;
                // over it on the escape line, or rolling: does not touch it
                if (QuarryModels.Feet(body) > 0.6f || ForestBodies.KnowsTheWay(body) || body.TryGetComponent(out DodgeAbility dodge) && dodge.IsDodging)
                    continue;
                bool his = body.Team == Team.Player;
                float reach = his ? BorderMineRules.StepRadius : BorderMineRules.EnemyStepRadius;
                Vector3 p = body.transform.position;
                foreach (BorderMine mine in mines)
                {
                    float dx = mine.At.x - p.x, dz = mine.At.z - p.z;
                    if (dx * dx + dz * dz < reach * reach && !mine.Gone)
                        mine.Step(his || BossMath.FlatDistance(p, player.transform.position) < LuredWithin);
                }
            }
        }
    }
}
