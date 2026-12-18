using UnityEngine;

namespace Dustline.BaseBuilding
{
    // Shared data of everything that can stand on the base plot. Names are in-game labels, so they are English.
    public abstract class PlaceableDefinition : ScriptableObject
    {
        // Stable id used in save files. Never change it once players could own the object.
        [SerializeField] string id;
        [SerializeField] string displayName = "Object";

        // Size in cells at rotation 0 (1 cell = 1 m).
        [SerializeField, Min(1)] int width = 1;
        [SerializeField, Min(1)] int depth = 1;

        // Placeholder look until real models exist.
        [SerializeField] Color color = Color.gray;
        [SerializeField, Min(0.1f)] float height = 1f;

        // Real 3D model (Blender FBX). If empty, a colored box is used.
        [SerializeField] GameObject model;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public int Width => Mathf.Max(1, width);
        public int Depth => Mathf.Max(1, depth);
        public Color Color => color;
        public float Height => Mathf.Max(0.1f, height);
        public GameObject Model => model;

        public abstract PlaceableKind Kind { get; }

        // Price in the shop.
        public virtual int CoinCost => 0;
        public virtual int CrystalCost => 0;

        public PlaceableInfo ToInfo() => new PlaceableInfo(Id, Width, Depth, Kind);

        protected void Setup(string id, string displayName, int width, int depth, Color color, float height)
        {
            name = displayName;
            this.id = id;
            this.displayName = displayName;
            this.width = width;
            this.depth = depth;
            this.color = color;
            this.height = height;
        }
    }
}
