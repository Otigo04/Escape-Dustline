using System;

namespace Dustline.Profile
{
    // The life of the survivor in numbers, shown on the character screen. Public fields for JsonUtility.
    [Serializable]
    public class PlayerStats
    {
        public int raids;
        public int extractions;
        public int deaths;
        public int scavengerKills;
        public int raiderKills;
        public int bossKills;
        public int containersSearched;
        public int bodiesSearched;
        public int itemsLooted;
        public int shotsFired;
        public int shotsHit;
        public int grenadesThrown;
        public int lootValue;
        // the best single raid (older files: 0, the next raid sets them)
        public int bestLootValue;
        public int bestKills;

        public int Kills => scavengerKills + raiderKills + bossKills;
        public float Accuracy => shotsFired > 0 ? Math.Min(1f, shotsHit / (float)shotsFired) : 0f;
        public float SurvivalRate => raids > 0 ? extractions / (float)raids : 0f;

        public PlayerStats Copy() => (PlayerStats)MemberwiseClone();
    }
}
