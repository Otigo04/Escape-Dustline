namespace Dustline.Combat
{
    // Implemented by components that can make their owner immune to damage for a while (e.g. the dodge).
    public interface IInvulnerable
    {
        bool IsInvulnerable { get; }
    }
}
