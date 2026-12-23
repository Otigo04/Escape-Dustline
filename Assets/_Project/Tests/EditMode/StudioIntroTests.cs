using Dustline.Core;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class StudioIntroTests
    {
        [Test]
        public void AtTheEnd_ItIsTheLogo()
        {
            for (int i = 0; i < 5; i++)
            {
                Assert.That(IntroMotion.Height(i, IntroMotion.Length), Is.Zero);
                Assert.That((IntroMotion.Squash(i, IntroMotion.Length) - Vector2.one).magnitude, Is.LessThan(0.01f));
            }
            Assert.That(IntroMotion.LidOf(false, IntroMotion.Length), Is.Zero);
            Assert.That(IntroMotion.LidOf(true, IntroMotion.Length), Is.EqualTo(IntroMotion.Suspicious));
            Assert.That(IntroMotion.Look(IntroMotion.Length), Is.Zero);
            Assert.That(IntroMotion.NameShown(IntroMotion.Length), Is.EqualTo(1f));
        }

        [Test]
        public void EyesAreShut_UntilAllLettersLanded()
        {
            Assert.That(IntroMotion.Height(4, IntroMotion.EyesOpen), Is.Zero);
            Assert.That(IntroMotion.LidOf(false, IntroMotion.EyesOpen), Is.EqualTo(1f));
            Assert.That(IntroMotion.LidOf(true, IntroMotion.EyesOpen), Is.EqualTo(1f));
        }

        [Test]
        public void Lid_CoversTheUpperPart()
        {
            var square = new[] { new Vector2(0, 0), new Vector2(100, 0), new Vector2(100, 100), new Vector2(0, 100) };
            foreach (Vector2 p in StudioIntro.Above(square, 40f, 0f))
                Assert.That(p.y, Is.LessThanOrEqualTo(40.01f));
            Assert.AreEqual(4, StudioIntro.Above(square, 40f, 0f).Length);
        }

        [Test]
        public void Sound_IsThereAndEndsAboutWithThePicture()
        {
            var clip = Resources.Load<AudioClip>(StudioIntro.Sound);
            Assert.IsNotNull(clip);
            Assert.That(clip.length, Is.EqualTo(IntroMotion.Length).Within(0.4f));
        }
    }
}
