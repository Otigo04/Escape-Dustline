using UnityEngine;

namespace Dustline.Raid
{
    // The prefabs of the raider camps, one per size, their crates and their alarm. Lives in Resources/Camps/RaiderCampContent,
    // written by Dustline > Build Raider Camps.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class RaiderCampContent : ScriptableObject
    {
        // by CampSize
        public GameObject[] camps = new GameObject[0];
        public GameObject[] crates = new GameObject[0];
        public GameObject siren;
        // everything a stronghold is put together from (Raid/Forts), found by the name of its model
        public GameObject[] pieces = new GameObject[0];

        static RaiderCampContent cached;

        public GameObject Camp(CampSize size) => At(camps, size);
        public GameObject Crate(CampSize size) => At(crates, size);

        // null before the builder has run
        public GameObject Piece(string model)
        {
            for (int i = 0; i < pieces.Length; i++)
                if (pieces[i] != null && pieces[i].name == PiecePrefix + model)
                    return pieces[i];
            return null;
        }

        public const string PiecePrefix = "RaiderFort_";

        static GameObject At(GameObject[] list, CampSize size) => (int)size < list.Length ? list[(int)size] : null;

        public static RaiderCampContent Load()
        {
            if (cached == null)
                cached = Resources.Load<RaiderCampContent>("Camps/RaiderCampContent");
            return cached;
        }
    }
}
