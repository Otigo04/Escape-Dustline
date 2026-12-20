namespace Dustline.Fx
{
    // The names the game used for its sounds when they were synthesized at runtime. The synthesis is retired: these names
    // now map onto the recorded set in Assets/_Project/Audio (see Dustline.Audio.Sfx.Legacy), so CombatFx.PlaySound callers
    // keep working. New code calls Dustline.Audio.Sfx directly.
    public static class FxSynth
    {
        public enum Sound
        {
            ShotPistol, ShotRevolver, ShotSmg, ShotRifle, ShotEnemy,
            ImpactWorld, ImpactBody, PlayerHurt, EnemyDeath, Casing,
            ContainerOpen, Reveal, Rustle, Whoosh, Heartbeat, Streak,
            Explosion, Reload, DryFire
        }
    }
}
