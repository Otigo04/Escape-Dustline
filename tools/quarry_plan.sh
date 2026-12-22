#!/bin/bash
# The numbers of Kestrel Quarry without Unity: prints the problems QuarryCheck finds and draws the top view.
#   bash tools/quarry_plan.sh [plan.png]
# Needs a project that Unity has compiled once, like compile-check.sh (DUSTLINE_LIBRARY, UNITY_EDITORS).
here="$(cd "$(dirname "$0")/.." && pwd)"
main="${DUSTLINE_LIBRARY:-$(dirname "$(git -C "$here" rev-parse --path-format=absolute --git-common-dir)")}"
version="$(sed -n 's/^m_EditorVersion: //p' "$here/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
sdk="$(ls -d "/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/DotNetSdk" \
  "${UNITY_EDITORS:-D:/Unity}/$version/Editor/Data/DotNetSdk" 2>/dev/null | head -1)"
csc="$(ls "$sdk"/sdk/*/Roslyn/bincore/csc.dll | head -1)"
out="$(mktemp -d)"; picture="${1:-$out/plan.png}"
trap 'rm -rf "$out"' EXIT
if command -v cygpath >/dev/null; then here="$(cygpath -m "$here")"; main="$(cygpath -m "$main")"; o="$(cygpath -m "$out")"; picture="$(cygpath -am "$picture")"; else o="$out"; fi
cd "$main" || exit 2
rsp="$(ls -t Library/Bee/artifacts/*E.dag/Dustline.rsp | head -1)"
tr -d '\r' < "$rsp" | grep -vE '^"?[^-/].*\.cs"?$|^[-/](out|refout|analyzer|additionalfile|generatedfilesout|doc|pdb)[:=]' > "$out/base.rsp"
{ cat "$out/base.rsp"; echo "-out:\"$o/Dustline.dll\""; find "$here/Assets/_Project/Scripts" -name '*.cs' | sed 's/.*/"&"/'; } > "$out/game.rsp"
"$sdk/dotnet" "$csc" -nologo -noconfig "@$o/game.rsp" | grep error | sort -u | head -20
[ -f "$out/Dustline.dll" ] || exit 1
cat > "$out/Program.cs" <<'CS'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Dustline.Raid;
using UnityEngine;

static class Program
{
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string[] folders = args.Skip(1).ToArray();
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
        {
            string file = folders.Select(f => Path.Combine(f, new AssemblyName(e.Name).Name + ".dll")).FirstOrDefault(File.Exists);
            return file == null ? null : Assembly.LoadFrom(Path.GetFullPath(file));
        };
        return Plan.Write(args[0]);
    }
}

static class Plan
{
    static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    static string S(string s) => s == null ? "null" : "\"" + s + "\"";
    static string L(IEnumerable<string> items) => "[" + string.Join(",", items) + "]";
    static string P(Vector2 p) => L(new[] { N(p.x), N(p.y) });
    static string P(Vector3 p) => P(new Vector2(p.x, p.z));
    static string B(DepotCheck.Box b) => L(new[] { S(b.Name), N(b.Center.x), N(b.Center.y), N(b.Half.x), N(b.Half.y), N(b.Yaw), S(b.Variant) });
    static string Q(PropSpot p) => L(new[] { S(p.Piece), P(p.Position), N(QuarryKit.Info(p.Piece).Size.x * 0.5f * QuarryDressing.Scale(p)), N(QuarryKit.Info(p.Piece).Size.z * 0.5f * QuarryDressing.Scale(p)), N(p.Yaw) });

