using System.Collections.Generic;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class CreditsTests
    {
        [Test]
        public void Lines_AreReadWithAndWithoutReason()
        {
            List<CreditsList.Block> blocks = CreditsList.Read("// note\r\n# Thanks\r\nMax | tested\r\n\r\n// Tom | hidden\r\nMia\r\n");
            Assert.AreEqual(1, blocks.Count);
            Assert.AreEqual("Thanks", blocks[0].Title);
            Assert.AreEqual(2, blocks[0].Lines.Count);
            Assert.AreEqual("Max", blocks[0].Lines[0].Name);
            Assert.AreEqual("tested", blocks[0].Lines[0].What);
            Assert.AreEqual("Mia", blocks[0].Lines[1].Name);
            Assert.AreEqual("", blocks[0].Lines[1].What);
        }

        [Test]
        public void HeadingWithoutNames_IsNotShown() => Assert.IsEmpty(CreditsList.Read("# Empty\n// Max\n"));

        [Test]
        public void NoText_GivesNothing() => Assert.IsEmpty(CreditsList.Read(null));

        // the font licence wants its maker named
        [Test]
        public void TheFile_IsThere_AndNamesTheFont()
        {
            var file = Resources.Load<TextAsset>("Credits");
            Assert.IsNotNull(file);
            Assert.IsTrue(CreditsList.Read(file.text).Exists(b => b.Lines.Exists(l => l.What.Contains("Bebas Neue"))));
        }
    }
}
