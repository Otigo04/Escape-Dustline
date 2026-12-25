using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class SignalLayoutTests
    {
        [Test]
        public void TheLayoutHasNoProblems() => Assert.That(SignalCheck.Problems(), Is.Empty);

        [Test]
        public void EveryPieceHasAModel()
        {
            var used = SignalLayout.Props.Select(p => p.Piece).Concat(SignalLayout.Buildings.Select(b => b.Model)).Concat(SignalDressing.Generate().Select(s => s.Piece))
                .Concat(SignalGround.Cliffs().Select(c => c.Piece)).Concat(SignalGround.Around().Select(c => c.Piece)).Concat(new[] { "Ramp", "Stairs" }).Distinct();
            foreach (string piece in used)
                Assert.That(System.IO.File.Exists(SignalKit.PathOf(piece)), piece);
        }

        [Test]
        public void NothingBlocksTheMiddleOfARamp()
        {
            foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
                for (float d = -1f; d <= SignalPlan.Ramp.Length + 1f; d += 0.5f)
                    foreach (SignalGround.Solid s in SignalGround.Solids())
                        Assert.That(Holds(s, r.At(d) + Vector3.up), Is.False, $"{s.Name} on {r.Id} at {d}");
        }

        [Test]
        public void TheBridgeIsOpenFromEndToEnd()
        {
            Vector2 from = SignalLayout.BridgeFrom, to = SignalLayout.BridgeTo, step = (to - from).normalized;
            for (float d = -1.5f; d <= Vector2.Distance(from, to) + 1.5f; d += 0.25f)
            {
                Vector2 p = from + step * d;
                foreach (SignalGround.Solid s in SignalGround.Solids())
                    Assert.That(Holds(s, new Vector3(p.x, SignalGround.BridgeHeight + 1f, p.y)), Is.False, $"{s.Name} at {d}");
            }
        }

        static bool Holds(SignalGround.Solid s, Vector3 p)
        {
            Vector3 local = Quaternion.Euler(0f, -s.Yaw, 0f) * (p - s.Center);
            return Mathf.Abs(local.x) < s.Size.x * 0.5f && Mathf.Abs(local.y) < s.Size.y * 0.5f && Mathf.Abs(local.z) < s.Size.z * 0.5f;
        }
    }
}
