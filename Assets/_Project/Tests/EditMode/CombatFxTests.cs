using Dustline.Fx;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class CombatFxTests
    {
        [Test]
        public void Trauma_IsClampedToOne_AndNeverNegative()
        {
            var shake = new ShakeModel();
            shake.AddTrauma(0.7f);
            shake.AddTrauma(0.7f);
            Assert.AreEqual(1f, shake.Trauma);

            shake.AddTrauma(-5f);
            Assert.AreEqual(1f, shake.Trauma, "negative amounts are ignored");
        }

        [Test]
        public void Intensity_IsTraumaSquared_SoSmallHitsBarelyMove()
        {
            var shake = new ShakeModel();
            shake.AddTrauma(0.2f);
            Assert.AreEqual(0.04f, shake.Intensity, 0.0001f);

            shake.AddTrauma(0.8f);
            Assert.AreEqual(1f, shake.Intensity, 0.0001f);
        }

        [Test]
        public void Tick_FadesEverythingOut()
        {
            var shake = new ShakeModel();
            shake.AddTrauma(1f);
            shake.AddKick(new Vector3(0.3f, 0f, 0f));
            shake.AddPunch(0.05f);

            for (int i = 0; i < 120; i++)
                shake.Tick(1f / 60f);

            Assert.AreEqual(0f, shake.Trauma);
            Assert.AreEqual(Vector3.zero, shake.Kick);
            Assert.AreEqual(0f, shake.Punch);
        }

        [Test]
        public void Kick_StrongerOneReplacesWeaker_NotTheOtherWayRound()
        {
            var shake = new ShakeModel();
            shake.AddKick(new Vector3(0.1f, 0f, 0f));
            shake.AddKick(new Vector3(0f, 0f, 0.3f));
            Assert.AreEqual(new Vector3(0f, 0f, 0.3f), shake.Kick);

            shake.AddKick(new Vector3(0.05f, 0f, 0f));
            Assert.AreEqual(new Vector3(0f, 0f, 0.3f), shake.Kick);
        }

        [Test]
        public void Punch_IsCappedAtATenthOfTheView()
        {
            var shake = new ShakeModel();
            shake.AddPunch(0.5f);
            Assert.AreEqual(0.1f, shake.Punch, 0.0001f);
        }

        [Test]
        public void HitStop_StartsOnce_ThenMergesAndEnds()
        {
            var stop = new HitStopModel();
            Assert.IsTrue(stop.Request(0.05f, 1f), "first request starts a stop");
            Assert.IsFalse(stop.Request(0.08f, HitStopModel.FrozenScale), "a second one only extends it");
            Assert.AreEqual(0.08f, stop.Remaining, 0.0001f);

            Assert.IsFalse(stop.Tick(0.05f));
            Assert.IsTrue(stop.Tick(0.05f), "the tick that runs out reports the end");
            Assert.IsFalse(stop.Active);
        }

        [Test]
        public void HitStop_APauseInTheMiddle_GoesBackToNormalSpeed()
        {
            Assert.AreEqual(1f, HitStopModel.AfterPause(HitStopModel.FrozenScale));
            Assert.AreEqual(1f, HitStopModel.AfterPause(1f));
            Assert.AreEqual(0.5f, HitStopModel.AfterPause(0.5f));
        }

        [Test]
        public void HitStop_NeverTouchesAPauseOrSlowMotion()
        {
            var stop = new HitStopModel();
            Assert.IsFalse(stop.Request(0.05f, 0f), "menu pause");
            Assert.IsFalse(stop.Request(0.05f, 0.5f), "slow motion");
            Assert.IsFalse(stop.Active);
            Assert.IsFalse(stop.Request(0f, 1f), "zero seconds is no stop");
        }

        [Test]
        public void Strength_GrowsWithDamage_AndStaysInRange()
        {
            Assert.AreEqual(0.8f, Dustline.Fx.CombatFx.Strength(1f), 0.0001f);
            Assert.AreEqual(1.6f, Dustline.Fx.CombatFx.Strength(500f), 0.0001f);
            Assert.Greater(Dustline.Fx.CombatFx.Strength(48f), Dustline.Fx.CombatFx.Strength(10f));
        }

        [Test]
        public void Synth_MakesNonSilentClipsOfTheRightLength()
        {
            foreach (FxSynth.Sound sound in System.Enum.GetValues(typeof(FxSynth.Sound)))
            {
                AudioClip clip = FxSynth.Create(sound);
                Assert.Greater(clip.length, 0.05f, sound.ToString());
                var data = new float[clip.samples];
                clip.GetData(data, 0);
                float peak = 0f;
                foreach (float f in data)
                    peak = Mathf.Max(peak, Mathf.Abs(f));
                Assert.Greater(peak, 0.05f, sound + " is silent");
                Assert.LessOrEqual(peak, 1f, sound + " clips");
                Object.DestroyImmediate(clip);
            }
        }
    }
}
