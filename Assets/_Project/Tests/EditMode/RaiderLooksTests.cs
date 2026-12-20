using System.Collections.Generic;
using System.Linq;
using Dustline.Characters;
using Dustline.Profile;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    public class RaiderLooksTests
    {
        static readonly Appearance Signature = new Appearance { hat = "hat_beanie", top = "top_black", pants = "pants_camo", hair = "" };
        static readonly string[] SignatureExtras = { "Extra_Vest" };

        static string Key(Appearance a, string[] extras) =>
            $"{a.hat}|{a.hair}|{a.top}|{a.pants}|{a.skinTone}|{a.hairColor}|{string.Join(",", extras.OrderBy(e => e))}";

        [Test]
        public void TheSameSeed_GivesTheSameLook()
        {
            RaiderLooks.Pick(42, Signature, SignatureExtras, out Appearance a, out string[] ea);
            RaiderLooks.Pick(42, Signature, SignatureExtras, out Appearance b, out string[] eb);
            Assert.AreEqual(Key(a, ea), Key(b, eb));
        }

        [Test]
        public void ManySeeds_GiveManyDifferentRaiders()
        {
            var looks = new HashSet<string>();
            for (int seed = 0; seed < 60; seed++)
            {
                RaiderLooks.Pick(seed, Signature, SignatureExtras, out Appearance a, out string[] e);
                looks.Add(Key(a, e));
            }

            Assert.GreaterOrEqual(looks.Count, 40);
        }

        [Test]
        public void EveryLook_KeepsTheSignatureExtras_AndAHoodMeansNoHat()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                RaiderLooks.Pick(seed, Signature, SignatureExtras, out Appearance a, out string[] e);
                CollectionAssert.Contains(e, "Extra_Vest", "seed " + seed);
                Assert.AreEqual(e.Length, e.Distinct().Count(), "seed " + seed);
                if (e.Contains("Extra_Hood"))
                    Assert.AreEqual("", a.hat, "seed " + seed);
            }
        }

        [Test]
        public void EveryPiece_ExistsInTheCatalog_AndOnTheModel()
        {
            var catalog = Resources.Load<CosmeticCatalog>("CosmeticCatalog");
            foreach (string id in RaiderLooks.Hats.Concat(RaiderLooks.Hairs).Concat(RaiderLooks.Tops).Concat(RaiderLooks.Pants))
                if (!string.IsNullOrEmpty(id))
                    Assert.IsTrue(catalog.TryGet(id, out _), id);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Character.fbx");
            var names = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            foreach (string extra in RaiderLooks.Extras)
                Assert.IsTrue(names.Contains(extra), extra);
        }
    }
}
