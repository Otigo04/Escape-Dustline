using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // Banana peels. Whoever steps on one slides, he too. A roll goes over them.
    public sealed class MungelPeels
    {
        const float Size = 1.15f, Damage = 4f;

        sealed class Peel
        {
            public Transform Model;
            public Vector3 From, At;
            public float Lands, Until;
            public bool Lies;
        }

        readonly List<Peel> peels = new List<Peel>();

        public MungelPeels(MungelThings things, GameObject model)
        {
            for (int i = 0; i < MungelMath.Peels; i++)
            {
                Transform made = things.Make(model, "Banana Peel");
                made.localScale = Vector3.one * Size;
                made.gameObject.SetActive(false);
                peels.Add(new Peel { Model = made });
            }
        }

        public bool Any
        {
            get
            {
                foreach (Peel p in peels)
                    if (p.Lies)
                        return true;
                return false;
            }
        }

        public void Throw(int i, Vector3 from, Vector3 at)
        {
            Peel p = peels[i];
            p.From = from;
            p.At = at;
            p.Lands = Time.time + MungelMath.PeelFlight;
            p.Until = p.Lands + MungelMath.PeelSeconds;
            p.Lies = true;
            p.Model.gameObject.SetActive(true);
        }

        public void Tick(GameObject owner, Faction faction)
        {
            float now = Time.time;
            foreach (Peel p in peels)
            {
                if (!p.Lies)
                    continue;
                float gone = 1f - Mathf.Clamp01((p.Lands - now) / MungelMath.PeelFlight), left = p.Until - now;
                p.Model.SetPositionAndRotation(MungelMath.Arc(p.From, p.At, 2f, gone), Quaternion.Euler(0f, p.At.x * 90f + (1f - gone) * 900f, 0f));
                p.Model.localScale = Vector3.one * (Size * Mathf.Clamp01(left / 0.4f));
                if (left <= 0f)
                {
                    Away(p);
                    continue;
                }
                if (gone < 1f)
                    continue;
                for (int i = Health.Active.Count - 1; i >= 0; i--)
                {
                    Health who = Health.Active[i];
                    if (who.Team != Team.Player || who.IsDead || who.IsInvulnerable || BossMath.FlatDistance(who.transform.position, p.At) > MungelMath.PeelRadius)
                        continue;
                    Vector3 way = who.TryGetComponent(out Dustline.Player.PlayerController player) && player.MoveDirection.sqrMagnitude > 0.01f ? player.MoveDirection : who.transform.forward;
                    way.y = 0f;
                    if (!MungelHold.Slide(who, way, MungelMath.SlideFar, MungelMath.SlideSeconds))
                        continue;
                    AbilityFx.Hurt(who, p.At, Damage, owner, faction);
                    PaulingoFire.Sound("mungel_slip", "dodge_roll", p.At, 1.4f);
                    Away(p);
                    break;
                }
            }
        }

        // The nearest one on his way, metres from here. -1: the way is free.
        public float OnWay(Vector3 from, Vector3 way, float far, out int which)
        {
            float best = -1f;
            which = -1;
            for (int i = 0; i < peels.Count; i++)
            {
                if (!peels[i].Lies || Time.time < peels[i].Lands)
                    continue;
                float at = MungelMath.Meets(from, way, far, peels[i].At, MungelMath.PeelReach);
                if (at < 0f || best >= 0f && at >= best)
                    continue;
                best = at;
                which = i;
            }
            return best;
        }

        public void Take(int i) => Away(peels[i]);

        static void Away(Peel p)
        {
            p.Lies = false;
            p.Model.gameObject.SetActive(false);
        }

        public void Clear()
        {
            foreach (Peel p in peels)
                Away(p);
        }
    }

    // Three rows of roots that run out of his fist and stay as a low hedge. Each row has holes, and whatever is in his own way
    // breaks.
    public sealed class MungelRoots
    {
        const float Up = 0.18f, Down = 0.5f, HisReach = 1.7f, RowHalf = 0.8f;

        sealed class Piece
        {
            public Transform Model;
            public BoxCollider Solid;
            public Vector3 At;
            public float Comes, Goes;
            public bool On, Out;
        }

        readonly List<Piece> pieces = new List<Piece>();
        readonly List<Vector3> spots = new List<Vector3>();
        readonly GroundMark[] rows = new GroundMark[MungelMath.Rows];
        readonly MungelThings things;
        readonly GameObject model;

        public MungelRoots(MungelThings things, GameObject model)
        {
            this.things = things;
            this.model = model;
            for (int i = 0; i < rows.Length; i++)
                rows[i] = GroundMark.Lane(AbilityFx.Danger);
        }

        // Where they will come, while the fist is in the air.
        public void Warn(Vector3 boss, Vector3 way, in MungelArena arena, float share)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                Vector3 along = MungelMath.RowWay(i, way), from = boss + along * (i == 1 ? MungelMath.RootsFrom : 4.5f) - along * 0.7f;
                float far = Mathf.Min(MungelMath.RootsTo + 1.4f - (i == 1 ? MungelMath.RootsFrom : 4.5f), arena.ToEdge(from, along, MungelMath.RootEdge) + 0.7f);
                rows[i].ShowLane(from, along, RowHalf * 2f, Mathf.Max(0.1f, far), share);
            }
        }

        public void HideWarning()
        {
            foreach (GroundMark row in rows)
                row.Hide();
        }

        public void Come(Vector3 boss, Vector3 way, in MungelArena arena)
        {
            HideWarning();
            MungelMath.Roots(boss, way, arena, spots);
            float now = Time.time;
            foreach (Vector3 at in spots)
            {
                Piece p = Free();
                Vector3 off = at - boss;
                off.y = 0f;
                p.At = at;
                p.Comes = now + (off.magnitude - MungelMath.RootsFrom) / MungelMath.RootRuns;
                p.Goes = p.Comes + MungelMath.RootStays;
                p.On = true;
                p.Out = false;
                // across the row, like a hedge seen from the end would be no hedge: along it
                p.Model.SetPositionAndRotation(at, Quaternion.LookRotation(off) * Quaternion.Euler(0f, 90f, 0f));
            }
        }

        Piece Free()
        {
            foreach (Piece p in pieces)
                if (!p.On)
                    return p;
            Transform made = things.Make(model, "Root");
            var solid = made.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, MungelMath.RootHigh * 0.5f, 0f);
            solid.size = new Vector3(1.3f, MungelMath.RootHigh, 0.45f);
            solid.enabled = false;
            made.gameObject.SetActive(false);
            var piece = new Piece { Model = made, Solid = solid };
            pieces.Add(piece);
            return piece;
        }

        public void Tick(Vector3 boss, GameObject owner, Faction faction, float damage)
        {
            float now = Time.time;
            foreach (Piece p in pieces)
            {
                if (!p.On || now < p.Comes)
                    continue;
                if (!p.Out)
                {
                    p.Out = true;
                    // he stands on it: it hurts, but nothing solid grows into anybody
                    bool room = true;
                    for (int i = Health.Active.Count - 1; i >= 0; i--)
                    {
                        if (i >= Health.Active.Count)
                            continue;
                        Health who = Health.Active[i];
                        float far = BossMath.FlatDistance(who.transform.position, p.At);
                        if (who.gameObject == owner || far > MungelMath.RootSpare)
                            continue;
                        room = false;
                        if (far <= MungelMath.RootHit && !Blast.Shielded(boss, who))
                            AbilityFx.Hurt(who, p.At, damage, owner, faction, 5f);
                    }
                    CombatFx.Splinters(p.At + Vector3.up * 0.2f, DestructibleKind.Sandbag, new Color(0.35f, 0.25f, 0.16f));
                    if (!room)
                    {
                        Away(p);
                        continue;
                    }
                    p.Model.gameObject.SetActive(true);
                    p.Solid.enabled = true;
                }
                if (BossMath.FlatDistance(boss, p.At) < HisReach && now > p.Comes + 0.6f)
                {
                    CombatFx.Shatter(p.At + Vector3.up * 0.3f, DestructibleKind.Wood, new Color(0.43f, 0.33f, 0.2f), 0.6f);
                    Away(p);
                    continue;
                }
                float up = Mathf.Clamp01((now - p.Comes) / Up), down = Mathf.Clamp01((p.Goes - now) / Down);
                p.Model.localScale = new Vector3(1f, Mathf.Max(0.02f, up * down), 1f);
                p.Solid.enabled = down > 0.6f;
                if (now >= p.Goes)
                    Away(p);
            }
        }

        static void Away(Piece p)
        {
            p.On = false;
            p.Solid.enabled = false;
            p.Model.gameObject.SetActive(false);
        }

        public void Clear()
        {
            HideWarning();
            foreach (Piece p in pieces)
                Away(p);
        }

        public void Destroy()
        {
            foreach (GroundMark row in rows)
                row.Destroy();
        }
    }

    // The four rings of his drumming. Every one has a gap, and the way to it is green on the ground before the ring comes.
    public sealed class MungelDrums
    {
        const int Steps = 56;
        const float High = 0.5f, Shine = 0.9f;
        static readonly Color Foot = new Color(0.95f, 0.62f, 0.2f, 0.9f), Crest = new Color(1f, 0.93f, 0.6f, 0.15f);

        sealed class Wave
        {
            public GroundMark Gap;
            public PaulingoFlames.Corners Corners;
            public Mesh Mesh;
            public GameObject Shown;
            public float At, Degrees;
            public bool On;
        }

        readonly Wave[] waves = new Wave[MungelMath.Beats];
        Vector3 centre;
        float far;

        public MungelDrums(MungelThings things)
        {
            for (int i = 0; i < waves.Length; i++)
            {
                var w = waves[i] = new Wave { Gap = GroundMark.Sector(AbilityFx.Gas, MungelMath.GapHalf * 2f), Corners = new PaulingoFlames.Corners((Steps + 1) * 3, Steps * 12) };
                for (int k = 0; k < Steps; k++)
                {
                    int a = k * 3, b = a + 3;
                    // inner foot, crest, outer foot
                    Quad(w.Corners, a, a + 1, b + 1, b);
                    Quad(w.Corners, a + 1, a + 2, b + 2, b + 1);
                }
                Shape(w, 1f);
                w.Mesh = w.Corners.Mesh("Drum Ring");
                w.Shown = new GameObject("Drum Ring");
                w.Shown.transform.SetParent(things.Root, false);
                PaulingoFlames.Show(w.Shown, w.Mesh);
                w.Shown.SetActive(false);
            }
        }

        static void Quad(PaulingoFlames.Corners c, int a, int b, int d, int e)
        {
            c.Triangle(a, b, d);
            c.Triangle(a, d, e);
        }

        // An open ring around +z, the gap in front.
        static void Shape(Wave w, float radius)
        {
            w.Corners.Again();
            for (int k = 0; k <= Steps; k++)
            {
                float turn = MungelMath.GapHalf + (360f - 2f * MungelMath.GapHalf) * k / Steps;
                Vector3 way = PowdermanMath.Turned(Vector3.forward, turn);
                w.Corners.Add(way * Mathf.Max(0.05f, radius - MungelMath.RingThick) + Vector3.up * 0.09f, Foot);
                w.Corners.Add(way * radius + Vector3.up * High, Crest);
                w.Corners.Add(way * (radius + MungelMath.RingThick) + Vector3.up * 0.09f, Foot);
            }
        }

        // firstBeat: when the first ring starts. gaps: degrees, one for each.
        public void Begin(Vector3 ground, float farthest, float firstBeat, IReadOnlyList<float> gaps)
        {
            centre = ground;
            far = farthest;
            for (int i = 0; i < waves.Length; i++)
            {
                waves[i].On = true;
                waves[i].At = firstBeat + MungelMath.DrumEvery * i;
                waves[i].Degrees = gaps[i];
            }
        }

        // Rings that have not left yet stay with him.
        public void Stop()
        {
            foreach (Wave w in waves)
                if (w.On && Time.time < w.At)
                    Away(w);
        }

        public void Tick(float dt, Vector3 watcher, GameObject owner, Faction faction, float damage)
        {
            float now = Time.time, watched = BossMath.FlatDistance(centre, watcher);
            int shown = 0;
            for (int i = 0; i < waves.Length; i++)
            {
                Wave w = waves[i];
                if (!w.On)
                    continue;
                // the gap of the next ring that comes to him, and the one after it
                if (now >= w.At - Shine && MungelMath.RingRadius(now - w.At) < watched + 1f && shown++ < 2)
                    // a little over the last one, they may cross
                    w.Gap.ShowSector(centre + Vector3.up * (0.004f * i), PowdermanMath.Turned(Vector3.forward, w.Degrees), far, shown == 1 ? 1f : 0f);
                else
                    w.Gap.Hide();
                if (now < w.At)
                    continue;
                float r = MungelMath.RingRadius(now - w.At), before = Mathf.Max(0f, MungelMath.RingRadius(now - w.At - dt));
                if (r > far)
                {
                    Away(w);
                    continue;
                }
                Shape(w, r);
                w.Mesh.vertices = w.Corners.At;
                w.Mesh.RecalculateBounds();
                w.Shown.transform.SetPositionAndRotation(centre, Quaternion.Euler(0f, w.Degrees, 0f));
                w.Shown.SetActive(true);
                for (int k = Health.Active.Count - 1; k >= 0; k--)
                {
                    if (k >= Health.Active.Count)
                        continue;
                    Health who = Health.Active[k];
                    if (who.gameObject == owner || !MungelMath.RingHits(centre, who.transform.position, before, r, w.Degrees) || struck.Contains((who, i)) || Blast.Shielded(centre, who))
                        continue;
                    if (AbilityFx.Hurt(who, centre, damage, owner, faction, 3f))
                        struck.Add((who, i));
                }
            }
            if (!Any)
                struck.Clear();
        }

        readonly HashSet<(Health, int)> struck = new HashSet<(Health, int)>();

        bool Any
        {
            get
            {
                foreach (Wave w in waves)
                    if (w.On)
                        return true;
                return false;
            }
        }

        static void Away(Wave w)
        {
            w.On = false;
            w.Gap.Hide();
            if (w.Shown != null)
                w.Shown.SetActive(false);
        }

        public void Clear()
        {
            foreach (Wave w in waves)
                Away(w);
        }

        public void Destroy()
        {
            foreach (Wave w in waves)
            {
                w.Gap.Destroy();
                Object.Destroy(w.Mesh);
            }
        }
    }
}
