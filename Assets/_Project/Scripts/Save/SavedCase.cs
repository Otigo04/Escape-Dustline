using System;
using System.Collections.Generic;

namespace Dustline.Save
{
    // One bought storage case: its size level and the place of every item in it.
    [Serializable]
    public class SavedCase
    {
        public string id;
        public int level;
        public List<SavedCell> cells = new List<SavedCell>();
    }
}
