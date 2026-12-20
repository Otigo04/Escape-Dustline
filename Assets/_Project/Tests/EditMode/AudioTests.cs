using System;
using System.Collections.Generic;
using System.IO;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Profile;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class AudioTests
    {
        static readonly string SfxFolder = Path.Combine(Application.dataPath, "_Project", "Audio", "Sfx");

        // ---------- generated files ----------

        static float[] ReadWav16(string path, out int sampleRate)
        {
            byte[] b = File.ReadAllBytes(path);
            Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(b, 0, 4), path);
            sampleRate = 0;
            int channels = 1, bits = 16, pos = 12;
            while (pos + 8 <= b.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(b, pos, 4);
                int size = BitConverter.ToInt32(b, pos + 4);
                if (id == "fmt ")
                {
                    channels = BitConverter.ToInt16(b, pos + 10);
                    sampleRate = BitConverter.ToInt32(b, pos + 12);
                    bits = BitConverter.ToInt16(b, pos + 22);
                }
                else if (id == "data")
                {
                    Assert.AreEqual(16, bits, path);
                    Assert.AreEqual(1, channels, path + " should be mono");
                    var data = new float[size / 2];
                    for (int i = 0; i < data.Length; i++)
                        data[i] = BitConverter.ToInt16(b, pos + 8 + i * 2) / 32768f;
                    return data;
                }

                pos += 8 + size + (size & 1);
            }

            Assert.Fail("no data chunk in " + path);
            return null;
        }

        static float Db(float v) => 20f * Mathf.Log10(Mathf.Max(v, 1e-9f));

        static IEnumerable<string> Wavs()
        {
            if (!Directory.Exists(SfxFolder))
                yield break;
            foreach (string f in Directory.GetFiles(SfxFolder, "*.wav", SearchOption.AllDirectories))
                yield return f;
        }

        [Test]
        public void GeneratedSounds_AreMono44k_NotClipped_NotSilent_NoDcOffset()
        {
            int count = 0;
            foreach (string path in Wavs())
            {
                float[] x = ReadWav16(path, out int sr);
                Assert.AreEqual(44100, sr, path);
                float peak = 0f;
                double sum = 0;
                foreach (float v in x)
                {
                    peak = Mathf.Max(peak, Mathf.Abs(v));
                    sum += v;
                }

                string name = Path.GetFileName(path);
                Assert.Less(Db(peak), -10f, name + " is too loud / clipping");
                Assert.Greater(Db(peak), -40f, name + " is silent");
                Assert.Less(Math.Abs(sum / x.Length), 0.002, name + " has DC offset");
                Assert.Less(Mathf.Abs(x[0]), 0.01f, name + " starts with a click");
                Assert.Less(Mathf.Abs(x[x.Length - 1]), 0.01f, name + " ends with a click");
                count++;
            }

            Assert.Greater(count, 100, "the generated sound set is missing (python tools/audio/build_all.py)");
        }

        [Test]
        public void GeneratedSounds_FollowTheLoudnessPlan()
        {
            foreach (string path in Wavs())
            {
                string id = SoundLibrary.IdFromFileName(Path.GetFileNameWithoutExtension(path));
                float[] x = ReadWav16(path, out _);
                float peak = 0f;
                foreach (float v in x)
                    peak = Mathf.Max(peak, Mathf.Abs(v));
                float db = Db(peak);

                if (id.StartsWith("shot_") && !id.EndsWith("_far"))
                    Assert.That(db, Is.InRange(-16f, -13.5f), id + " (shots peak about -14 dBFS)");
                else if (id.EndsWith("_far"))
                    Assert.That(db, Is.InRange(-24f, -21f), id + " (distant)");
                else if (id.StartsWith("step_"))
                    Assert.That(db, Is.InRange(-36f, -23.5f), id + " (footsteps: matched by loudness, peaks -35..-24 dBFS)");
                else if (id.StartsWith("impact_"))
                    Assert.That(db, Is.InRange(-31f, -16.5f), id + " (impacts: matched by loudness, peaks -30..-17 dBFS)");
                else if (id.StartsWith("ui_") || id == "kill_streak" || id == "loot_reveal" || id == "extract_beep")
                    Assert.That(db, Is.InRange(-30f, -27.5f), id + " (UI -28 dBFS)");
                else
                    Assert.LessOrEqual(db, -13.5f, id + " is louder than a shot");
            }
        }

        [Test]
        public void Library_HasEverySoundTheCodeAsksFor()
        {
            var library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            Assert.IsNotNull(library, "Resources/Audio/SoundLibrary missing (Dustline > Audio > Rebuild Sound Library)");

            var ids = new List<string>
            {
                "bullet_whiz", "explosion", "explosion_far", "dry_fire", "weapon_swap", "grenade_pin", "grenade_throw",
                "reload_mag_out", "reload_mag_in", "reload_slide", "reload_bolt", "reload_shell", "reload_pump",
                "reload_cell_out", "reload_cell_in", "casing_concrete", "casing_dirt", "casing_grass", "impact_flesh",
                "impact_glass", "player_hurt", "body_fall", "crate_open", "loot_reveal", "loot_rummage", "heartbeat",
                "kill_streak", "dodge_roll", "ui_tap"
            };
            foreach (string kind in new[] { "pistol", "revolver", "smg", "rifle", "lmg", "shotgun", "sawedoff", "sniper", "energy", "railgun" })
            {
                ids.Add("shot_" + kind);
                ids.Add("shot_" + kind + "_far");
            }

            foreach (Surface s in (Surface[])Enum.GetValues(typeof(Surface)))
            {
                ids.Add(FootstepTracker.StepId(s, false));
                ids.Add(FootstepTracker.StepId(s, true));
                ids.Add(Sfx.ImpactIdFor(s));
            }

            foreach (string id in ids)
            {
                SoundLibrary.Entry e = library.Find(id);
                Assert.IsNotNull(e, id + " is not in the library");
                Assert.Greater(e.clips.Length, 0, id);
            }

            Assert.GreaterOrEqual(library.Find("step_grass_walk").clips.Length, 6, "footsteps need 6-8 variations");
        }

        // ---------- selection logic ----------

        [Test]
        public void NoRepeat_NeverPlaysTheSameVariationTwiceInARow_AndUsesAll()
        {
            var picker = new NoRepeatPicker();
            var random = new System.Random(7);
            var seen = new HashSet<int>();
            int last = -1;
            for (int i = 0; i < 2000; i++)
            {
                int pick = picker.Next(5, random);
                Assert.That(pick, Is.InRange(0, 4));
                Assert.AreNotEqual(last, pick);
                seen.Add(pick);
                last = pick;
            }

            Assert.AreEqual(5, seen.Count);
            Assert.AreEqual(0, new NoRepeatPicker().Next(1, random), "a single clip is always clip 0");
            Assert.AreEqual(-1, new NoRepeatPicker().Next(0, random));
        }

        static VoiceLimiter.Voice V(bool busy, int priority, float start, int category) =>
            new VoiceLimiter.Voice { Busy = busy, Priority = priority, StartTime = start, Category = category };

        [Test]
        public void VoiceLimiter_TakesAFreeVoiceFirst()
        {
            var voices = new List<VoiceLimiter.Voice> { V(true, 50, 1f, 0), V(false, 0, 0f, 0), V(true, 50, 2f, 0) };
            Assert.AreEqual(1, VoiceLimiter.Choose(voices, 20, 1, 4));
        }

        [Test]
        public void VoiceLimiter_CategoryFull_StealsTheOldestOfThatCategory()
        {
            var voices = new List<VoiceLimiter.Voice> { V(true, 20, 3f, 2), V(true, 20, 1f, 2), V(false, 0, 0f, 0), V(true, 80, 0.5f, 0) };
            Assert.AreEqual(1, VoiceLimiter.Choose(voices, 20, 2, 2), "two footsteps already: the older one makes room");
        }

        [Test]
        public void VoiceLimiter_AllBusy_StealsLowestPriority_NeverAMoreImportantOne()
        {
            var voices = new List<VoiceLimiter.Voice> { V(true, 80, 1f, 0), V(true, 20, 2f, 2), V(true, 20, 1.5f, 2), V(true, 60, 0f, 1) };
            Assert.AreEqual(2, VoiceLimiter.Choose(voices, 80, 0, 6), "a shot steals the oldest footstep");

            var important = new List<VoiceLimiter.Voice> { V(true, 80, 1f, 0), V(true, 90, 2f, 4) };
            Assert.AreEqual(-1, VoiceLimiter.Choose(important, 20, 2, 4), "a footstep never cuts a shot or the UI");
        }

        [Test]
        public void RateLimiter_BlocksStackingOfTheSameSound()
        {
            var rate = new RateLimiter();
            Assert.IsTrue(rate.Allow(1, 0f, 0.03f));
            Assert.IsFalse(rate.Allow(1, 0.01f, 0.03f), "six pellets in one frame make one impact");
            Assert.IsTrue(rate.Allow(2, 0.01f, 0.03f), "other sounds are independent");
            Assert.IsTrue(rate.Allow(1, 0.05f, 0.03f));
        }

        [Test]
        public void Ducker_DipsAndRecovers()
        {
            var duck = new Ducker();
            Assert.AreEqual(1f, duck.Gain(0f));
            duck.Trigger(1f, 0.3f, 0.45f);
            Assert.AreEqual(0.45f, duck.Gain(1.1f), 0.001f);
            Assert.That(duck.Gain(1.37f), Is.InRange(0.46f, 0.99f), "recovering");
            Assert.AreEqual(1f, duck.Gain(2f));
        }

        // ---------- surfaces and weapons ----------

        [Test]
        public void Surface_NamesFromTheMapsMapToTheRightGround()
        {
            Assert.AreEqual(Surface.Concrete, SurfaceMap.Classify("Ground_Asphalt"));
            Assert.AreEqual(Surface.Concrete, SurfaceMap.Classify("Ground Road main"));
            Assert.AreEqual(Surface.Concrete, SurfaceMap.Classify("Ground_Curb"));
            Assert.AreEqual(Surface.Concrete, SurfaceMap.Classify("Valeria_Road (Instance)"));
            Assert.AreEqual(Surface.Dirt, SurfaceMap.Classify("Ground_Dirt"));
            Assert.AreEqual(Surface.Dirt, SurfaceMap.Classify("Valeria_Verge"));
            Assert.AreEqual(Surface.Dirt, SurfaceMap.Classify("Ground_Field"));
            Assert.AreEqual(Surface.Dirt, SurfaceMap.Classify("forest trail"));
            Assert.AreEqual(Surface.Grass, SurfaceMap.Classify("Ground_Grass"));
            Assert.AreEqual(Surface.Grass, SurfaceMap.Classify("Ground_Garden"));
            Assert.AreEqual(Surface.Gravel, SurfaceMap.Classify("Ground_Gravel"));
            Assert.AreEqual(Surface.Wood, SurfaceMap.Classify("Ground_Sleeper"));
            Assert.AreEqual(Surface.Metal, SurfaceMap.Classify("Ground_Rail"));
            Assert.AreEqual(Surface.Metal, SurfaceMap.Classify("Car_Wreck"));
            Assert.AreEqual(Surface.Wood, SurfaceMap.Classify("Fence_Picket"));
            Assert.AreEqual(Surface.Wood, SurfaceMap.Classify("Floor"));
            Assert.AreEqual(Surface.Grass, SurfaceMap.Classify("Hedge"));
            Assert.AreEqual(Surface.Unknown, SurfaceMap.Classify(""));
            Assert.AreEqual(Surface.Unknown, SurfaceMap.Classify("Lamp"));
        }

        [Test]
        public void Surface_BuildingFloors_HomesAreWood_WorkplacesConcrete()
        {
            Assert.AreEqual(Surface.Wood, SurfaceMap.BuildingFloor("House 3"));
            Assert.AreEqual(Surface.Concrete, SurfaceMap.BuildingFloor("Garage_2"));
            Assert.AreEqual(Surface.Concrete, SurfaceMap.BuildingFloor("School"));
            Assert.AreEqual(Surface.Wood, SurfaceMap.BuildingFloor(null));
        }

        [Test]
        public void WeaponSound_EveryWeaponOfTheGameGetsItsClass()
        {
            string K(string name, WeaponClass c, float dmg, float fi, int pellets = 1, int mag = 12, bool beam = false, int pierce = 0) =>
                WeaponSound.ShotKind(name, c, dmg, fi, pellets, mag, beam, pierce);

            Assert.AreEqual("pistol", K("Scrap Pistol", WeaponClass.Pistol, 10, 0.45f));
            Assert.AreEqual("revolver", K("Dust Revolver", WeaponClass.Pistol, 26, 0.8f, mag: 6));
            Assert.AreEqual("revolver", K("Hand Cannon", WeaponClass.Pistol, 42, 0.75f, mag: 7));
            Assert.AreEqual("smg", K("Rattler SMG", WeaponClass.Pistol, 7, 0.11f, mag: 30));
            Assert.AreEqual("smg", K("Warlord SMG", WeaponClass.Pistol, 6, 1.5f));
            Assert.AreEqual("rifle", K("Dustline AR", WeaponClass.Rifle, 15, 0.14f, mag: 30));
            Assert.AreEqual("rifle", K("Ridge Carbine", WeaponClass.Rifle, 32, 0.45f, mag: 15));
            Assert.AreEqual("lmg", K("Grinder LMG", WeaponClass.Rifle, 13, 0.09f, mag: 80));
            Assert.AreEqual("lmg", K("Tank LMG", WeaponClass.Pistol, 3.5f, 2.2f));
            Assert.AreEqual("shotgun", K("Raider Shotgun", WeaponClass.Pistol, 3.5f, 2f, pellets: 6));
            Assert.AreEqual("sawedoff", K("Sawed-Off", WeaponClass.Rifle, 9, 0.9f, pellets: 6, mag: 2));
            Assert.AreEqual("sniper", K("Hunting Rifle", WeaponClass.Rifle, 48, 1.1f, mag: 5));
            Assert.AreEqual("sniper", K("Marksman Rifle", WeaponClass.Pistol, 22, 3.2f));
            Assert.AreEqual("energy", K("Plasma Rifle", WeaponClass.Rifle, 40, 0.35f, beam: true));
            Assert.AreEqual("energy", K("Tesla Scatter", WeaponClass.Rifle, 14, 0.6f, pellets: 5, beam: true));
            Assert.AreEqual("railgun", K("Rail Gun", WeaponClass.Rifle, 52, 0.6f, beam: true, pierce: 2));
            Assert.AreEqual(WeaponSound.ReloadStyle.Shells, WeaponSound.Reload("shotgun"));
            Assert.AreEqual(WeaponSound.ReloadStyle.Energy, WeaponSound.Reload("railgun"));
            Assert.IsFalse(WeaponSound.EjectsCasing("energy"));
        }

        [Test]
        public void Footsteps_StrideGrowsWithSpeed_AndIdsCoverEverySurface()
        {
            Assert.Less(FootstepTracker.Stride(1f), FootstepTracker.Stride(4f));
            float cadenceWalk = 1.5f / FootstepTracker.Stride(1.5f), cadenceRun = 4f / FootstepTracker.Stride(4f);
            Assert.Greater(cadenceRun, cadenceWalk, "running puts more steps per second down");
            Assert.That(cadenceRun, Is.InRange(2.5f, 4f));
            Assert.AreEqual("step_grass_walk", FootstepTracker.StepId(Surface.Unknown, false));
            Assert.AreEqual("step_concrete_run", FootstepTracker.StepId(Surface.Concrete, true));
        }

        [Test]
        public void IdFromFileName_StripsTheVariationNumber()
        {
            Assert.AreEqual("shot_rifle", SoundLibrary.IdFromFileName("shot_rifle_03"));
            Assert.AreEqual("shot_rifle_far", SoundLibrary.IdFromFileName("shot_rifle_far_01"));
            Assert.AreEqual("heartbeat", SoundLibrary.IdFromFileName("heartbeat"));
        }

        // ---------- settings ----------

        [Test]
        public void EffectsVolume_DefaultsTo70Percent_AndSurvivesSaving()
        {
            var fresh = new GameSettings();
            Assert.AreEqual(0.7f, fresh.sfxVolume, 0.0001f);

            var s = new GameSettings { sfxVolume = 0.35f, masterVolume = 0.8f };
            var loaded = JsonUtility.FromJson<GameSettings>(JsonUtility.ToJson(s));
            Assert.AreEqual(0.35f, loaded.sfxVolume, 0.0001f);
            var copy = new GameSettings();
            copy.CopyFrom(loaded);
            Assert.AreEqual(0.35f, copy.sfxVolume, 0.0001f);

            AudioService.SetSfxVolume(1.7f);
            Assert.AreEqual(1f, AudioService.SfxVolume);
            AudioService.SetSfxVolume(AudioService.DefaultSfxVolume);
        }
    }
}
