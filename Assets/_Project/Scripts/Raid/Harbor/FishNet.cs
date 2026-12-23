using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // A ton of fish in a net on a hook. A shot at it, or a bang nearby, cuts the rope: a shadow for half a second, then it
    // comes down on whoever stands below, the player too (half). Leaves a heap that flops about, with things in it.
    public sealed class FishNet : MonoBehaviour, IHarborTarget
    {
        public const float WarnSeconds = 0.5f, Radius = 2.5f;
        public const float EnemyHit = 120f, PlayerHit = 60f, BossHit = 60f;
        const float FallSeconds = 0.22f, FlopSeconds = 7f, HangsAt = 4.6f, Throw = 6f, HintWithin = 9f, NoiseRadius = 20f;
        const float BlastHealth = 12f;

        // what fish swallow; ids of the item catalog, the last ones are rare
        static readonly string[] Things = { "canned_beans", "rope_coil", "cigarettes", "canned_beans", "old_watch", "silver_locket", "pearl_necklace" };

        enum State { Hangs, Shot, Warns, Falls, Flops, Done }

        State state;
        Transform net, rope, heap;
        Vector3 netRest;
        float time, delay, drop, nextFlop;
        bool byPlayer, hinted;
        WarnMark mark;
        Destructible fuse;

        public bool CanBeShot => state == State.Hangs;
        public Vector3 Aim { get; private set; }
        public Vector3 Cleat { get; private set; }
        public Transform Root => transform;

        public static FishNet Create(Transform parent, Vector3 at)
        {
            var made = QuarryModels.Empty("Fish Net", parent, at).gameObject.AddComponent<FishNet>();
            made.Build();
            return made;
        }

        void Build()
        {
            Transform model = HarborModels.Make(HarborContent.Net, transform, transform.position, 0f, true);
            net = HarborModels.Part(model, "Anim_Net");
            rope = HarborModels.Part(model, "Rope");
            if (net == null)
            {
                if (model != null)
                    Destroy(model.gameObject);
                rope = HazardParts.Box(transform, "Rope", new Vector3(0f, HangsAt + 1.6f, 0f), new Vector3(0.08f, 2.2f, 0.08f), HarborModels.Wood).transform;
                net = QuarryModels.Empty("Anim_Net", transform, transform.position + Vector3.up * HangsAt);
                for (int i = 0; i < 3; i++)
                    HazardParts.Box(net, "Fish", Vector3.zero, Vector3.one * 1.3f, i == 1 ? HarborModels.Fish : HarborModels.Teal).transform.localRotation = Quaternion.Euler(i * 30f, i * 40f, i * 20f);
                Aim = net.position;
                drop = HangsAt - 0.5f;
            }
            else
            {
                Bounds all = BoundsOf(net);
                Aim = all.center;
                drop = Mathf.Max(0f, all.min.y - transform.position.y - 0.1f);
                Solid(model);
            }
            if (Cleat == Vector3.zero)
                Cleat = new Vector3(Aim.x, transform.position.y + 1.4f, Aim.z);
            netRest = net.position;
            fuse = QuarryModels.Empty("Fuse", transform, transform.position).gameObject.AddComponent<Destructible>();
            fuse.Configure(DestructibleKind.Wood, BlastHealth, QuarryModels.Empty("Nothing", fuse.transform, transform.position), HarborModels.Wood, 0f);
            fuse.Broken += OnBang;
        }

        static Bounds BoundsOf(Transform part)
        {
            var all = new Bounds(part.position, Vector3.zero);
            bool any = false;
            foreach (Renderer r in part.GetComponentsInChildren<Renderer>(true))
            {
                if (any)
                    all.Encapsulate(r.bounds);
                else
                    all = r.bounds;
                any = true;
            }
            return all;
        }

        // Its frame stands in the way, the net and the rope do not.
        void Solid(Transform model)
        {
            foreach (Collider c in model.GetComponentsInChildren<Collider>())
            {
                if (c.transform.IsChildOf(net) || rope != null && c.transform.IsChildOf(rope))
                    c.enabled = false;
                else if (c.enabled && c.bounds.min.y < transform.position.y + 1.6f)
                {
                    Bounds b = c.bounds;
                    Cleat = new Vector3(b.center.x, transform.position.y + 1.4f, b.center.z);
                    QuarryModels.Block(QuarryModels.Empty("Block", transform, b.center), Vector3.zero, b.size);
                }
            }
        }

        public void Shot(float after)
        {
            if (state != State.Hangs)
                return;
            byPlayer = true;
            state = State.Shot;
            delay = after;
        }

        void OnBang(Destructible hit)
        {
            if (state != State.Hangs && state != State.Shot)
                return;
            byPlayer |= KillCredit.IsPlayerKill(hit.LastDamage);
            Cut();
        }

        // Lets it come down.
        void Cut()
        {
            state = State.Warns;
            time = 0f;
            mark = WarnMark.Disc(AbilityFx.Danger);
            if (rope != null)
                rope.gameObject.SetActive(false);
            HarborPathSounds.Play(HarborPathSounds.RopeCut, Aim);
        }

        public void Tick(float dt, Health player)
        {
            switch (state)
            {
                case State.Hangs:
                    net.position = netRest + new Vector3(Mathf.Sin(Time.time * 0.9f + netRest.x) * 0.06f, 0f, Mathf.Cos(Time.time * 0.7f) * 0.05f);
                    if (!hinted && World.Storeys.Same(QuarryModels.Feet(player), transform.position.y) && (player.transform.position - transform.position).sqrMagnitude < HintWithin * HintWithin)
                    {
                        hinted = true;
                        BarkBubbles.Show(transform, 2.4f, "SHOOT THE ROPE", HarborModels.Amber, true);
                    }
                    break;
                case State.Shot:
                    delay -= dt;
                    if (delay <= 0f)
                        Cut();
                    break;
                case State.Warns:
                    time += dt;
                    net.position = netRest + Random.insideUnitSphere * 0.05f;
                    mark.ShowDisc(transform.position, Radius, time / WarnSeconds);
                    // it lands when the ring is full
                    if (time >= WarnSeconds - FallSeconds)
                    {
                        state = State.Falls;
                        time = 0f;
                    }
                    break;
                case State.Falls:
                    time += dt;
                    float u = Mathf.Clamp01(time / FallSeconds);
                    net.position = netRest + Vector3.down * (drop * u * u);
                    mark.ShowDisc(transform.position, Radius, 1f);
                    if (u >= 1f)
                        Land();
                    break;
                case State.Flops:
                    Flop(dt);
                    break;
            }
        }

        void Land()
        {
            state = State.Flops;
            time = 0f;
            mark.Destroy();
            mark = null;
            fuse.Broken -= OnBang;
            Vector3 at = transform.position;
            net.gameObject.SetActive(false);
            heap = HarborModels.Make(HarborContent.NetPile, transform, at, 0f);
            if (heap == null)
            {
                heap = QuarryModels.Empty(HarborContent.NetPile, transform, at);
                for (int i = 0; i < 9; i++)
                    HazardParts.Box(heap, "Fish", new Vector3(Mathf.Sin(i * 2.4f), 0.1f, Mathf.Cos(i * 2.4f)) * (0.25f + i * 0.09f), new Vector3(0.22f, 0.14f, 0.7f), i % 2 == 0 ? HarborModels.Fish : HarborModels.Steel).transform.localRotation = Quaternion.Euler(0f, i * 70f, 12f);
            }
            QuarryPuffs.Burst(at, Radius * 0.8f, HarborModels.Spray, 14, 2f);
            CombatFx.Shake(0.5f * QuarryModels.Near(at, 22f));
            HarborPathSounds.Play(HarborPathSounds.FishFall, at);
            NoiseBus.Emit(at, NoiseRadius);
            Hit(at);
            Treasure(at);
        }

        void Hit(Vector3 at)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !World.Storeys.Same(QuarryModels.Feet(body), at.y) || BossMath.FlatDistance(body.transform.position, at) > Radius || Blast.Shielded(at, body))
                    continue;
                bool enemy = body.Team == Team.Enemy;
                float amount = !enemy ? PlayerHit : QuarryModels.IsBoss(body) ? BossHit : EnemyHit;
                HarborPaths.Cause = HarborCause.FishNet;
                body.TakeDamage(new DamageInfo(amount, enemy ? Team.Player : Team.Enemy, body.transform.position, enemy && byPlayer ? null : gameObject));
                HarborPaths.Cause = HarborCause.None;
                if (!body.IsDead && !QuarryModels.IsBoss(body))
                    KnockbackReceiver.Throw(body.gameObject, BlastMath.ThrowDirection(at, body.transform.position, Vector3.back) * Throw);
            }
        }

        static void Treasure(Vector3 at)
        {
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            if (catalog == null)
                return;
            for (int i = 0; i < 3; i++)
            {
                // two plain things and one that may be worth it
                string id = Things[i < 2 ? Random.Range(0, 4) : Random.Range(2, Things.Length)];
                if (catalog.TryGet(id, out ItemDefinition item))
                    LootPickup.SpawnDropped(item, 1, at + Quaternion.Euler(0f, i * 120f + 30f, 0f) * Vector3.forward * 1.2f, 0.5f);
            }
        }

        void Flop(float dt)
        {
            time += dt;
            float left = 1f - Mathf.Clamp01(time / FlopSeconds);
            heap.localScale = new Vector3(1f + 0.05f * left * Mathf.Sin(time * 23f), 1f + 0.12f * left * Mathf.Abs(Mathf.Sin(time * 17f)), 1f + 0.05f * left * Mathf.Cos(time * 21f));
            if (time >= nextFlop && left > 0f)
            {
                nextFlop = time + 0.7f + (1f - left);
                HarborPathSounds.Play(HarborPathSounds.FishFlop, transform.position, 0.6f * left);
            }
            if (left <= 0f)
                state = State.Done;
        }

        void OnDestroy() => mark?.Destroy();
    }
}
