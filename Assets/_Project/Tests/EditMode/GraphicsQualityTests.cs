using Dustline.Fx;
using Dustline.Profile;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class GraphicsQualityTests
    {
        static GraphicsLevels.DeviceInfo Phone(int memoryMb, int cores = 8) =>
            new GraphicsLevels.DeviceInfo { Mobile = true, MemoryMb = memoryMb, Cores = cores, GraphicsMemoryMb = 2048 };

        // ----- Auto -----

        [Test]
        public void Auto_PocoX3_IsMedium()
        {
            Assert.AreEqual(GraphicsLevel.Medium, GraphicsLevels.PickAuto(Phone(5600)), "6 GB");
            Assert.AreEqual(GraphicsLevel.Medium, GraphicsLevels.PickAuto(Phone(7500)), "8 GB");
        }

        [Test]
        public void Auto_SmallPhones_AreLow_BigPhones_AreHigh()
        {
            Assert.AreEqual(GraphicsLevel.Low, GraphicsLevels.PickAuto(Phone(2900)));
            Assert.AreEqual(GraphicsLevel.Low, GraphicsLevels.PickAuto(Phone(5600, 4)), "few cores");
            Assert.AreEqual(GraphicsLevel.High, GraphicsLevels.PickAuto(Phone(11500)));
        }

        [Test]
        public void Auto_Computers_AreHigh_UnlessTheGpuIsTiny()
        {
            var pc = new GraphicsLevels.DeviceInfo { Mobile = false, MemoryMb = 16000, Cores = 8, GraphicsMemoryMb = 8000 };
            Assert.AreEqual(GraphicsLevel.High, GraphicsLevels.PickAuto(pc));
            pc.GraphicsMemoryMb = 1024;
            Assert.AreEqual(GraphicsLevel.Medium, GraphicsLevels.PickAuto(pc));
        }

        [Test]
        public void Resolve_ExplicitLevelWins_NegativeIsAuto()
        {
            Assert.AreEqual(GraphicsLevel.High, GraphicsLevels.Resolve(2, Phone(2900)));
            Assert.AreEqual(GraphicsLevel.Low, GraphicsLevels.Resolve(GraphicsLevels.Auto, Phone(2900)));
            Assert.AreEqual(GraphicsLevel.Medium, GraphicsLevels.Resolve(GameSettings.GraphicsUnset, Phone(5600)));
        }

        // ----- Knob table -----

        [Test]
        public void Knobs_GetCheaperFromHighToLow()
        {
            GraphicsKnobs low = GraphicsLevels.For(GraphicsLevel.Low);
            GraphicsKnobs mid = GraphicsLevels.For(GraphicsLevel.Medium);
            GraphicsKnobs high = GraphicsLevels.For(GraphicsLevel.High);

            Assert.AreEqual(0.7f, low.RenderScale, 0.001f);
            Assert.AreEqual(0.85f, mid.RenderScale, 0.001f);
            Assert.AreEqual(1f, high.RenderScale, 0.001f);
            Assert.Less(low.FlashlightShadow, mid.FlashlightShadow);
            Assert.Less(mid.FlashlightShadow, high.FlashlightShadow);
            Assert.AreEqual(1, low.Msaa);
            Assert.AreEqual(2, mid.Msaa);
            Assert.AreEqual(4, high.Msaa);
            Assert.AreEqual(0, low.MaxEffectLights);
            Assert.AreEqual(1, mid.MaxEffectLights);
            Assert.AreEqual(2, high.MaxEffectLights, "never more than two effect lights, even on High");
            Assert.Less(low.ParticleDensity, mid.ParticleDensity);
            Assert.Less(mid.ParticleDensity, high.ParticleDensity);
            Assert.LessOrEqual(low.LightsPerObject, mid.LightsPerObject);
            Assert.Less(low.Ragdolls, mid.Ragdolls);
            Assert.LessOrEqual(mid.Ragdolls, high.Ragdolls);
            Assert.LessOrEqual(mid.ShadowResolution, high.ShadowResolution);
            Assert.IsFalse(low.Debris);
        }

        [Test]
        public void EffectLights_LowNone_MediumOnlyImportant_HighAll()
        {
            GraphicsKnobs low = GraphicsLevels.For(GraphicsLevel.Low);
            GraphicsKnobs mid = GraphicsLevels.For(GraphicsLevel.Medium);
            GraphicsKnobs high = GraphicsLevels.For(GraphicsLevel.High);

            foreach (FxLightKind kind in new[] { FxLightKind.Small, FxLightKind.Shot, FxLightKind.Big })
            {
                Assert.IsFalse(GraphicsLevels.AllowsLight(low, kind));
                Assert.IsTrue(GraphicsLevels.AllowsLight(high, kind));
            }

            Assert.IsFalse(GraphicsLevels.AllowsLight(mid, FxLightKind.Small), "enemy shots and impacts: no light");
            Assert.IsTrue(GraphicsLevels.AllowsLight(mid, FxLightKind.Shot));
            Assert.IsTrue(GraphicsLevels.AllowsLight(mid, FxLightKind.Big));
        }

        [Test]
        public void Scale_KeepsAtLeastOne()
        {
            Assert.AreEqual(9, GraphicsLevels.Scale(9, 1f));
            Assert.AreEqual(4, GraphicsLevels.Scale(9, 0.4f));
            Assert.AreEqual(1, GraphicsLevels.Scale(2, 0.1f));
            Assert.AreEqual(0, GraphicsLevels.Scale(0, 0.7f));
        }

        // ----- Light cap -----

        [Test]
        public void LightCap_NeverMoreThanMax()
        {
            var cap = new EffectLightCap(2) { Max = 2 };
            Assert.AreEqual(0, cap.Acquire(FxLightKind.Small, 0f, 0.1f));
            Assert.AreEqual(1, cap.Acquire(FxLightKind.Small, 0f, 0.1f));
            Assert.AreEqual(-1, cap.Acquire(FxLightKind.Small, 0f, 0.1f), "full, same priority waits");
            Assert.AreEqual(2, cap.ActiveCount(0.05f));
            Assert.AreEqual(0, cap.Acquire(FxLightKind.Small, 0.2f, 0.1f), "free again after the light ended");
        }

        [Test]
        public void LightCap_BigEventTakesTheLightOfTheSmallest()
        {
            var cap = new EffectLightCap(2) { Max = 2 };
            cap.Acquire(FxLightKind.Shot, 0f, 0.1f);
            cap.Acquire(FxLightKind.Small, 0f, 0.1f);
            Assert.AreEqual(1, cap.Acquire(FxLightKind.Big, 0.01f, 0.25f), "the small one goes first");
            Assert.AreEqual(0, cap.Acquire(FxLightKind.Big, 0.02f, 0.25f), "then the shot");
            Assert.AreEqual(-1, cap.Acquire(FxLightKind.Shot, 0.03f, 0.1f));
        }

        [Test]
        public void LightCap_MaxZeroGivesNoLight_MaxIsClamped()
        {
            var cap = new EffectLightCap(2) { Max = 0 };
            Assert.AreEqual(-1, cap.Acquire(FxLightKind.Big, 0f, 0.2f));
            cap.Max = 9;
            Assert.AreEqual(2, cap.Max);
            cap.Max = 1;
            cap.Acquire(FxLightKind.Shot, 0f, 0.1f);
            Assert.AreEqual(-1, cap.Acquire(FxLightKind.Shot, 0f, 0.1f), "Medium: one light at a time");
        }

        // ----- Setting and old saves -----

        [Test]
        public void Settings_MissingGraphics_BecomesAuto_OldLowAndHighStay()
        {
            var fresh = JsonUtility.FromJson<GameSettings>("{\"graphicsQuality\":1}");
            fresh.Clamp();
            Assert.AreEqual(GraphicsLevels.Auto, fresh.graphics, "the old default Medium was never picked, so Auto");

            var low = JsonUtility.FromJson<GameSettings>("{\"graphicsQuality\":0}");
            low.Clamp();
            Assert.AreEqual(0, low.graphics);

            var high = JsonUtility.FromJson<GameSettings>("{\"graphicsQuality\":2}");
            high.Clamp();
            Assert.AreEqual(2, high.graphics);
        }

        [Test]
        public void Settings_GraphicsIsClamped_AndCopied()
        {
            var s = new GameSettings { graphics = 7 };
            s.Clamp();
            Assert.AreEqual(2, s.graphics);
            s.graphics = -9;
            s.Clamp();
            Assert.AreEqual(GraphicsLevels.Auto, s.graphics);

            var copy = new GameSettings();
            copy.CopyFrom(new GameSettings { graphics = 0 });
            Assert.AreEqual(0, copy.graphics);
        }

        // Six lamps met on one ground tile of the mine and four were allowed: the tile turned dark with hard edges.
        [Test]
        public void TheMine_AllowsEveryLampThatMeets_OnEveryLevel([Values] GraphicsLevel level)
        {
            Assert.GreaterOrEqual(GraphicsApplier.LightsFor(GraphicsLevels.For(level), Dustline.Raid.MineAmbience.LightsTogether), 8);
            Assert.AreEqual(GraphicsLevels.For(level).LightsPerObject, GraphicsApplier.LightsFor(GraphicsLevels.For(level), 0), "other maps stay as they are");
        }
    }
}
