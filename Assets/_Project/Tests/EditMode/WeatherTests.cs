using System;
using Dustline.Core;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace Dustline.Tests
{
    public class WeatherTests
    {
        [Test]
        public void EveryKind_HasFollowers_ThatAddUp_AndNeverItself()
        {
            foreach (WeatherKind from in Enum.GetValues(typeof(WeatherKind)))
            {
                int sum = 0;
                foreach (WeatherKind to in Enum.GetValues(typeof(WeatherKind)))
                    sum += WeatherPlan.Chance(from, to);
                Assert.AreEqual(100, sum, from.ToString());
                Assert.AreEqual(0, WeatherPlan.Chance(from, from), from.ToString());
            }
            Assert.AreEqual(WeatherPlan.Kinds, Enum.GetValues(typeof(WeatherKind)).Length);
        }

        [Test]
        public void OverManyRaids_ItStays_ThenTurns_AndFogIsRare()
        {
            const int raids = 40000;
            var random = new Random(7);
            var seen = new int[WeatherPlan.Kinds];
            SavedWeather now = WeatherPlan.Start();
            int run = 0, turns = 0;
            for (int i = 0; i < raids; i++)
            {
                seen[now.kind]++;
                run++;
                SavedWeather next = WeatherPlan.After(now, random);
                if (next.kind != now.kind)
                {
                    (int from, int to) = WeatherPlan.Stay((WeatherKind)now.kind);
                    Assert.That(run, Is.InRange(from, to), ((WeatherKind)now.kind).ToString());
                    run = 0;
                    turns++;
                }
                now = next;
            }
            float Share(WeatherKind k) => seen[(int)k] / (float)raids;
            Assert.Less(Share(WeatherKind.Fog), 0.07f);
            Assert.Greater(Share(WeatherKind.Fog), 0.01f);
            Assert.Greater(Share(WeatherKind.Sunny), 0.25f);
            Assert.That(Share(WeatherKind.Storm), Is.InRange(0.04f, 0.16f));
            foreach (WeatherKind k in Enum.GetValues(typeof(WeatherKind)))
                if (k != WeatherKind.Fog)
                    Assert.Less(Share(WeatherKind.Fog), Share(k), k.ToString());
            Assert.Less(turns, raids * 0.65f, "it changes too often");
        }

        [Test]
        public void OldAndBrokenFiles_StartWithSun()
        {
            foreach (SavedWeather saved in new[] { null, new SavedWeather(), new SavedWeather { kind = 99, left = 2 }, new SavedWeather { kind = -1, left = 2 } })
            {
                SavedWeather read = WeatherPlan.Read(saved);
                Assert.AreEqual((int)WeatherKind.Sunny, read.kind);
                Assert.Greater(read.left, 0);
            }
        }

        [Test]
        public void InFog_NobodySeesFartherThanTheScreenShows()
        {
            WeatherLook fog = WeatherLook.Of(WeatherKind.Fog);
            Assert.AreEqual(WeatherLook.FogSight, fog.Sight);
            Assert.Greater(fog.Haze, 0.8f);
            // the haze is full 1.25 times as far (HazeSheet): that must lie outside of what enemies see
            Assert.Less(fog.Sight, 9f);
            foreach (WeatherKind k in Enum.GetValues(typeof(WeatherKind)))
                if (k != WeatherKind.Fog)
                    Assert.AreEqual(0f, WeatherLook.Of(k).Haze, k.ToString());
        }

        [Test]
        public void ABlizzard_IsMuchMoreThanSnow_ButBlindsNobody()
        {
            WeatherLook snow = WeatherLook.Of(WeatherKind.Rain, true), blizzard = WeatherLook.Of(WeatherKind.Storm, true);
            Assert.Greater(blizzard.Drops, snow.Drops * 3f);
            Assert.Greater(blizzard.Wind, snow.Wind * 3f);
            Assert.That(blizzard.Haze, Is.InRange(0.1f, 0.3f));
            Assert.AreEqual(0f, WeatherLook.Of(WeatherKind.Storm, false).Haze);
        }

        [Test]
        public void Sun_LeavesTheLightAlone_AndTheNightStaysReadable()
        {
            SkyState day = SkyKeyframes.Evaluate(13f), night = SkyKeyframes.Evaluate(23f);
            SkyState same = WeatherLook.Of(WeatherKind.Sunny).Tint(day);
            Assert.AreEqual(day.SunIntensity, same.SunIntensity, 1e-4f);
            Assert.AreEqual(day.SunColor, same.SunColor);
            foreach (WeatherKind k in Enum.GetValues(typeof(WeatherKind)))
            {
                Assert.Greater(WeatherLook.Of(k).Tint(night).SunIntensity, night.SunIntensity * 0.75f, k.ToString());
                Assert.Greater(WeatherLook.Of(k).Tint(day).AmbientSky.g, day.AmbientSky.g * 0.75f, k.ToString());
            }
            Assert.IsTrue(NightLights.On(WeatherLook.Of(WeatherKind.Storm).Tint(day).Darkness), "lamps go on in a storm");
        }

        [Test]
        public void EveryMap_HasANameAndAnIcon_ForEveryKind()
        {
            foreach (RaidMap map in RaidMaps.All)
                foreach (WeatherKind k in Enum.GetValues(typeof(WeatherKind)))
                {
                    string scene = map.Scene ?? map.Draft;
                    Assert.IsNotEmpty(WeatherOf.Name(k, scene));
                    Assert.IsNotNull(Resources.Load<Sprite>("Icons/" + WeatherOf.Icon(k, scene)), map.Id + " " + k);
                }
            Assert.AreEqual("Snow", WeatherOf.Name(WeatherKind.Rain, SceneNames.RaidForest));
            Assert.AreEqual("Underground", WeatherOf.Name(WeatherKind.Rain, SceneNames.RaidMine));
        }

        [Test]
        public void TheWeather_IsInTheSave()
        {
            var data = new SaveData { version = SaveData.CurrentVersion, weather = new SavedWeather { kind = (int)WeatherKind.Rain, left = 2 } };
            SaveData back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual((int)WeatherKind.Rain, back.weather.kind);
            Assert.AreEqual(2, back.weather.left);
        }

        // rain beside a house must not be drawn over the room the player stands in
        [Test]
        public void ADropInTheAir_IsSeenInFrontOfTheFloorBehindIt()
        {
            Vector3 look = new Vector3(0f, -1f, 1f).normalized;
            Assert.Less((WeatherDirector.SeenBehind(new Vector3(2f, 9f, 0f), look, 1f) - new Vector3(2f, 1f, 8f)).magnitude, 0.001f);
            Assert.AreEqual(new Vector3(2f, 1f, 3f), WeatherDirector.SeenBehind(new Vector3(2f, 1f, 3f), look, 1f));
        }
    }
}
