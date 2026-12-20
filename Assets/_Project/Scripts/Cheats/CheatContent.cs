using UnityEngine;

namespace Dustline.Cheats
{
    // What the cheat menu can spawn: every enemy prefab. Lives in Resources/Cheats so development builds on the phone
    // find it too. New enemy types: add the prefab to the list in the asset.
    [CreateAssetMenu(menuName = "Dustline/Cheat Content", fileName = "CheatContent")]
    public class CheatContent : ScriptableObject
    {
        [SerializeField] GameObject[] enemies = new GameObject[0];

        public GameObject[] Enemies => enemies;

        public static CheatContent Load() => Resources.Load<CheatContent>("Cheats/CheatContent");
    }
}
