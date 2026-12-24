using Dustline.UI;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class WindowTextTests
    {
        [TestCase(0, "0")]
        [TestCase(99_999, "99999")]
        [TestCase(100_000, "100K")]
        [TestCase(999_999, "999K")]
        [TestCase(1_000_000, "1.0M")]
        [TestCase(2_147_483_647, "2147.4M")]
        public void BigNumbers_FitTheirTile(int number, string text) => Assert.AreEqual(text, ProfileWindow.Short(number));
    }
}
