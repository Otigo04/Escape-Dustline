using System;
using System.Collections.Generic;
using System.IO;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Core;
using Dustline.Profile;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class AudioTests
    {
        static readonly string[] Endings = { ".wav", ".ogg", ".mp3" };

        static IEnumerable<string> AudioFiles()
        {
            string root = Path.Combine(Application.dataPath, "_Project", "Audio");
            foreach (string file in Directory.GetFiles(root, "*.*", SearchOption.AllDirectories))
                if (Array.IndexOf(Endings, Path.GetExtension(file).ToLowerInvariant()) >= 0)
                    yield return file;
        }

        // ---------- files and the shopping list ----------

        // a misspelled file would never be heard and nobody would notice
        [Test]
        public void EverySoundFile_HasANameOfTheSoundList()
        {
            string list = File.ReadAllText(ListPath);
            var unknown = new List<string>();
            foreach (string file in AudioFiles())
            {
                string id = SoundLibrary.IdFromFileName(Path.GetFileNameWithoutExtension(file));
                if (!list.Contains("`" + id + "`"))
                    unknown.Add(Path.GetFileName(file));
            }

            Assert.IsEmpty(unknown, "not in SOUND-LISTE.md: " + string.Join(", ", unknown));
        }

        static string ListPath => Path.Combine(Application.dataPath, "..", "Icon Dump", "Anforderungen", "SOUND-LISTE.md");

        [Test]
        public void SoundList_NamesEverySoundTheCodeAsksFor()
        {
            string list = File.ReadAllText(ListPath);
            var missing = new List<string>();
            foreach (string id in SoundIds.Effects())
                if (!list.Contains("`" + id + "`"))
                    missing.Add(id);
            foreach (string id in SoundIds.Loops())
                if (!list.Contains("`" + id + "`"))
                    missing.Add(id);
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }

        [Test]
        public void GoodFinds_AreHeard_FromBlueOn()
        {
            var library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            foreach (Loot.Rarity rarity in System.Enum.GetValues(typeof(Loot.Rarity)))
            {
                string id = Sfx.FindId(rarity);
                Assert.AreEqual(rarity >= Loot.Rarity.Rare, id != null, rarity.ToString());
                if (id != null)
                    Assert.IsNotEmpty(library.Find(id)?.clips, id);
            }
        }

        [Test]
        public void MissingSounds_AreSilent_NotAnError()
        {
            var library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            Assert.IsNotNull(library);
            Assert.IsNull(library.Find("no_such_sound"));
            foreach (SoundLibrary.Entry e in library.Entries)
                CollectionAssert.DoesNotContain(e.clips, null, e.id);
        }

        // ---------- music ----------

        [Test]
        public void Music_FollowsTheMoment()
        {
            Assert.AreEqual(MusicMood.Base, MusicDirector.Mood("Base", 0f, 0f, 1f));
            Assert.AreEqual(MusicMood.None, MusicDirector.Mood("Boot", 99f, 99f, 0f));
            Assert.AreEqual(MusicMood.Explore, MusicDirector.Mood("Raid", 99f, 99f, 0f));
            Assert.AreEqual(MusicMood.Night, MusicDirector.Mood("Raid_Suburbs", 99f, 99f, 1f));
            Assert.AreEqual(MusicMood.Combat, MusicDirector.Mood("Raid", 3f, 99f, 1f));
            Assert.AreEqual(MusicMood.Boss, MusicDirector.Mood("Raid", 3f, 3f, 0f));
            Assert.AreEqual(MusicMood.Combat, MusicDirector.Mood("Raid", 5f, 5f, 0f), "the boss is gone, his guards are not");
            Assert.AreEqual("amb_industrial", MusicDirector.Ambience("Raid_Industrial", 0f));
        }

        [Test]
        public void Music_ALoudExitSoundsLikeAFight_ButTheBossKeepsHisPiece()
        {
            Assert.AreEqual(MusicMood.Combat, MusicDirector.Mood("Raid", 99f, 99f, 0f, true));
            Assert.AreEqual(MusicMood.Combat, MusicDirector.Mood("Raid_Suburbs", 99f, 99f, 1f, true), "at night too");
            Assert.AreEqual(MusicMood.Boss, MusicDirector.Mood("Raid", 3f, 3f, 0f, true));
            Assert.AreEqual(MusicMood.Base, MusicDirector.Mood("Base", 99f, 99f, 0f, true));
        }

        [Test]
        public void ExitSiren_HasItsRecordings_AndFades()
        {
            var library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            foreach (string id in new[] { ExitSiren.Siren, ExitSiren.Flare })
                Assert.IsNotEmpty(library.Find(id)?.clips ?? Array.Empty<AudioClip>(), id);

            float mix = 0f;
            for (int i = 0; i < 10; i++)
                mix = ExitSiren.Fade(mix, true, 0.1f);
            Assert.AreEqual(1f, mix);
            Assert.That(ExitSiren.Fade(mix, false, 0.1f), Is.InRange(0.5f, 0.99f), "no hard cut");
            for (int i = 0; i < 10; i++)
                mix = ExitSiren.Fade(mix, false, 0.1f);
            Assert.AreEqual(0f, mix);
        }

        [Test]
        public void Music_FallbacksEnd()
        {
            foreach (MusicMood start in (MusicMood[])Enum.GetValues(typeof(MusicMood)))
            {
                MusicMood mood = start;
                for (int i = 0; i < 5 && mood != MusicMood.None; i++)
                    mood = MusicDirector.Fallback(mood);
                Assert.AreEqual(MusicMood.None, mood, start.ToString());
            }
        }

        static readonly string[] RaidScenes =
        {
            SceneNames.Raid, SceneNames.RaidTutorial, SceneNames.RaidSuburbs, SceneNames.RaidIndustrial, SceneNames.RaidHarvest,
            SceneNames.RaidDepot, SceneNames.RaidForest, SceneNames.RaidQuarry, SceneNames.RaidOldTown, SceneNames.RaidCheckpoint, SceneNames.RaidHarbor, SceneNames.RaidMine
        };

        // a misspelled name in the table would quietly shrink the set of a map
        [Test]
        public void Music_MapSets_NameOnlyFilesThatExist_AndLeaveNoneOut()
        {
            var files = new HashSet<string>();
            foreach (string file in AudioFiles())
                files.Add(Path.GetFileNameWithoutExtension(file));

            var used = new HashSet<string>();
            foreach (string scene in RaidScenes)
                foreach (MusicMood mood in new[] { MusicMood.Explore, MusicMood.Night })
                {
                    IReadOnlyList<string> set = MusicDirector.MapSet(mood, scene);
                    if (set == null)
                        continue;
                    Assert.GreaterOrEqual(set.Count, 3, scene + " " + mood);
                    CollectionAssert.AllItemsAreUnique(set, scene);
                    foreach (string track in set)
                    {
                        Assert.IsTrue(files.Contains(track), scene + ": " + track);
                        used.Add(track);
                    }
                }

            foreach (string file in files)
                if (file.StartsWith("music_explore_") || file.StartsWith("music_night_"))
                    Assert.IsTrue(used.Contains(file), file + " is never played");
        }

        [Test]
        public void Music_EveryMapHasItsOwnDaySet_OthersTakeAll()
        {
            foreach (string scene in RaidScenes)
                Assert.IsNotNull(MusicDirector.MapSet(MusicMood.Explore, scene), scene);
            Assert.IsNull(MusicDirector.MapSet(MusicMood.Explore, "Raid_Later"));
            Assert.IsNull(MusicDirector.MapSet(MusicMood.Night, "Raid_Later"));
            Assert.IsNull(MusicDirector.MapSet(MusicMood.Combat, SceneNames.Raid));
            Assert.IsNull(MusicDirector.MapSet(MusicMood.Base, SceneNames.Base));
        }

        [Test]
        public void Music_EveryBossHasHisOwn_LouderThanAnOrdinaryFight()
        {
            var files = new HashSet<string>();
            foreach (string file in AudioFiles())
                files.Add(Path.GetFileNameWithoutExtension(file));
            var used = new HashSet<string>();
            foreach (string scene in RaidScenes)
            {
                if (scene == SceneNames.RaidTutorial)
                    continue;
                IReadOnlyList<string> set = MusicDirector.MapSet(MusicMood.Boss, scene);
                Assert.IsNotNull(set, scene);
                foreach (string track in set)
                {
                    Assert.IsTrue(files.Contains(track), scene + ": " + track);
                    used.Add(track);
                }
            }
            foreach (string file in files)
                if (file.StartsWith("music_boss_"))
                    Assert.IsTrue(used.Contains(file), file + " is never played");
            Assert.Greater(MusicDirector.Level(MusicMood.Boss), MusicDirector.Level(MusicMood.Combat) * 1.3f);
        }

        [Test]
        public void Music_FightCutsIn_AndLetsGoSlowly()
        {
            Assert.LessOrEqual(MusicDirector.FadeSeconds(MusicMood.Explore, MusicMood.Combat), 0.5f);
            Assert.LessOrEqual(MusicDirector.FadeSeconds(MusicMood.Combat, MusicMood.Boss), 0.5f);
            Assert.That(MusicDirector.FadeSeconds(MusicMood.Combat, MusicMood.Explore), Is.InRange(3f, 4f));
            Assert.That(MusicDirector.FadeSeconds(MusicMood.Boss, MusicMood.Night), Is.InRange(3f, 4f));
            Assert.IsTrue(MusicDirector.Resumes(MusicMood.Explore), "the map track waits during a fight");
            Assert.IsTrue(MusicDirector.Resumes(MusicMood.Night));
            Assert.IsFalse(MusicDirector.Resumes(MusicMood.Combat));
            Assert.IsFalse(MusicDirector.Resumes(MusicMood.Boss));
        }

        [Test]
        public void Music_NextTrackStartsBeforeTheEnd()
        {
            Assert.IsFalse(MusicDirector.NextIsDue(0f, 120f, true));
            Assert.IsFalse(MusicDirector.NextIsDue(116f, 120f, true));
            Assert.IsTrue(MusicDirector.NextIsDue(117.5f, 120f, true));
            Assert.IsTrue(MusicDirector.NextIsDue(0f, 120f, false), "ended during a hitch");
            Assert.IsFalse(MusicDirector.NextIsDue(1f, 2f, true), "a very short file still plays");
        }

        [Test]
        public void Music_CrossfadeKeepsTheLoudness()
        {
            Assert.AreEqual(0f, MusicDirector.FadeGain(0f));
            Assert.AreEqual(1f, MusicDirector.FadeGain(1f));
            for (float mix = 0f; mix <= 1f; mix += 0.1f)
            {
                float a = MusicDirector.FadeGain(mix), b = MusicDirector.FadeGain(1f - mix);
                Assert.AreEqual(1f, a * a + b * b, 0.001f);
            }
        }

        // a volume above 1 would be cut off by Unity and the track would be too quiet
        [Test]
        public void Music_SourceVolumeStaysInRange()
        {
            foreach (string file in AudioFiles())
            {
                string track = Path.GetFileNameWithoutExtension(file);
                if (track.StartsWith("music_"))
                    Assert.LessOrEqual(MusicDirector.Level(MusicMood.Base) * MusicDirector.Trim(track) / OutputLimiter.Boost, 1f, track);
            }

            Assert.Less(MusicDirector.Level(MusicMood.Explore), MusicDirector.Level(MusicMood.Base), "steps stay on top");
        }

        [Test]
        public void TrackPicker_PlaysAllBeforeRepeating_NeverTwiceInARow()
        {
            var picker = new TrackPicker();
            var random = new System.Random(3);
            string[] set = { "a", "b", "c", "d" };
            string last = null;
            CollectionAssert.AreEquivalent(set, new[] { picker.Next(set, random), picker.Next(set, random), picker.Next(set, random), last = picker.Next(set, random) });
            for (int i = 0; i < 500; i++)
            {
                string pick = picker.Next(set, random);
                Assert.AreNotEqual(last, pick);
                CollectionAssert.Contains(set, pick);
                last = pick;
            }

            // the next map shares the track that was just heard
            string[] other = { last, "x" };
            Assert.AreEqual("x", picker.Next(other, random));
            Assert.AreEqual("solo", picker.Next(new[] { "solo" }, random));
            Assert.AreEqual("solo", picker.Next(new[] { "solo" }, random));
            Assert.IsNull(picker.Next(new string[0], random));
        }

        // ---------- output ----------

        [Test]
        public void OutputLimiter_LiftsQuietSound_AndNeverClips()
        {
            var limiter = new OutputLimiter();
            limiter.SetSampleRate(48000);
            int d = limiter.Delay * 2;
            var quiet = new float[d + 4];
            quiet[0] = 0.01f;
            quiet[3] = 0.1f;
            limiter.Process(quiet, 2);
            Assert.AreEqual(0.01f * OutputLimiter.Boost, quiet[d], 0.0001f);
            Assert.AreEqual(0.1f * OutputLimiter.Boost, quiet[d + 3], 0.0001f);

            var loud = new float[9600];
            for (int i = 0; i < loud.Length; i++)
                loud[i] = Mathf.Sin(i * 0.05f) * 1.5f;
            limiter.Process(loud, 2);
            foreach (float s in loud)
                Assert.LessOrEqual(Mathf.Abs(s), OutputLimiter.Ceiling + 0.0001f);

            limiter.Process(new float[48000 * 2], 2);
            var after = new float[d + 2];
            after[0] = after[1] = 0.1f;
            limiter.Process(after, 2);
            Assert.AreEqual(0.1f * OutputLimiter.Boost, after[d], 0.01f, "the gain comes back");
        }

        // A loud hit over a steady tone: the gain may not jump from one sample to the next, that is the pop.
        [Test]
        public void OutputLimiter_TurnsDownInARamp()
        {
            var limiter = new OutputLimiter();
            limiter.SetSampleRate(48000);
            var data = new float[24000];
            for (int i = 0; i < data.Length; i++)
                data[i] = i >= 12000 && i < 12200 ? 1.5f : 0.2f;
            // in blocks, like the audio thread
            var heard = new List<float>();
            for (int i = 0; i < data.Length; i += 1000)
            {
                var block = new float[1000];
                System.Array.Copy(data, i, block, 0, 1000);
                limiter.Process(block, 1);
                heard.AddRange(block);
            }

            int hit = 12000 + limiter.Delay;
            for (int i = limiter.Delay + 1; i < hit; i++)
                Assert.Less(Mathf.Abs(heard[i] - heard[i - 1]), 0.02f, "sample " + i);
            Assert.That(heard[hit], Is.InRange(OutputLimiter.Ceiling - 0.05f, OutputLimiter.Ceiling + 0.001f));
        }

        [Test]
        public void OutputLimiter_MutesAndTakesOver_WithoutAJump()
        {
            var limiter = new OutputLimiter();
            limiter.SetSampleRate(48000);
            limiter.StartSoft();
            float before = 0.1f; // heard without the limiter until now
            foreach (bool muted in new[] { false, true, false })
            {
                limiter.Muted = muted;
                var data = new float[48000];
                System.Array.Fill(data, 0.1f);
                limiter.Process(data, 1);
                foreach (float s in data)
                {
                    Assert.Less(Mathf.Abs(s - before), 0.002f);
                    before = s;
                }

                Assert.AreEqual(muted ? 0f : 0.1f * OutputLimiter.Boost, before, 0.0001f);
            }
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
