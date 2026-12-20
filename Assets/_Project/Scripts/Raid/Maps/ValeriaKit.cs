using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The few pieces only Valeria Village has (tools/blender/make_valeria_kit.py, one FBX each in Folder): the windmill,
    // a grain silo, the watchtower of the guard post, the well, hay, rural fences. Everything else comes from the Suburbs
    // kit; Info answers for both.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ValeriaKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Valeria";

        public static readonly Dictionary<string, SuburbsKit.Piece> Props = new Dictionary<string, SuburbsKit.Piece>
        {
            ["Windmill"] = new SuburbsKit.Piece("Windmill", 4f, 4f, 11f, true),
            ["Silo"] = new SuburbsKit.Piece("Silo", 4.4f, 4.4f, 10f, true),
            ["Watchtower"] = new SuburbsKit.Piece("Watchtower", 3.2f, 3.2f, 7.5f, true),
            ["Well"] = new SuburbsKit.Piece("Well", 2.6f, 2.6f, 3f, true),
            ["HayBale"] = new SuburbsKit.Piece("HayBale", 1.2f, 1.4f, 1.4f, true),
            ["Haystack"] = new SuburbsKit.Piece("Haystack", 2.5f, 1f, 1.8f, true),
            ["Fence_Rural"] = new SuburbsKit.Piece("Fence_Rural", 3f, 0.2f, 1.2f, true),
            ["Trough"] = new SuburbsKit.Piece("Trough", 2f, 0.7f, 0.6f, true),
            ["HayCart"] = new SuburbsKit.Piece("HayCart", 2f, 3.4f, 1.6f, true),
            ["Sign_Valeria"] = new SuburbsKit.Piece("Sign_Valeria", 1.8f, 0.2f, 2f, true),
        };

        public static bool Has(string piece) => Props.ContainsKey(piece);

        public static bool Known(string piece) => Has(piece) || SuburbsKit.Props.ContainsKey(piece);

        public static SuburbsKit.Piece Info(string piece) => Props.TryGetValue(piece, out SuburbsKit.Piece own) ? own : SuburbsKit.Props[piece];

        public static string PathOf(string piece) => $"{Folder}/{piece}.fbx";
    }
}
