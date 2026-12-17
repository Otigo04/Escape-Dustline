using System;

namespace Dustline.Profile
{
    // What the player character looks like. Ids refer to cosmetics (empty = nothing worn),
    // colors are indexes into the palettes in CharacterPalette. Public fields for JsonUtility.
    [Serializable]
    public class Appearance
    {
        public int skinTone;
        public int hairColor;
        public string hair = "hair_short";
        public string hat = "";
        public string top = "top_basic";
        public string pants = "pants_basic";
        public string backpack = "";

        public Appearance Copy() => (Appearance)MemberwiseClone();
    }
}
