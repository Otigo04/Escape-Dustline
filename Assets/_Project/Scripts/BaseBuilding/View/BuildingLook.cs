using System.Collections.Generic;
using UnityEngine;

namespace Dustline.BaseBuilding.View
{
    // What a building shows at its upgrade level. The model holds the parts of all levels: whatever hangs below an empty
    // "Level_04" is there from level 4 on, whatever hangs below "Until_04" only before level 4 (it gives way to something
    // better). Models without such groups look the same at every level. See tools/blender/camp/buildings.py.
    public static class BuildingLook
    {
        const string From = "Level_", Before = "Until_";

        public static bool Shows(string groupName, int level)
        {
            if (Number(groupName, From, out int first))
                return level >= first;
            return !Number(groupName, Before, out int end) || level < end;
        }

        // Takes the parts of other levels out of a freshly instantiated model, before it gets colliders and is merged.
        public static void Show(Transform model, int level)
        {
            var gone = new List<Transform>();
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t != model && !Shows(t.name, level))
                    gone.Add(t);

            foreach (Transform t in gone)
            {
                // Destroy only works at the end of the frame, so the part leaves the model right away
                t.SetParent(null, false);
                t.gameObject.SetActive(false);
                if (Application.isPlaying)
                    Object.Destroy(t.gameObject);
                else
                    Object.DestroyImmediate(t.gameObject);
            }
        }

        static bool Number(string text, string prefix, out int number)
        {
            number = 0;
            return text.StartsWith(prefix, System.StringComparison.Ordinal) && text.Length >= prefix.Length + 2
                && int.TryParse(text.Substring(prefix.Length, 2), out number);
        }
    }
}
