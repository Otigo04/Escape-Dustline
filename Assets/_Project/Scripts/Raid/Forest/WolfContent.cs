using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // The wolves and what they leave (Resources/Forest/WolfContent.asset, built by Dustline > Build Wolves).
    public sealed class WolfContent : ScriptableObject
    {
        public const string ResourcePath = "Forest/WolfContent";

        public Wolf wolf;
        public Wolf alpha;
        public Wolf hound;
        public ContainerDefinition corpse;
        public ContainerDefinition alphaCorpse;
        // on top for the leader of a hunting pack (Wolf Moon)
        public LootTable moonLoot;

        public static WolfContent Load() => Resources.Load<WolfContent>(ResourcePath);

        public Wolf Prefab(WolfKind kind) => kind == WolfKind.Hound ? hound : kind == WolfKind.Alpha && alpha != null ? alpha : wolf;
    }
}
