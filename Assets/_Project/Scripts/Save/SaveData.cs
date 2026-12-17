using System;
using System.Collections.Generic;

namespace Dustline.Save
{
    // The save file as JSON. Plain public fields, because JsonUtility only handles those.
    // Change rules: only ever add fields with sensible defaults, or bump CurrentVersion and migrate.
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        // 0 means "not set", which marks a file that is empty or not ours.
        public int version;

        public int coins;
        public int crystals;
        public List<SavedStack> storage = new List<SavedStack>();

        public static SaveData CreateEmpty() => new SaveData { version = CurrentVersion };
    }

    [Serializable]
    public class SavedStack
    {
        public string itemId;
        public int count;
    }
}
