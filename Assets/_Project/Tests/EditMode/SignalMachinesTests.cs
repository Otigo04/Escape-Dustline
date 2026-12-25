using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class SignalMachinesTests
    {
        [Test]
        public void EachTransmitterTakesOneAbility_AndAllThreeOpenTheStudio()
        {
            var state = new SignalTransmitters();
            Assert.IsTrue(state.Searchlights && state.Weather && state.Jams && !state.StudioOpen);
            Assert.IsTrue(state.Shut(SignalZone.WestDish));
            Assert.IsFalse(state.Shut(SignalZone.WestDish));
            Assert.IsTrue(!state.Searchlights && state.Weather && state.Jams);
            state.Shut(SignalZone.WeatherGarden);
            Assert.IsFalse(state.StudioOpen);
            state.Shut(SignalZone.RelayHall);
            Assert.IsTrue(state.StudioOpen && !state.Jams && !state.Weather);
        }

        [Test]
        public void EveryTransmitterIsAnotherOne_AndOneStandsFreeBeforeIt()
        {
            var spots = SignalPlan.Transmitters.Select(SignalTransmitters.SpotOf).ToArray();
            Assert.AreEqual(3, spots.Select(s => new Vector2(s.X, s.Z)).Distinct().Count());
            foreach (SignalZone zone in SignalPlan.Transmitters)
            {
                Vector3 stand = SignalTransmitters.StandOf(zone);
                Assert.AreEqual(SignalPlan.Of(zone).Level, SignalPlan.LevelAt(stand.x, stand.z));
                Assert.Less(Vector2.Distance(SignalPlan.Of(zone).Center, new Vector2(stand.x, stand.z)), 26f, zone.ToString());
                foreach (SignalLayout.Spot p in SignalLayout.Props.Where(p => p.Piece != "Transmitter" && Mathf.Abs(p.Position.y - stand.y) < 1f))
                    Assert.Greater(Vector2.Distance(new Vector2(p.X, p.Z), new Vector2(stand.x, stand.z)), 1.1f, $"{p.Piece} at {zone}");
            }
        }

        [Test]
        public void TheVoicePausesBetweenItsLines_ButAlwaysReportsATransmitter()
        {
            var voice = new SignalVoice();
            Vector3 dish = SignalPlan.Of(SignalZone.WestDish).Ground;
            Assert.AreEqual("Shots at the west dish.", voice.Say(SignalNews.Shots, dish, 0f));
            Assert.IsNull(voice.Say(SignalNews.Caught, dish, 1f));
            Assert.IsNotNull(voice.Say(SignalNews.OffAir, dish, 1f));
            Assert.IsNull(voice.Say(SignalNews.Shots, dish, 1f + SignalVoice.Pause + 1f));
            Assert.IsNotNull(voice.Say(SignalNews.Shots, dish, SignalVoice.ShotsPause + 1f));
        }

        [Test]
        public void EveryLineBeginsWithACapital()
        {
            var voice = new SignalVoice();
            for (int i = 0; i < 6; i++)
                Assert.IsTrue(char.IsUpper(voice.Say(SignalNews.OffAir, SignalPlan.Of(SignalZone.WeatherGarden).Ground, i)[0]));
        }

        [Test]
        public void EveryPlaceHasItsOwnName()
        {
            foreach (SignalPlan.Place p in SignalPlan.Places)
                Assert.AreEqual(SignalVoice.NameOf(p.Zone), SignalVoice.NameOf(p.Ground));
            Assert.AreEqual(SignalPlan.Places.Length, SignalPlan.Places.Select(p => SignalVoice.NameOf(p.Zone)).Distinct().Count());
        }

        [Test]
        public void EveryBeamStaysOnItsLevel_AndOneCanWalkOutOfIt()
        {
            Assert.GreaterOrEqual(SignalBeams.Lamps.Count(), 6);
            foreach (SignalLayout.Spot lamp in SignalBeams.Lamps)
            {
                Vector2[] path = SignalBeams.Path(lamp);
                Assert.IsNotNull(path, $"no room for the beam at {lamp.X}, {lamp.Z}");
                var sweep = new BeamSweep(path, SignalBeams.Speed);
                Assert.Greater(sweep.Length, 6f, $"{lamp.X}, {lamp.Z}");
            }
            // from the middle to the edge at walking speed, before it has found him
            Assert.Less(SignalBeams.Radius / 3.12f, SignalBeams.CaughtAfter);
        }

        [Test]
        public void EveryPlaceHearsAndIsHeard()
        {
            foreach (SignalPlan.Place p in SignalPlan.Places)
                Assert.IsTrue(SignalLayout.Props.Any(s => s.Piece == "Loudspeaker" && Vector2.Distance(p.Center, new Vector2(s.X, s.Z)) < SignalVoice.Reach), p.Zone.ToString());
        }
    }
}
