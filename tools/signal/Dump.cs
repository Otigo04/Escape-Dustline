using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Dustline.Raid;
using UnityEngine;

// Writes everything Signal Mountain is made of into one JSON file and checks it, without the Unity editor (dump.sh).
static class Program
{
    static int Main(string[] args)
    {
        string[] folders = File.ReadAllLines(args[1]);
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
        {
            string file = new AssemblyName(e.Name).Name + ".dll";
            string path = folders.Select(f => Path.Combine(f, file)).FirstOrDefault(File.Exists);
            return path != null ? Assembly.LoadFrom(path) : null;
        };
        return Run(args[0]);
    }

    static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    static string V(Vector3 v) => $"[{N(v.x)},{N(v.y)},{N(v.z)}]";
    static string List<T>(IEnumerable<T> items, Func<T, string> text) => "[" + string.Join(",\n", items.Select(text)) + "]";
    static string Mesh(SignalGround.Surface s) => $"{{\"v\":{List(s.Vertices, V)},\"t\":[{string.Join(",", s.Triangles)}]}}";
    static string Piece(string p, Vector3 at, float yaw, Vector3 scale) => $"[\"{p}\",{V(at)},{N(yaw)},{V(scale)}]";

    static int Run(string file)
    {
        var json = new StringBuilder("{");
        json.Append("\"levels\":" + List(Enumerable.Range(0, SignalPlan.Levels), i => Mesh(SignalGround.Level(i))));
        json.Append(",\"slopes\":" + Mesh(SignalGround.Slopes()) + ",\"faces\":" + Mesh(SignalGround.Faces()));
        json.Append(",\"cliffs\":" + List(SignalGround.Cliffs(), c => Piece(c.Piece, c.Position, c.Yaw, c.Scale)));
        json.Append(",\"outside\":" + Mesh(SignalGround.Outside()) + ",\"around\":" + List(SignalGround.Around(), c => Piece(c.Piece, c.Position, c.Yaw, c.Scale)));
        json.Append(",\"yards\":" + List(SignalLayout.Yards, y => $"[{V(SignalLayout.On(y.Center.x, y.Center.y))},{N(y.Radius.x)},{N(y.Radius.y)},{(y.Paved ? 1 : 0)},{y.Rings}]"));
        json.Append(",\"patches\":" + List(SignalDressing.Patches(), p => $"[{p.Kind},{V(p.Center)},{N(p.Radius.x)},{N(p.Radius.y)}]"));
        json.Append(",\"buildings\":" + List(SignalLayout.Buildings, b => Piece(b.Model, b.Position, 0f, Vector3.one)));
        json.Append(",\"props\":" + List(SignalLayout.Props, s => Piece(s.Piece, s.Position, s.Yaw, Vector3.one * s.Scale)));
        json.Append(",\"dressing\":" + List(SignalDressing.Generate(), s => Piece(s.Piece, s.Position, s.Yaw, Vector3.one * SignalDressing.Scale(s))));
        json.Append(",\"ramps\":" + List(SignalPlan.Ramps, r => $"[\"{r.Id}\",{(r.AlongX ? 1 : 0)},{V(r.At(0f))},{N(r.Width)}]"));
        json.Append(",\"landings\":" + List(SignalLayout.Landings, l => $"[{(l.Street ? 1 : 0)},{N(l.Height)},{List(l.Corners(0f).Concat(l.Corners(0.55f)), c => $"[{N(c.x)},{N(c.y)}]")}]"));
        json.Append(",\"lake\":[" + string.Join(",", new[] { SignalLayout.LakeCenter.x, SignalLayout.LakeCenter.y, SignalLayout.LakeRadius.x, SignalLayout.LakeRadius.y }.Select(N)) + "]");
        json.Append(",\"roads\":" + List(SignalLayout.Roads, r =>
        {
            var points = new List<Vector3>();
            for (float d = 0f; d < r.Length + 0.6f; d += 1f)
            {
                r.Sample(Mathf.Min(d, r.Length), out Vector2 at, out _);
                points.Add(new Vector3(at.x, SignalPlan.GroundAt(at.x, at.y), at.y));
            }
            return $"[\"{r.Id}\",{N(r.Width)},{(r.Kind == RoadKind.Street ? 1 : 0)},{List(points, V)}]";
        }));
        File.WriteAllText(file, json + "}");

        var problems = SignalCheck.Problems();
        bool Holds(SignalGround.Solid s, Vector3 p)
        {
            Vector3 q = p - s.Center;
            float a = -s.Yaw * Mathf.Deg2Rad, x = q.x * Mathf.Cos(a) + q.z * Mathf.Sin(a), z = -q.x * Mathf.Sin(a) + q.z * Mathf.Cos(a);
            return Mathf.Abs(x) < s.Size.x * 0.5f && Mathf.Abs(q.y) < s.Size.y * 0.5f && Mathf.Abs(z) < s.Size.z * 0.5f;
        }
        List<SignalGround.Solid> solids = SignalGround.Solids();
        foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
            for (float d = -1f; d <= SignalPlan.Ramp.Length + 1f; d += 0.5f)
                foreach (SignalGround.Solid s in solids.Where(s => Holds(s, r.At(d) + Vector3.up)))
                    problems.Add($"{s.Name} blocks the ramp {r.Id} at {d}");
        Vector2 from = SignalLayout.BridgeFrom, to = SignalLayout.BridgeTo;
        for (float d = -1.5f; d <= Vector2.Distance(from, to) + 1.5f; d += 0.25f)
        {
            Vector2 at = from + (to - from).normalized * d;
            foreach (SignalGround.Solid s in solids.Where(s => Holds(s, new Vector3(at.x, SignalGround.BridgeHeight + 1f, at.y))))
                problems.Add($"{s.Name} blocks the bridge at {d}");
        }
        foreach (string p in problems)
            Console.WriteLine(p);
        Console.WriteLine($"{SignalGround.Cliffs().Count} cliffs, {SignalLayout.Buildings.Length} buildings, {SignalLayout.Props.Count} props, dressing: " +
            string.Join(", ", SignalDressing.Generate().GroupBy(s => s.Piece).Select(g => $"{g.Count()} {g.Key}")));
        Console.WriteLine($"{problems.Count} problems");
        return problems.Count == 0 ? 0 : 1;
    }
}
