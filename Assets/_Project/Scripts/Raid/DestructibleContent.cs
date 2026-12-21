using System;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // Where a kind of piece likes to stand (ScatterRules.Score).
    public enum ScatterSpot
    {
        // explosive barrels and canisters: by enemy camps and squads, a little by cover
        Camp,
        // crates and sandbags: next to walls, cars and other cover, a little by camps
        Cover,
        // plank fences: by buildings and cover
        Building
    }

    // The destructible pieces (Prefabs/Destructibles) and how many of each DestructibleScatter puts on each raid map.
    // Lives in Resources/Destructibles/DestructibleContent.asset, written by Dustline > Build Destructibles. Counts can be
    // changed in the asset without code; a map not listed gets none.
    [CreateAssetMenu(menuName = "Dustline/Destructible Content", fileName = "DestructibleContent")]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class DestructibleContent : ScriptableObject
    {
        [Serializable]
        public class Piece
        {
            public string id;
            public GameObject prefab;
            public DestructibleKind kind;
            public ScatterSpot spot;
            // radius of the free circle it needs on the ground
            public float footprint = 0.6f;
            // explosive pieces often stand in twos and threes (chain reactions)
            public bool clusters;
        }

        [Serializable]
        public class Count
        {
            public string piece;
            public int count;
        }

        [Serializable]
        public class MapScatter
        {
            public string mapId;
            public Count[] counts = new Count[0];
        }

        public Piece[] pieces = new Piece[0];
        public MapScatter[] maps = new MapScatter[0];

        static DestructibleContent cached;

        public Piece Find(string id) => Array.Find(pieces, p => p != null && p.id == id);

        public MapScatter For(string mapId) => Array.Find(maps, m => m != null && m.mapId == mapId);

        public static DestructibleContent Load()
        {
            if (cached == null)
                cached = Resources.Load<DestructibleContent>("Destructibles/DestructibleContent");
            return cached;
        }
    }
}
