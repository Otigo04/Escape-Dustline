using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The ice of the lake in the game: tells LakeIceGrid who stands, runs, shoots and blows things up on it, shows the
    // floes and fishes out whoever falls in. Made and driven by ForestDirector.
    public sealed class LakeIce : MonoBehaviour
    {
        public const float FallDamage = 20f, WetSeconds = 1.5f, SlowSeconds = 6f, SlowFactor = 0.6f;
        // the top of a whole floe above the ground of the map; everybody walks up there
        const float Top = ForestLayout.IceTop;
        const float Sunk = 0.95f;
        const float BlastRadius = 3.2f;
        // a noise that carries this far was an explosion (NoiseBus.Explosion), no shot does
        const float BlastHeard = 25f;
        const float SoundWithin = 26f;
        // floes are drawn in squares of this many, each one draw call
        const int Square = 4;
        const int SquaresX = (LakeIceGrid.Columns + Square - 1) / Square, SquaresZ = (LakeIceGrid.Rows + Square - 1) / Square;
        const int MostHoles = 10;

        static readonly string[] Shapes = { ForestContent.IceFloeA, ForestContent.IceFloeB, ForestContent.IceFloeC };
        static readonly string[] States = { "State_0", "State_1", "State_2", "State_3" };
        // without the models: whole, cracked, about to go, water
        static readonly Color[] Plain = { new Color(0.55f, 0.71f, 0.78f), new Color(0.72f, 0.84f, 0.88f), new Color(0.37f, 0.55f, 0.64f), new Color(0.12f, 0.24f, 0.31f) };
        static readonly Color PlainFirm = new Color(0.93f, 0.95f, 0.96f);
        static readonly Color Warning = new Color(1f, 0.29f, 0.21f);

        struct Look
        {
            public Mesh Mesh;
            public Matrix4x4 At;
        }

        sealed class Swimmer
        {
            public Health Body;
            public Vector2 Out;
            public float Until;
        }

        LakeIceGrid grid;
        // when the player last put a load on each floe
        readonly float[] playerAt = new float[LakeIceGrid.Count];
        readonly Look[,] looks = new Look[3, 4];
        Look safe;
        readonly List<Mesh> loose = new List<Mesh>();
        readonly MeshFilter[] squares = new MeshFilter[SquaresX * SquaresZ];
        readonly bool[] dirty = new bool[SquaresX * SquaresZ];
        readonly CombineInstance[][] parts = new CombineInstance[Square * Square + 1][];
        readonly List<int> cells = new List<int>(Square * Square);
        readonly MeshRenderer[] plain = new MeshRenderer[LakeIceGrid.Count];
        readonly List<Swimmer> swimmers = new List<Swimmer>();
        readonly Stack<Swimmer> spare = new Stack<Swimmer>();
        readonly WarnMark[] marks = new WarnMark[3];
        readonly NavMeshObstacle[] holes = new NavMeshObstacle[MostHoles];
        System.Func<Vector2, bool> room;
        PlayerWeapon weapon;
        Material ice;
        float heard, shotsSeen;
        bool playerShot;

        public LakeIceGrid Grid => grid;

        public static LakeIce Create(Transform parent, int seed)
        {
            var go = new GameObject("Lake Ice");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<LakeIce>();
            made.Build(seed);
            return made;
        }

        // ---------- the picture ----------

        void Build(int seed)
        {
            grid = new LakeIceGrid(seed);
            room = HasRoom;
            for (int i = 0; i < playerAt.Length; i++)
                playerAt[i] = float.NegativeInfinity;
            heard = shotsSeen = Time.time;
            if (!FindLooks())
                Boxes();
            else
                for (int i = 0; i < squares.Length; i++)
                    Draw(i);
            Rim();
            // the scene brings the floor along, the NavMesh was made on it
            if (GameObject.Find("Floor Ice") == null)
                Floor();
        }

        // Every state of every shape has one readable mesh, and all have the same material. Otherwise: plain boxes.
        bool FindLooks()
        {
            for (int shape = 0; shape < Shapes.Length; shape++)
                for (int state = 0; state < States.Length; state++)
                {
                    if (!ForestModels.MeshOf(ForestModels.Prefab(Shapes[shape]), States[state], out Mesh mesh, out Material material, out Matrix4x4 at) || !mesh.isReadable)
                        return false;
                    looks[shape, state] = new Look { Mesh = Loosen(mesh), At = at };
                    ice = material;
                }
            if (!ForestModels.MeshOf(ForestModels.Prefab(ForestContent.IceFloeSafe), null, out Mesh firm, out Material _, out Matrix4x4 place) || !firm.isReadable)
                return false;
            safe = new Look { Mesh = Loosen(firm), At = place };
            for (int i = 0; i < parts.Length; i++)
                parts[i] = new CombineInstance[i];
            return true;
        }

        Mesh Loosen(Mesh packed)
        {
            Mesh mesh = Unpacked(packed);
            loose.Add(mesh);
            return mesh;
        }

        // The builder packs its meshes to 20 bytes a vertex (MeshShrinker), and CombineMeshes takes no packed normals.
        public static Mesh Unpacked(Mesh packed)
        {
            var mesh = new Mesh { name = packed.name };
            mesh.vertices = packed.vertices;
            mesh.normals = packed.normals;
            mesh.uv = packed.uv;
            mesh.triangles = packed.triangles;
            return mesh;
        }

        static int ShapeOf(int cell) => (cell * 7 + cell / LakeIceGrid.Columns * 5) % 3;

        static int TurnOf(int cell) => (cell * 13 + cell / LakeIceGrid.Columns * 3) % 4;

        // All floes of one square as one mesh. Only when one of them looks different.
        void Draw(int square)
        {
            dirty[square] = false;
            cells.Clear();
            int x0 = square % SquaresX * Square, z0 = square / SquaresX * Square;
            for (int z = z0; z < Mathf.Min(z0 + Square, LakeIceGrid.Rows); z++)
                for (int x = x0; x < Mathf.Min(x0 + Square, LakeIceGrid.Columns); x++)
                    if (grid.IsFloe(z * LakeIceGrid.Columns + x))
                        cells.Add(z * LakeIceGrid.Columns + x);
            if (cells.Count == 0)
                return;

            CombineInstance[] into = parts[cells.Count];
            for (int i = 0; i < into.Length; i++)
            {
                int cell = cells[i];
                Vector2 c = LakeIceGrid.Center(cell);
                Look look = grid.IsFirm(cell) ? safe : looks[ShapeOf(cell), grid.Stage(cell)];
                Matrix4x4 at = Matrix4x4.TRS(new Vector3(c.x, 0f, c.y), Quaternion.Euler(0f, 90f * TurnOf(cell), 0f), Vector3.one) * look.At;
                into[i] = new CombineInstance { mesh = look.Mesh, transform = at };
            }
            if (squares[square] == null)
            {
                var go = new GameObject("Floes " + square);
                go.transform.SetParent(transform, false);
                squares[square] = go.AddComponent<MeshFilter>();
                squares[square].sharedMesh = new Mesh { name = "Floes" };
                squares[square].sharedMesh.MarkDynamic();
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = ice;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.renderingLayerMask |= NightFill.FillLayer;
            }
            squares[square].sharedMesh.Clear();
            squares[square].sharedMesh.CombineMeshes(into, true, true);
        }

        void Boxes()
        {
            for (int i = 0; i < LakeIceGrid.Count; i++)
                if (grid.IsFloe(i))
                    Box(i);
        }

        void Box(int cell)
        {
            if (plain[cell] != null)
                Destroy(plain[cell].gameObject);
            int stage = grid.Stage(cell);
            Vector2 c = LakeIceGrid.Center(cell);
            float top = stage == 3 ? 0.03f : Top;
            plain[cell] = HazardParts.Box(transform, "Floe", new Vector3(c.x, top * 0.5f, c.y), new Vector3(LakeIceGrid.Cell - 0.06f, top, LakeIceGrid.Cell - 0.06f),
                grid.IsFirm(cell) ? PlainFirm : Plain[stage]);
        }

        // A lip of snow around all floes: they are sheets, and lie a hand above the shore.
        void Rim()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const float half = LakeIceGrid.Cell * 0.5f;
            for (int i = 0; i < LakeIceGrid.Count; i++)
            {
                if (!grid.IsFloe(i))
                    continue;
                Vector2 c = LakeIceGrid.Center(i);
                for (int side = 0; side < 4; side++)
                {
                    Vector2 way = side == 0 ? Vector2.right : side == 1 ? Vector2.up : side == 2 ? Vector2.left : Vector2.down;
                    Vector2 next = c + way * LakeIceGrid.Cell;
                    if (grid.IsFloe(LakeIceGrid.IndexAt(next.x, next.y)))
                        continue;
                    var along = new Vector2(-way.y, way.x);
                    Vector2 a = c + way * half - along * (half + 0.3f), b = c + way * half + along * (half + 0.3f), slope = way * 0.55f;
                    int v = vertices.Count;
                    vertices.Add(new Vector3(a.x, Top + 0.015f, a.y));
                    vertices.Add(new Vector3(b.x, Top + 0.015f, b.y));
                    vertices.Add(new Vector3(b.x + slope.x, -0.01f, b.y + slope.y));
                    vertices.Add(new Vector3(a.x + slope.x, -0.01f, a.y + slope.y));
                    triangles.Add(v);
                    triangles.Add(v + 1);
                    triangles.Add(v + 2);
                    triangles.Add(v);
                    triangles.Add(v + 2);
                    triangles.Add(v + 3);
                }
            }
            var mesh = new Mesh { name = "Ice Rim" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            MeshRenderer renderer = HazardParts.Box(transform, "Ice Rim", Vector3.zero, Vector3.one, new Color(0.84f, 0.89f, 0.92f));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        // Everybody walks on top of the floes: a flat box under each row. A step of a hand's width, no obstacle.
        void Floor()
        {
            for (int z = 0; z < LakeIceGrid.Rows; z++)
            {
                int first = -1, last = -1;
                for (int x = 0; x < LakeIceGrid.Columns; x++)
                    if (grid.IsFloe(z * LakeIceGrid.Columns + x))
                    {
                        first = first < 0 ? x : first;
                        last = x;
                    }
                if (first < 0)
                    continue;
                Vector2 a = LakeIceGrid.Center(z * LakeIceGrid.Columns + first), b = LakeIceGrid.Center(z * LakeIceGrid.Columns + last);
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3((a.x + b.x) * 0.5f, Top - 0.1f, a.y);
                box.size = new Vector3(b.x - a.x + LakeIceGrid.Cell, 0.2f, LakeIceGrid.Cell);
            }
        }

        // ---------- every frame ----------

        public void Tick(float dt, Health player)
        {
            Listen(player);
            Load(dt);
            grid.Step(dt);
            for (int i = 0; i < grid.Changed.Count; i++)
                Changed(grid.Changed[i], player.transform.position);
            for (int i = 0; i < grid.Broke.Count; i++)
                Break(grid.Broke[i]);
            for (int i = 0; i < dirty.Length; i++)
                if (dirty[i])
                {
                    // one a frame is soon enough
                    Draw(i);
                    break;
                }
            Warn(player.transform.position);
            Swim();
        }

        void Listen(Health player)
        {
            if (weapon == null && player.TryGetComponent(out weapon))
                weapon.Fired += OnFired;
            float now = Time.time;
            if (playerShot)
            {
                Vector3 at = player.transform.position;
                grid.Shot(at.x, at.z);
                Players(at);
                playerShot = false;
            }
            var enemies = RangedEnemy.Active;
            for (int i = 0; i < enemies.Count; i++)
                if (enemies[i] != null && enemies[i].LastShotAt > shotsSeen)
                {
                    Vector3 at = enemies[i].transform.position;
                    grid.Shot(at.x, at.z);
                }
            shotsSeen = now;
            var middle = new Vector3(ForestPlan.LakeCenter.x, 0f, ForestPlan.LakeCenter.y);
            if (NoiseBus.Heard(middle, heard, out Vector3 bang) &&
                NoiseBus.Heard(bang + new Vector3(BlastHeard, 0f, 0f), heard, out Vector3 same) && (same - bang).sqrMagnitude < 0.01f)
            {
                grid.Blast(bang.x, bang.z, BlastRadius);
                // on the lake hardly anybody else throws something
                if ((player.transform.position - bang).sqrMagnitude < 18f * 18f)
                    for (int i = 0; i < LakeIceGrid.Count; i++)
                        if ((PlaceOf(i) - bang).sqrMagnitude < 36f)
                            playerAt[i] = now;
            }
            heard = now;
        }

        void OnFired() => playerShot = true;

        void Load(float dt)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead)
                    continue;
                Vector3 at = body.transform.position;
                int cell = LakeIceGrid.IndexAt(at.x, at.z);
                if (!grid.CanBreak(cell) || ForestBodies.IsHeld(body.transform) || ForestBodies.IsBoss(body))
                    continue;
                if (grid.IsHole(cell))
                {
                    Fall(body);
                    continue;
                }
                // whoever is at home here knows where it holds
                if (ForestBodies.KnowsTheWay(body))
                    continue;
                if (body.Team == Team.Player)
                    Players(at);
                Vector3 speed = body.TryGetComponent(out CharacterController controller) ? controller.velocity : Vector3.zero;
                speed.y = 0f;
                grid.Stand(at.x, at.z, speed.sqrMagnitude > FootstepTracker.RunSpeed * FootstepTracker.RunSpeed, dt);
            }
        }

        // It looks different now.
        void Changed(int cell, Vector3 player)
        {
            if (ice != null)
                dirty[cell / LakeIceGrid.Columns / Square * SquaresX + cell % LakeIceGrid.Columns / Square] = true;
            else
                Box(cell);
            Vector3 at = PlaceOf(cell);
            if ((at - player).sqrMagnitude > SoundWithin * SoundWithin)
                return;
            int stage = grid.Stage(cell);
            if (stage == 1 || stage == 2)
            {
                ForestSounds.Play("ice_crack", at, 0.5f + 0.25f * stage, 1.25f - 0.2f * stage);
                ForestPuffs.Burst(at, 1.2f, ForestPuffs.Snow, 3 * stage, 0.6f);
            }
            else if (stage == 0)
            {
                Block(cell, false);
                ForestSounds.Play("ice_freeze", at, 0.3f);
            }
        }

        static Vector3 PlaceOf(int cell)
        {
            Vector2 c = LakeIceGrid.Center(cell);
            return new Vector3(c.x, Top, c.y);
        }

        // The last moment: a red ring that fills. The nearest three are enough.
        void Warn(Vector3 player)
        {
            int used = 0;
            for (int i = 0; i < LakeIceGrid.Count && used < marks.Length; i++)
            {
                if (!grid.IsBreaking(i))
                    continue;
                Vector3 at = PlaceOf(i);
                if ((at - player).sqrMagnitude > SoundWithin * SoundWithin)
                    continue;
                marks[used] ??= WarnMark.Disc(Warning);
                marks[used++].ShowDisc(at + Vector3.up * 0.03f, LakeIceGrid.Cell * 0.5f, grid.Warned(i));
            }
            for (; used < marks.Length; used++)
                marks[used]?.Hide();
        }

        void Break(int cell)
        {
            Vector3 at = PlaceOf(cell);
            ForestSounds.Play("ice_break", at);
            ForestPuffs.Burst(at, 1.4f, ForestPuffs.Water, 14, 1.4f);
            NoiseBus.Emit(at, 16f);
            Block(cell, true);
        }

        // Enemies walk around open water.
        void Block(int cell, bool on)
        {
            Vector3 at = PlaceOf(cell);
            for (int i = 0; i < holes.Length; i++)
            {
                bool here = holes[i] != null && holes[i].enabled && (holes[i].transform.position - at).sqrMagnitude < 0.1f;
                if (!on && here)
                    holes[i].enabled = false;
                if (!on || holes[i] != null && holes[i].enabled)
                    continue;
                if (holes[i] == null)
                {
                    var go = new GameObject("Hole");
                    go.transform.SetParent(transform, false);
                    holes[i] = go.AddComponent<NavMeshObstacle>();
                    holes[i].shape = NavMeshObstacleShape.Box;
                    holes[i].size = new Vector3(LakeIceGrid.Cell - 0.3f, 1f, LakeIceGrid.Cell - 0.3f);
                    holes[i].carving = true;
                }
                holes[i].transform.position = at;
                holes[i].enabled = true;
                return;
            }
        }

        // ---------- in the water ----------

        bool HasRoom(Vector2 at) => ForestBodies.HasRoom(new Vector3(at.x, Top, at.y));

        void Fall(Health body)
        {
            Transform t = body.transform;
            if (!ForestBodies.CanHold(t))
                return;
            Vector3 p = t.position;
            Vector2 way = grid.NearestFirm(p.x, p.z, room);
            ForestSounds.Play("ice_splash", p);
            ForestPuffs.Burst(new Vector3(p.x, Top, p.z), 0.7f, ForestPuffs.Water, 14, 1.8f);
            ForestBodies.Hurt(body, FallDamage, gameObject, PlayersDoing(body, LakeIceGrid.IndexAt(p.x, p.z)));
            if (body == null || body.IsDead)
            {
                // the body can be searched on the shore
                if (t != null && body != null && body.Team == Team.Enemy)
                    ForestBodies.Move(t, Standing(way, t));
                return;
            }
            ForestBodies.Hold(t, new Vector3(p.x, p.y - Sunk, p.z), WetSeconds);
            if (body.Team == Team.Enemy)
                KnockbackReceiver.Stun(body.gameObject, WetSeconds);
            Swimmer swimmer = spare.Count > 0 ? spare.Pop() : new Swimmer();
            swimmer.Body = body;
            swimmer.Out = way;
            swimmer.Until = Time.time + WetSeconds;
            swimmers.Add(swimmer);
        }

        // The player shot or blew up this floe, ran over it, or was hunted across the lake: whoever drowns is his kill.
        bool PlayersDoing(Health body, int cell) => cell >= 0 && Time.time - playerAt[cell] < LakeIceGrid.FrozenAfter + 2f ||
            body.TryGetComponent(out RangedEnemy enemy) && enemy.IsEngaged && enemy.TargetIsPlayer;

        void Players(Vector3 at)
        {
            int cell = LakeIceGrid.IndexAt(at.x, at.z);
            if (cell >= 0)
                playerAt[cell] = Time.time;
        }

        static Vector3 Standing(Vector2 at, Transform body) => new Vector3(at.x, Top + ForestBodies.Middle * body.lossyScale.y + 0.04f, at.y);

        void Swim()
        {
            for (int i = swimmers.Count - 1; i >= 0; i--)
                if (swimmers[i].Body == null || swimmers[i].Body.IsDead || Time.time >= swimmers[i].Until)
                    ClimbOut(i);
        }

        void ClimbOut(int index)
        {
            Swimmer swimmer = swimmers[index];
            swimmers.RemoveAt(index);
            Health body = swimmer.Body;
            swimmer.Body = null;
            spare.Push(swimmer);
            if (body == null)
                return;
            ForestBodies.Free(body.transform);
            ForestBodies.Move(body.transform, Standing(swimmer.Out, body.transform));
            if (body.IsDead)
                return;
            ForestBodies.Slow(body.transform, SlowFactor, SlowSeconds);
            ForestPuffs.Burst(body.transform.position - Vector3.up, 0.5f, ForestPuffs.Water, 6);
        }

        // The raid is over: nobody stays in the water.
        public void Rescue()
        {
            for (int i = swimmers.Count - 1; i >= 0; i--)
                ClimbOut(i);
            foreach (WarnMark mark in marks)
                mark?.Hide();
        }

        void OnDestroy()
        {
            if (weapon != null)
                weapon.Fired -= OnFired;
            foreach (WarnMark mark in marks)
                mark?.Destroy();
            foreach (MeshFilter square in squares)
                if (square != null)
                    Destroy(square.sharedMesh);
            foreach (Mesh mesh in loose)
                Destroy(mesh);
        }
    }
}
