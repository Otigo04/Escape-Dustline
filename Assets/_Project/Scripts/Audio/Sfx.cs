using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Audio
{
    // The game's calls into the sound: one line at the place where something happens.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Sfx
    {
        // Enemy shots further away than this use the distant ("_far") recordings.
        public const float FarShotDistance = 15f;
        public const float FarExplosionDistance = 22f;

        sealed class WeaponIds
        {
            public string Kind, Close, Far, Suppressed;
            public bool Casing, Automatic;
        }

        static readonly Dictionary<WeaponDefinition, WeaponIds> weaponIds = new Dictionary<WeaponDefinition, WeaponIds>();
        static int shotCounter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            weaponIds.Clear();
            shotCounter = 0;
        }

        static AudioService S => AudioService.Instance;

        public static void Play(string id, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            AudioService s = S;
            if (s != null)
                s.Play(id, position, volume, pitch);
        }

        public static void PlayFlat(string id, float volume = 1f, float pitch = 1f)
        {
            AudioService s = S;
            if (s != null)
                s.PlayFlat(id, volume, pitch);
        }

        // The bell for a good find, from blue on. Null: nothing special.
        public static string FindId(Loot.Rarity rarity) =>
            rarity >= Loot.Rarity.Legendary ? "loot_legendary" : rarity == Loot.Rarity.Epic ? "loot_epic" : rarity == Loot.Rarity.Rare ? "loot_rare" : null;

        public static void Found(Loot.Rarity rarity)
        {
            string id = FindId(rarity);
            if (id != null)
                PlayFlat(id);
        }

        static WeaponIds Ids(WeaponDefinition weapon)
        {
            if (weapon == null)
                return null;
            if (!weaponIds.TryGetValue(weapon, out WeaponIds ids))
            {
                string kind = WeaponSound.ShotKind(weapon);
                ids = new WeaponIds
                {
                    Kind = kind,
                    Close = "shot_" + kind,
                    Far = "shot_" + kind + "_far",
                    Suppressed = SoundIds.Suppressed(kind),
                    Casing = WeaponSound.EjectsCasing(kind),
                    Automatic = weapon.FireInterval < 0.2f
                };
                // no recording of a bowstring yet: the swish of a throw comes closest
                if (weapon.IsSilent)
                {
                    ids.Close = ids.Far = "grenade_throw";
                    ids.Casing = false;
                }

                weaponIds[weapon] = ids;
            }

            return ids;
        }

        // A gun goes off. Player: close recording, then the brass hits the ground. Enemies: a touch lower, and
        // the distant recording once they are far away.
        public static void Shot(WeaponDefinition weapon, Team team, Vector3 position)
        {
            AudioService s = S;
            WeaponIds ids = Ids(weapon);
            if (s == null || ids == null)
                return;

            if (team == Team.Player)
            {
                s.Play(ids.Close, position, 1f, 1f, 0.02f);
                shotCounter++;
                if (ids.Casing && (!ids.Automatic || shotCounter % 3 == 0))
                {
                    Vector3 drop = position + new Vector3(Random.Range(-0.8f, 0.8f), 0f, Random.Range(-0.8f, 0.8f));
                    drop.y = Storeys.GroundAt(position, 0f) + 0.05f;
                    s.Schedule(CasingId(SurfaceMap.At(drop)), Random.Range(0.35f, 0.55f), drop, null, 1f);
                }

                return;
            }

            float distance = s.DistanceToListener(position);
            if (distance > FarShotDistance)
                s.Play(s.Find(ids.Far), position, 1f, Random.Range(0.97f, 1.02f), 0.04f, false, true);
            else
                s.Play(s.Find(ids.Close), position, 0.8f, 0.96f, 0.04f, false, false);
        }

        // The kinds of guns a suppressor fits have a recording of their own ("shot_<kind>_suppressed"). Until it is there the
        // muffled distant one does it, quietly.
        public static void SuppressedShot(WeaponDefinition weapon, Vector3 position)
        {
            AudioService s = S;
            WeaponIds ids = Ids(weapon);
            if (s == null || ids == null)
                return;
            SoundLibrary.Entry own = s.Find(ids.Suppressed);
            if (own != null && own.clips != null && own.clips.Length > 0)
                s.Play(own, position, 0.8f, 1f, 0.03f, false, false);
            else
                s.Play(s.Find(ids.Far), position, 0.35f, 1.12f, 0.04f, false, false);
        }

        // A shot from a fight somewhere far off, whoever fights there.
        public static void DistantShot(string kind, Vector3 position, float volume)
        {
            AudioService s = S;
            if (s != null)
                s.Play(s.Find("shot_" + kind + "_far"), position, volume, Random.Range(0.95f, 1.03f), 0.04f, false, true);
        }

        static string CasingId(Surface surface)
        {
            switch (surface)
            {
                case Surface.Grass:
                case Surface.Sand:
                case Surface.Snow:
                    return "casing_grass";
                case Surface.Dirt:
                case Surface.Gravel:
                    return "casing_dirt";
                default:
                    return "casing_concrete";
            }
        }

        // A bullet hit the world (no body). Finds what was hit and plays its impact.
        public static void WorldImpact(Vector3 point, Vector3 normal)
        {
            AudioService s = S;
            if (s == null)
                return;

            Collider hit = null;
            if (Physics.Raycast(point + normal * 0.15f, -normal, out RaycastHit info, 0.4f, ~0, QueryTriggerInteraction.Ignore))
                hit = info.collider;
            s.Play(ImpactId(hit, point), point, 1f, 1f, 0.04f);
        }

        public static string ImpactId(Collider collider, Vector3 point)
        {
            if (collider != null)
            {
                string n = collider.name;
                if (n.IndexOf("glass", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("window", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return "impact_glass";
            }

            return ImpactIdFor(SurfaceMap.OfHit(collider, point));
        }

        public static string ImpactIdFor(Surface surface)
        {
            switch (surface)
            {
                case Surface.Grass: return "impact_grass";
                case Surface.Dirt:
                case Surface.Snow:
                case Surface.Sand:
                case Surface.Gravel: return "impact_dirt";
                case Surface.Wood: return "impact_wood";
                case Surface.Metal: return "impact_metal";
                default: return "impact_concrete";
            }
        }

        // A bullet hit a body. The player hears his hits on enemies as a dull, clear thud.
        public static void BodyHit(Vector3 point, Team victim)
        {
            AudioService s = S;
            if (s == null)
                return;
            if (victim == Team.Player)
                s.PlayFlat("player_hurt", 1f, 1f, 0.08f);
            else
                s.Play("impact_flesh", point, 1f, 1f, 0.03f);
        }

        public static void Explosion(Vector3 position)
        {
            AudioService s = S;
            if (s == null)
                return;
            bool far = s.DistanceToListener(position) > FarExplosionDistance;
            s.Play(s.Find(far ? "explosion_far" : "explosion"), position, 1f, 1f, 0.05f, false, far);
        }

        public static void Dodge(Vector3 position) => Play("dodge_roll", position);

        public static void GrenadeThrow(Vector3 position)
        {
            AudioService s = S;
            if (s == null)
                return;
            s.Play("grenade_pin", position);
            s.Schedule("grenade_throw", 0.12f, position);
        }

        public static void WeaponSwap(Vector3 position) => Play("weapon_swap", position);

        public static void TrackBullet(Projectile projectile, Team team)
        {
            if (team == Team.Player || projectile == null)
                return;
            AudioService s = S;
            if (s != null)
                s.Flybys.Track(projectile.transform);
        }

        // The reload as a sequence of hand movements spread over the reload time.
        public static void Reload(WeaponDefinition weapon, float seconds, Transform follow)
        {
            AudioService s = S;
            WeaponIds ids = Ids(weapon);
            if (s == null || ids == null || follow == null)
                return;

            Vector3 p = follow.position;
            seconds = Mathf.Max(0.25f, seconds);
            s.CancelScheduled(follow);
            switch (WeaponSound.Reload(ids.Kind))
            {
                case WeaponSound.ReloadStyle.Shells:
                    int shells = ids.Kind == "sawedoff" ? 2 : Mathf.Clamp(weapon.MagazineSize / 3, 2, 4);
                    for (int i = 0; i < shells; i++)
                        s.Schedule("reload_shell", Mathf.Lerp(0.1f, 0.72f, shells == 1 ? 0f : i / (float)(shells - 1)) * seconds, p, follow);
                    s.Schedule(ids.Kind == "sawedoff" ? "weapon_swap" : "reload_pump", 0.86f * seconds, p, follow);
                    break;
                case WeaponSound.ReloadStyle.Energy:
                    s.Schedule("reload_cell_out", 0.08f * seconds, p, follow);
                    s.Schedule("reload_cell_in", 0.5f * seconds, p, follow);
                    break;
                case WeaponSound.ReloadStyle.Pistol:
                    s.Schedule("reload_mag_out", 0.08f * seconds, p, follow);
                    s.Schedule("reload_mag_in", 0.55f * seconds, p, follow);
                    s.Schedule("reload_slide", 0.8f * seconds, p, follow);
                    break;
                default:
                    s.Schedule("reload_mag_out", 0.08f * seconds, p, follow);
                    s.Schedule("reload_mag_in", 0.52f * seconds, p, follow);
                    s.Schedule("reload_bolt", 0.76f * seconds, p, follow);
                    break;
            }
        }

        // The sounds the game asked for by the old synth names (CombatFx.PlaySound): mapped onto the recordings.
        public static void Legacy(FxSynth.Sound sound, Vector3 position, float volume, float pitch)
        {
            AudioService s = S;
            if (s == null)
                return;

            switch (sound)
            {
                case FxSynth.Sound.ShotPistol: s.Play("shot_pistol", position, volume, pitch); break;
                case FxSynth.Sound.ShotRevolver: s.Play("shot_revolver", position, volume, pitch); break;
                case FxSynth.Sound.ShotSmg: s.Play("shot_smg", position, volume, pitch); break;
                case FxSynth.Sound.ShotRifle: s.Play("shot_rifle", position, volume, pitch); break;
                case FxSynth.Sound.ShotEnemy: s.Play("shot_pistol_far", position, volume, pitch); break;
                case FxSynth.Sound.ImpactWorld: s.Play("impact_dirt", position, volume, pitch); break;
                case FxSynth.Sound.ImpactBody: s.Play("impact_flesh", position, volume, pitch); break;
                case FxSynth.Sound.PlayerHurt: s.PlayFlat("player_hurt", volume, 1f, 0.08f); break;
                case FxSynth.Sound.EnemyDeath: s.Play("body_fall", position, volume, 1f); break;
                case FxSynth.Sound.Casing: s.Play("casing_concrete", position, volume, pitch, 0.02f); break;
                case FxSynth.Sound.ContainerOpen: s.Play("crate_open", position, volume, 1f); break;
                case FxSynth.Sound.Reveal: s.Play("loot_reveal", position, volume, pitch, 0.05f); break;
                case FxSynth.Sound.Rustle: s.Play("loot_rummage", position, volume, 1f, 0.35f); break;
                case FxSynth.Sound.Whoosh: s.Play("grenade_throw", position, volume, 1f); break;
                case FxSynth.Sound.Heartbeat: s.PlayFlat("heartbeat", volume, 1f, 0.3f); break;
                case FxSynth.Sound.Streak: s.PlayFlat("kill_streak", volume, pitch); break;
                case FxSynth.Sound.Explosion: Explosion(position); break;
                case FxSynth.Sound.Reload: s.Play("reload_mag_in", position, volume, 1f); break;
                case FxSynth.Sound.DryFire: s.Play("dry_fire", position, volume, 1f, 0.2f); break;
            }
        }
    }
}
