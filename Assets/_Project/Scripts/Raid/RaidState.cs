namespace Dustline.Raid
{
    public enum RaidState
    {
        Running,
        Extracted,
        Died,
        // the host of a co-op raid is gone: everybody keeps what they came with, nothing was won
        BrokenOff
    }
}