    public static int Write(string path)
    {
        var parts = new Dictionary<string, string>
        {
            ["walls"] = L(QuarryWalls.Pieces().Select(w => L(new[] { S(w.Model), P(w.Position), N(QuarryKit.Info(w.Model).Size.x * 0.5f * w.Scale.x), N(QuarryKit.Info(w.Model).Size.z * 0.5f), N(w.Yaw) }))),
            ["behind"] = L(QuarryWalls.Behind().Select(w => L(new[] { S(w.Model), P(w.Position), N(QuarryKit.Info(w.Model).Size.x * 0.5f * w.Scale.x), N(QuarryKit.Info(w.Model).Size.z * 0.5f), N(w.Yaw) }))),
            ["ramps"] = L(QuarryPlan.Ramps.Select(r => L(new[] { S(r.Id), P(r.From), P(r.To), N(r.Width), r.Buried ? "1" : "0" }))),
            ["roads"] = L(QuarryLayout.Roads.Select(r => L(new[] { S(r.Id), S(r.Kind.ToString()), N(r.Width), L(r.Points.Select(P)) }))),
            ["haul"] = L(QuarryLayout.HaulRoad.Select(P)),
            ["yards"] = L(QuarryLayout.Yards.Select(y => L(new[] { P(y.Center), P(y.Radius) }))),
            ["heaps"] = L(QuarryLayout.Heaps.Select(h => L(new[] { P(h.Position), N(h.Radius) }))),
            ["lanes"] = L(QuarryCheck.Lanes().Select(B)),
            ["rubble"] = L(QuarryCheck.Rubble().Select(B)),
            ["solids"] = L(QuarryCheck.Solids().Select(B)),
            ["structures"] = L(QuarryLayout.Structures.Select(s => L(new[] { S(s.Id), P(s.Center), N(s.Size.x * 0.5f), N(s.Size.y * 0.5f), L(s.Doors.Select((d, i) => P(s.Door(i)))) }))),
            ["props"] = L(QuarryLayout.Props.Select(p => L(new[] { S(p.Piece), P(new Vector2(p.X, p.Z)), N(QuarryKit.Info(p.Piece).Size.x * 0.5f), N(QuarryKit.Info(p.Piece).Size.z * 0.5f), N(p.Yaw), S(p.Variant) }))),
            ["dressing"] = L(QuarryDressing.Generate().Select(Q)),
            ["outside"] = L(QuarryDressing.Outside().Select(Q)),
            ["containers"] = L(QuarryLayout.Containers.Select(c => L(new[] { S(c.Model), P(c.At), S(c.Variant) }))),
            ["squads"] = L(QuarryLayout.Squads.Select(s => L(new[] { S(s.Id), P(s.Position), s.Boss ? "1" : "0", L(s.Waypoints.Select(P)) }))),
            ["quests"] = L(QuarryLayout.QuestPlaces.Select(q => L(new[] { S(q.Id), P(q.At), N(q.Radius) }))),
            ["exits"] = L(QuarryLayout.Exits.Select(e => L(new[] { S(e.Id), P(e.Position) }))),
            ["starts"] = L(QuarryLayout.PlayerStarts.Select(P)),
            ["reinforcements"] = L(QuarryLayout.ReinforcementSpots.Select(P)),
            ["boxes"] = L(QuarryLayout.BlastBoxes.Select(b => P(b.Position))),
            ["blasts"] = L(QuarryLayout.BlastSites.Select(b => P(b.Center))),
            ["rocks"] = L(QuarryLayout.LooseRocks.Select(r => P(r.Position))),
            ["caches"] = L(QuarryLayout.FalconCaches.Select(P)),
            ["camps"] = L(QuarryLayout.FalconCamps.Select(P)),
            ["charges"] = L(QuarryLayout.ChargeChain.Select(P)),
            ["seats"] = L(QuarryLayout.LunchSeats.Select(P)),
            ["ropeway"] = L(QuarryPlan.Ropeway.Select(P)),
        };
        File.WriteAllText(path, "{" + string.Join(",\n", parts.Select(p => S(p.Key) + ":" + p.Value)) + "}");
        List<string> problems = QuarryCheck.Problems();
        foreach (string p in problems)
            Console.WriteLine(p);
        Console.WriteLine($"{problems.Count} problems; {QuarryDressing.Generate().Count} small things, {QuarryLayout.Containers.Length} crates, {QuarryLayout.Squads.Length} squads");
        return 0;
    }
}
CS
{ cat "$out/base.rsp"; echo "-target:exe"; echo "-r:\"$o/Dustline.dll\""; echo "-out:\"$o/plan.dll\""; echo "\"$o/Program.cs\""; } | grep -viE '^[-/]target:library' > "$out/plan.rsp"
"$sdk/dotnet" "$csc" -nologo -noconfig "@$o/plan.rsp" | grep error
[ -f "$out/plan.dll" ] || exit 1
runtime="$(basename "$(ls -d "$sdk"/shared/Microsoft.NETCore.App/* | tail -1)")"
echo "{\"runtimeOptions\":{\"tfm\":\"net10.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$runtime\"}}}" > "$out/plan.runtimeconfig.json"
managed="$(dirname "$sdk")/Managed"
"$sdk/dotnet" "$o/plan.dll" "$o/layout.json" "$o" "$managed/UnityEngine" "$managed" "$main/Library/ScriptAssemblies" || exit 1
PYTHONUTF8=1 python "$here/tools/quarry_plan.py" "$o/layout.json" "$picture" && echo "$picture"
