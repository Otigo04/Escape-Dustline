using Dustline.Combat;
using UnityEngine;

namespace Dustline.Fx
{
    // Everything that makes shooting feel good, behind one static API: muzzle flash with light, tracers, impacts, sparks,
    // dust, shock rings, shell casings, damage numbers, knockback, camera shake, hit stop, telegraph glow and sound.
    // All effects are made of a few shared particle systems (emitted by code, no prefabs) and a small pool of lights, so a
    // fire fight costs next to nothing. Without Resources/Fx/FxAssets.asset (Dustline > Build Combat FX Assets) the visuals are
    // skipped and the game still runs.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CombatFx
    {
        static FxHost host;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => host = null;

        static FxHost Host
        {
            get
            {
                if (host == null && Application.isPlaying)
                    host = FxHost.Create();
                return host;
            }
        }

        // 0.8 (weak pistol) .. 1.6 (rifle): scales flash, sound and shake with the damage of the weapon.
        public static float Strength(float damage) => Mathf.Lerp(0.8f, 1.6f, Mathf.InverseLerp(6f, 50f, damage));

        // A shot leaves the muzzle: flash, light, sparks, smoke, shell, sound and (for the player) camera recoil.
        // suppressed: hardly a flash and the quiet shot.
        public static void Muzzle(Vector3 position, Vector3 direction, Team team, WeaponDefinition weapon, bool suppressed = false)
        {
            FxHost h = Host;
            if (h == null || weapon == null)
                return;
            if (suppressed && !weapon.IsSilent)
                h.SuppressedShot(position, direction, team, weapon);
            else
                h.MuzzleFlash(position, direction, team, weapon);
        }

        // A bullet hit something. target is the victim (null for walls and props), killed tells if it died from this hit.
        public static void Impact(Vector3 point, Vector3 normal, Vector3 bulletDirection, Team shooter, float damage, Health target, bool killed)
        {
            FxHost h = Host;
            if (h != null)
                h.Impact(point, normal, bulletDirection, shooter, damage, target, killed);
        }

        // The enemy winds up a shot: a red glow builds at the muzzle until it fires.
        public static void Telegraph(Transform muzzle, float seconds)
        {
            FxHost h = Host;
            if (h != null && muzzle != null)
                h.StartTelegraph(muzzle, seconds);
        }

        // Builds the look of a bullet: bright core, glowing trail. Called by Projectile when it is launched.
        public static void AttachTracer(Projectile projectile, Team team, float damage, float speed, Vector3 direction, Color? beam = null)
        {
            FxHost h = Host;
            if (h != null)
                h.AttachTracer(projectile, team, damage, speed, direction, beam);
        }

        // A container opens: lid dust, a creak, a few sparks.
        public static void ContainerOpened(Vector3 position)
        {
            FxHost h = Host;
            if (h != null)
                h.ContainerOpened(position);
        }

        // An item shows up in a container: a flash in the rarity color, a chime that gets higher with the rarity.
        public static void LootRevealed(Vector3 position, Color color, int rarityIndex)
        {
            FxHost h = Host;
            if (h != null)
                h.LootRevealed(position, color, rarityIndex);
        }

        // A small twinkle, for loot that waits to be found.
        public static void Sparkle(Vector3 position)
        {
            FxHost h = Host;
            if (h != null)
                h.Sparkle(position);
        }

        // Rummaging noise while the player searches.
        public static void Rustle(Vector3 position)
        {
            FxHost h = Host;
            if (h != null)
                h.PlaySound(FxSynth.Sound.Rustle, position, 0.55f, Random.Range(0.9f, 1.1f));
        }

        // The player dodges: a dust ring, streaks along the way and a whoosh.
        public static void DodgeStarted(Vector3 position, Vector3 direction)
        {
            FxHost h = Host;
            if (h != null)
                h.DodgeStarted(position, direction);
        }

        // A grenade goes off.
        public static void Explosion(Vector3 position, float radius)
        {
            FxHost h = Host;
            if (h != null)
                h.Explosion(position, radius);
        }

        // A barrel or gas canister goes off: the grenade blast plus a fireball, a smoke column and a shake that depends on
        // how close the player is.
        public static void BigExplosion(Vector3 position, float radius, bool big)
        {
            FxHost h = Host;
            if (h != null)
                h.BigExplosion(position, radius, big);
        }

        // A burning barrel spits flames and sparks until it goes off.
        public static void FuseBurn(Vector3 position)
        {
            FxHost h = Host;
            if (h != null)
                h.FuseBurn(position);
        }

        // A lick of flame: burning ground, a burning body, the Dust Torch. size 1 is about knee high.
        public static void Flame(Vector3 position, float size)
        {
            FxHost h = Host;
            if (h != null)
                h.Flame(position, size);
        }

        // A bottle of fuel breaks and lights up.
        public static void FireBurst(Vector3 ground, float radius)
        {
            FxHost h = Host;
            if (h != null)
                h.FireBurst(ground, radius);
        }

        // A shock grenade goes off: cyan rings and current on the ground.
        public static void Shock(Vector3 ground, float radius)
        {
            FxHost h = Host;
            if (h != null)
                h.Shock(ground, radius);
        }

        // One soft ball of thick smoke that grows and fades (SmokeCloud).
        public static void SmokePuff(Vector3 position, float size)
        {
            FxHost h = Host;
            if (h != null)
                h.SmokePuff(position, size);
        }

        // A flashbang goes off: one white burst, no flicker.
        public static void Flashbang(Vector3 ground, float radius)
        {
            FxHost h = Host;
            if (h != null)
                h.Flashbang(ground, radius);
        }

        // A thin ring on the ground that shows a noise.
        public static void NoiseRing(Vector3 ground, float radius)
        {
            FxHost h = Host;
            if (h != null)
                h.NoiseRing(ground, radius);
        }

        // A small light dot: the lamp of a mine, stars over a blinded head.
        public static void Twinkle(Vector3 position, Color color)
        {
            FxHost h = Host;
            if (h != null)
                h.Twinkle(position, color);
        }

        // The glow of a warm body in a thermal sight (ThermalView).
        public static void Heat(Vector3 position, float size, float strength)
        {
            FxHost h = Host;
            if (h != null)
                h.Heat(position, size, strength);
        }

        // A small lightning between two points.
        public static void Arc(Vector3 from, Vector3 to, Color color)
        {
            FxHost h = Host;
            if (h != null)
                h.Arc(from, to, color);
        }

        // A damage number without the rest of a hit (fire).
        public static void Number(Vector3 position, float amount, Color color)
        {
            FxHost h = Host;
            if (h != null)
                h.Number(position, amount, color);
        }

        // A bullet bites into cover: chips of wood or a puff of sand.
        public static void Splinters(Vector3 point, DestructibleKind kind, Color color)
        {
            FxHost h = Host;
            if (h != null)
                h.Splinters(point, kind, color);
        }

        // Cover breaks apart: planks and chunks fly, dust, a crack.
        public static void Shatter(Vector3 position, DestructibleKind kind, Color color, float size)
        {
            FxHost h = Host;
            if (h != null)
                h.Shatter(position, kind, color, size);
        }

        public static void PlaySound(FxSynth.Sound sound, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            FxHost h = Host;
            if (h != null)
                h.PlaySound(sound, position, volume, pitch);
        }

        public static void Shake(float trauma, float punch = 0f)
        {
            FxHost h = Host;
            if (h == null)
                return;

            h.Shake.AddTrauma(trauma);
            h.Shake.AddPunch(punch);
        }

        public static void Kick(Vector3 push)
        {
            FxHost h = Host;
            if (h != null)
                h.Shake.AddKick(push);
        }

        public static void HitStop(float seconds)
        {
            FxHost h = Host;
            if (h != null)
                h.RequestHitStop(seconds);
        }
    }
}
