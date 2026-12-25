using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Dustline.Raid
{
    // The small dressing of a map nothing in the scene knows about: a mailbox, a bicycle or a vegetable bed is drawn, but has
    // no collider, so neither the NavMesh nor a ray finds it, and the animals walked right through. Built once a raid from the
    // plans the map builders set the same pieces down with. Everything solid is asked from the physics (WildLife).
    // Plain C#, in the plane.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class AnimalGround
    {
        // no collider and no obstacle either: what gives way, hangs overhead or on a wall, or is the ground itself
        static readonly Regex passable = new Regex(
            "Grass|Flower|Crop|Poppies|Fern|Ivy|Graffiti|Mural|NeonSign|StringLights|LightChain|Lampions|Lanterns|Icicles|Awning|Balcony|Laundry|Arch|" +
            "Bridge|Plank|Platform|Ramp|Belt|Jetty|Dock_Corner|Steps|Ladder|Stair|Dune|Crater|PatrolPath|IceFloe|Net_Fish");
        // flatter than this it is a mark on the ground; bigger than this it is a place, and has a floor of its own
        const float Flat = 0.2f, Place = 5.5f;

        public static bool InTheWay(SuburbsKit.Piece piece) =>
            !piece.Solid && piece.Size.y >= Flat && Mathf.Max(piece.Size.x, piece.Size.z) <= Place && !passable.IsMatch(piece.Name);

        readonly struct Block
        {
            public readonly Vector2 At, Half, Right;

            public Block(Vector2 at, Vector2 half, float yaw)
            {
                At = at;
                Half = half;
                float a = yaw * Mathf.Deg2Rad;
                Right = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
            }

            public bool Touches(Vector2 p, float radius)
            {
                Vector2 off = p - At;
                float x = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(off, Right)) - Half.x), z = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(off, new Vector2(-Right.y, Right.x))) - Half.y);
                return x * x + z * z < radius * radius;
            }
        }

        const float Cell = 6f;
        // the largest animal
        const float Most = 0.5f;
        readonly Dictionary<Vector2Int, List<Block>> cells = new Dictionary<Vector2Int, List<Block>>();

        public int Count { get; private set; }

        public void Add(Vector2 at, Vector2 size, float yaw)
        {
            var block = new Block(at, size * 0.5f, yaw);
            float reach = size.magnitude * 0.5f + Most;
            Vector2Int from = CellOf(at - Vector2.one * reach), to = CellOf(at + Vector2.one * reach);
            for (int x = from.x; x <= to.x; x++)
                for (int y = from.y; y <= to.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!cells.TryGetValue(cell, out List<Block> list))
                        cells[cell] = list = new List<Block>();
                    list.Add(block);
                }
            Count++;
        }

        static Vector2Int CellOf(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell));

        // Does an animal of this radius stand in something here?
        public bool Blocked(Vector3 at, float radius)
        {
            var p = new Vector2(at.x, at.z);
            if (!cells.TryGetValue(CellOf(p), out List<Block> list))
                return false;
            foreach (Block block in list)
                if (block.Touches(p, radius))
                    return true;
            return false;
        }

        // The same for a straight way.
        public bool Blocked(Vector3 from, Vector3 to, float radius)
        {
            if (Count == 0)
                return false;
            int steps = Mathf.Max(1, Mathf.CeilToInt(ArrivalPlan.Flat(from, to) / 0.15f));
            for (int i = 0; i <= steps; i++)
                if (Blocked(Vector3.Lerp(from, to, i / (float)steps), radius))
                    return true;
            return false;
        }

        void Add(SuburbsKit.Piece piece, Vector3 at, float yaw)
        {
            if (InTheWay(piece))
                Add(new Vector2(at.x, at.z), new Vector2(piece.Size.x, piece.Size.z), yaw);
        }

        void Add(IEnumerable<PropSpot> spots, System.Func<string, SuburbsKit.Piece> info)
        {
            foreach (PropSpot s in spots)
                Add(info(s.Piece), s.Position, s.Yaw);
        }

        // Everything of that kind on a map. Pieces of a variant that is not there this raid count too: a small way around
        // nothing. The Suburbs take half a second, so not on the main thread (WildLife).
        public static AnimalGround Of(string mapId)
        {
            var ground = new AnimalGround();
            switch (mapId)
            {
                case "valeria":
                    ground.Add(ValeriaDressing.Generate(), ValeriaKit.Info);
                    foreach (ValeriaLayout.Prop p in ValeriaLayout.Props)
                        ground.Add(ValeriaKit.Info(p.Piece), p.Position, p.Yaw);
                    break;
                case "suburbs":
                    System.Func<string, SuburbsKit.Piece> suburbs = piece => SuburbsKit.Props[piece];
                    ground.Add(SuburbsDressing.Generate(), suburbs);
                    ground.Add(SuburbsDressing.OnRoads(), suburbs);
                    ground.Add(SuburbsDressing.Stories(), suburbs);
                    foreach (SuburbsLayout.Prop p in SuburbsLayout.Props)
                        ground.Add(suburbs(p.Piece), p.Position, p.Yaw);
                    // the dead under their tarps
                    foreach (var (x, z, yaw) in SuburbsLayout.Bodies)
                        ground.Add(new Vector2(x, z), new Vector2(0.8f, 1.9f), yaw);
                    break;
                case "fields":
                    ground.Add(HarvestDressing.Generate(), HarvestKit.Info);
                    foreach (var p in HarvestLayout.Props)
                        ground.Add(HarvestKit.Info(p.Piece), p.Position, p.Yaw);
                    break;
                case "depot":
                    ground.Add(DepotDressing.Generate(), DepotKit.Info);
                    foreach (var p in DepotLayout.Props)
                        ground.Add(DepotKit.Info(p.Piece), p.Position, p.Yaw);
                    break;
                case "quarry":
                    ground.Add(QuarryDressing.Generate(), QuarryKit.Info);
                    foreach (var p in QuarryLayout.Props)
                        ground.Add(QuarryKit.Info(p.Piece), p.Position, p.Yaw);
                    break;
                case "oldtown":
                    foreach (OldTownLayout.Prop p in OldTownLayout.Props)
                        if (p.Level == 0)
                            ground.Add(OldTownKit.Info(p.Piece), p.Position, p.Yaw);
                    break;
                case "checkpoint":
                    foreach (CheckpointLayout.Prop p in CheckpointLayout.Props)
                        if (p.Level == 0)
                            ground.Add(CheckpointKit.Info(p.Piece), p.Position, p.Yaw);
                    break;
                case "mine":
                    foreach (MineSpot s in MineDressing.Generate())
                        if (MineKit.Info(s.Piece).Solid)
                            ground.Add(MineKit.Info(s.Piece), s.Position, s.Yaw);
                    foreach (var p in MineLayout.Props)
                        ground.Add(MineKit.Info(p.Piece), p.Position, p.Yaw);
                    break;
                case "harbor":
                    foreach (HarborLayout.Prop p in HarborLayout.Props)
                        if (p.Level == 0)
                            ground.Add(HarborKit.Info(p.Piece), p.Position, p.Yaw);
                    break;
            }
            return ground;
        }
    }
}
