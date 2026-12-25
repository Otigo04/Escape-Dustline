using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The animation of the bosses only follows the fight: a blow has to be seen in the frame it hurts, and nothing may be
    // left standing when an attack is broken off.
    public class BossMoveTests
    {
        static readonly BossKind[] Bosses = { BossKind.Foreman, BossKind.Dynamo, BossKind.Compactor, BossKind.Reaper, BossKind.Switchman, BossKind.Poacher, BossKind.Powderman, BossKind.Bullnuss, BossKind.Paulingo, BossKind.Dschungelmungel, BossKind.Lampman, BossKind.Lineman, BossKind.Weatherman, BossKind.Announcer };

        static BossMoveInfo Info(BossKind boss, BossMove move)
        {
            Assert.IsTrue(BossMoves.TryGet(boss, move, out BossMoveInfo info), $"{boss} has no {move}");
            return info;
        }

        [Test]
        public void Contact_IsTheMomentOfTheDamage()
        {
            Assert.AreEqual(ForemanBoss.SlamWarn, Info(BossKind.Foreman, BossMove.Slam).Contact);
            Assert.AreEqual(ForemanBoss.TapCall, Info(BossKind.Foreman, BossMove.Tap).Contact);
            Assert.AreEqual(ForemanBoss.ShiftWarn, Info(BossKind.Foreman, BossMove.Shift).Contact);
            Assert.AreEqual(DynamoBoss.ArcWarn, Info(BossKind.Dynamo, BossMove.Arc).Contact);
            Assert.AreEqual(DynamoBoss.BurstWarn, Info(BossKind.Dynamo, BossMove.Burst).Contact);
            Assert.AreEqual(CompactorBoss.ChargeWarn, Info(BossKind.Compactor, BossMove.Warn).Contact);
            Assert.AreEqual(CompactorBoss.MagnetWarn, Info(BossKind.Compactor, BossMove.Magnet).Contact);
            Assert.AreEqual(CompactorBoss.CubeWarn, Info(BossKind.Compactor, BossMove.Crane).Contact);
            Assert.AreEqual(BossMath.StunSeconds, Info(BossKind.Compactor, BossMove.Stun).Length);
            Assert.GreaterOrEqual(Info(BossKind.Compactor, BossMove.Magnet).Length, CompactorBoss.MagnetWarn + CompactorBoss.MagnetSeconds);
            Assert.AreEqual(ReaperBoss.SweepWarn, Info(BossKind.Reaper, BossMove.Sweep).Contact);
            Assert.AreEqual(ReaperBoss.ThrowWarn, Info(BossKind.Reaper, BossMove.Throw).Contact);
            Assert.AreEqual(ReaperBoss.CatchLead, Info(BossKind.Reaper, BossMove.Catch).Contact);
            Assert.AreEqual(ReaperBoss.DiveSeconds, Info(BossKind.Reaper, BossMove.Dive).Contact);
            Assert.AreEqual(ReaperBoss.LeapWarn, Info(BossKind.Reaper, BossMove.Leap).Contact);
            foreach (BossKind jumper in new[] { BossKind.Reaper, BossKind.Switchman, BossKind.Poacher, BossKind.Powderman, BossKind.Bullnuss, BossKind.Paulingo, BossKind.Dschungelmungel })
            {
                Assert.AreEqual(VaultMath.Land, Info(jumper, BossMove.Leap).Contact);
                Assert.GreaterOrEqual(Info(jumper, BossMove.Leap).Length, VaultMath.End);
            }
            Assert.AreEqual(ReaperBoss.HarvestWarn, Info(BossKind.Reaper, BossMove.Harvest).Contact);
            Assert.AreEqual(ReaperBoss.BackContact, Info(BossKind.Reaper, BossMove.Back).Contact);
            Assert.AreEqual(ReaperBoss.HandsCall, Info(BossKind.Reaper, BossMove.Roar).Contact);
            Assert.AreEqual(ReaperBoss.StunSeconds, Info(BossKind.Reaper, BossMove.Stun).Length);
            Assert.AreEqual(SwitchmanBoss.LeverWarn, Info(BossKind.Switchman, BossMove.Sweep).Contact);
            Assert.AreEqual(SwitchmanBoss.BackWarn, Info(BossKind.Switchman, BossMove.Back).Contact);
            Assert.AreEqual(SwitchmanBoss.PointsStrike, Info(BossKind.Switchman, BossMove.Points).Contact);
            Assert.AreEqual(SwitchmanBoss.ThrowWarn, Info(BossKind.Switchman, BossMove.Throw).Contact);
            Assert.AreEqual(SwitchmanBoss.TurnStrike, Info(BossKind.Switchman, BossMove.Turn).Contact);
            Assert.AreEqual(SwitchmanBoss.SignalRaised, Info(BossKind.Switchman, BossMove.Signal).Contact);
            Assert.AreEqual(SwitchmanBoss.ExhaustedSeconds, Info(BossKind.Switchman, BossMove.Stun).Length);
            Assert.AreEqual(PoacherMath.ShotWarn, Info(BossKind.Poacher, BossMove.Snipe).Contact);
            Assert.AreEqual(PoacherBoss.SnareRelease, Info(BossKind.Poacher, BossMove.Snare).Contact);
            Assert.AreEqual(PoacherMath.ButtWarn, Info(BossKind.Poacher, BossMove.Butt).Contact);
            Assert.AreEqual(PoacherBoss.WhistleWarn, Info(BossKind.Poacher, BossMove.Whistle).Contact);
            Assert.AreEqual(PoacherMath.LightsWarn, Info(BossKind.Poacher, BossMove.Vanish).Contact);
            Assert.AreEqual(PoacherBoss.OpenSeconds, Info(BossKind.Poacher, BossMove.Stun).Length);
            Assert.AreEqual(PowdermanMath.StickRelease, Info(BossKind.Powderman, BossMove.Throw).Contact);
            Assert.AreEqual(PowdermanMath.KegWarn, Info(BossKind.Powderman, BossMove.Roll).Contact);
            Assert.AreEqual(PowdermanMath.DrillWarn, Info(BossKind.Powderman, BossMove.Drill).Contact);
            Assert.AreEqual(PowdermanMath.SlamWarn, Info(BossKind.Powderman, BossMove.Slam).Contact);
            Assert.AreEqual(PowdermanMath.ClearRelease, Info(BossKind.Powderman, BossMove.Clear).Contact);
            Assert.AreEqual(PowdermanMath.HornWarn, Info(BossKind.Powderman, BossMove.Horn).Contact);
            Assert.AreEqual(PowdermanMath.FuseLight, Info(BossKind.Powderman, BossMove.Fuse).Contact);
            Assert.AreEqual(PowdermanMath.FuseLock, Info(BossKind.Powderman, BossMove.Brace).Contact);
            Assert.AreEqual(PowdermanBoss.StunSeconds, Info(BossKind.Powderman, BossMove.Stun).Length);
            Assert.AreEqual(BullnussMath.RushWarn, Info(BossKind.Bullnuss, BossMove.Warn).Contact);
            Assert.AreEqual(BullnussMath.NutWarn, Info(BossKind.Bullnuss, BossMove.Throw).Contact);
            Assert.AreEqual(BullnussMath.PullWarn, Info(BossKind.Bullnuss, BossMove.Catch).Contact);
            Assert.AreEqual(BullnussMath.CarouselWarn, Info(BossKind.Bullnuss, BossMove.Spin).Contact);
            Assert.GreaterOrEqual(Info(BossKind.Bullnuss, BossMove.Spin).Length, BullnussMath.CarouselWarn + BullnussMath.CarouselSeconds);
            Assert.AreEqual(BullnussMath.CrackerWarn, Info(BossKind.Bullnuss, BossMove.Pound).Contact);
            Assert.AreEqual(BullnussMath.ShellClose, Info(BossKind.Bullnuss, BossMove.Shell).Contact);
            Assert.GreaterOrEqual(Info(BossKind.Bullnuss, BossMove.Shell).Length, BullnussMath.ShellClose + BullnussMath.ShellSeconds);
            Assert.AreEqual(BullnussMath.BellWarn, Info(BossKind.Bullnuss, BossMove.Bell).Contact);
            Assert.LessOrEqual(Info(BossKind.Bullnuss, BossMove.Bell).Length, BullnussMath.BellGap);
            Assert.AreEqual(BullnussMath.DoormanWarn, Info(BossKind.Bullnuss, BossMove.Grab).Contact);
            Assert.AreEqual(BullnussMath.ShotWarn, Info(BossKind.Bullnuss, BossMove.Burst).Contact);
            Assert.AreEqual(BullnussMath.LongStun, Info(BossKind.Bullnuss, BossMove.Stun).Length);
            Assert.AreEqual(PaulingoMath.ThrowWarn, Info(BossKind.Paulingo, BossMove.Throw).Contact);
            Assert.AreEqual(PaulingoMath.FanWarn, Info(BossKind.Paulingo, BossMove.Fan).Contact);
            Assert.AreEqual(PaulingoMath.WhistleCall, Info(BossKind.Paulingo, BossMove.Whistle).Contact);
            Assert.AreEqual(PaulingoMath.FuseLight, Info(BossKind.Paulingo, BossMove.Fuse).Contact);
            Assert.AreEqual(PaulingoMath.SmokeBurst, Info(BossKind.Paulingo, BossMove.Vanish).Contact);
            Assert.AreEqual(PaulingoMath.SackWarn, Info(BossKind.Paulingo, BossMove.Sweep).Contact);
            Assert.AreEqual(PaulingoMath.HoldWarn, Info(BossKind.Paulingo, BossMove.HoldUp).Contact);
            Assert.AreEqual(PaulingoMath.HoldLength, Info(BossKind.Paulingo, BossMove.HoldUp).Length);
            Assert.AreEqual(PaulingoMath.SignalCall, Info(BossKind.Paulingo, BossMove.Signal).Contact);
            Assert.AreEqual(PaulingoMath.BurnWarn, Info(BossKind.Paulingo, BossMove.Burst).Contact);
            Assert.AreEqual(PaulingoMath.CrateWarn, Info(BossKind.Paulingo, BossMove.Crate).Contact);
            Assert.AreEqual(PaulingoMath.StunClip, Info(BossKind.Paulingo, BossMove.Stun).Length);
            // borrowed from the Compactor: the lamp goes into the ground when the rocks are called and when it hits
            Assert.AreEqual(LampmanMath.BarrageCall, Info(BossKind.Lampman, BossMove.Crane).Contact);
            Assert.AreEqual(LampmanMath.SlamWarn, Info(BossKind.Lampman, BossMove.Crane).Contact);
            Assert.LessOrEqual(Info(BossKind.Lampman, BossMove.Warn).Contact, LampmanMath.BeamWarn);
            Assert.LessOrEqual(Info(BossKind.Lampman, BossMove.Stun).Length, LampmanMath.ReloadSeconds);
            // borrowed from the Poacher
            Assert.AreEqual(LinemanMath.BoltWarn, Info(BossKind.Lineman, BossMove.Snipe).Contact);
            Assert.AreEqual(LinemanMath.CableThrow, Info(BossKind.Lineman, BossMove.Snare).Contact);
            Assert.AreEqual(LinemanMath.ButtWarn, Info(BossKind.Lineman, BossMove.Butt).Contact);
            Assert.AreEqual(LinemanMath.OpenSeconds, Info(BossKind.Lineman, BossMove.Stun).Length);
            Assert.AreEqual(VaultMath.Land, Info(BossKind.Lineman, BossMove.Leap).Contact);
            // borrowed from the Compactor
            Assert.AreEqual(WeathermanMath.HailCall, Info(BossKind.Weatherman, BossMove.Crane).Contact);
            Assert.AreEqual(WeathermanMath.SlamWarn, Info(BossKind.Weatherman, BossMove.Crane).Contact);
            Assert.LessOrEqual(Info(BossKind.Weatherman, BossMove.Warn).Contact, WeathermanMath.GustAgain);
            Assert.LessOrEqual(Info(BossKind.Weatherman, BossMove.Stun).Length, WeathermanMath.RestSeconds);
            // borrowed from the Switchman: the swing is started so late that it ends in the blow
            Assert.AreEqual(1f, Info(BossKind.Announcer, BossMove.Sweep).Contact);
            Assert.AreEqual(0.8f, Info(BossKind.Announcer, BossMove.Turn).Contact);
            Assert.AreEqual(AnnouncerMath.OpenSeconds, Info(BossKind.Announcer, BossMove.Stun).Length);
            const BossKind mungel = BossKind.Dschungelmungel;
            Assert.AreEqual(MungelMath.NutsWarn, Info(mungel, BossMove.Throw).Contact);
            Assert.AreEqual(MungelMath.PawWarn, Info(mungel, BossMove.Warn).Contact);
            Assert.AreEqual(MungelMath.SwingLand, Info(mungel, BossMove.Swing).Contact);
            Assert.AreEqual(MungelMath.SwingLength, Info(mungel, BossMove.Swing).Length);
            Assert.AreEqual(MungelMath.DrumWarn, Info(mungel, BossMove.Drum).Contact);
            Assert.AreEqual(MungelMath.DrumLength, Info(mungel, BossMove.Drum).Length);
            Assert.AreEqual(MungelMath.RootsWarn, Info(mungel, BossMove.Pound).Contact);
            Assert.AreEqual(MungelMath.PeelsWarn, Info(mungel, BossMove.Spin).Contact);
            Assert.AreEqual(MungelMath.WhipWarn, Info(mungel, BossMove.Whip).Contact);
            Assert.GreaterOrEqual(Info(mungel, BossMove.Grab).Length, MungelMath.HugLongest);
            Assert.AreEqual(MungelMath.VanishAt, Info(mungel, BossMove.Vanish).Contact);
            Assert.AreEqual(MungelMath.RainCall, Info(mungel, BossMove.Roar).Contact);
            Assert.AreEqual(MungelMath.SlipClip, Info(mungel, BossMove.Slip).Length);
            Assert.AreEqual(MungelMath.StunClip, Info(mungel, BossMove.Stun).Length);
            Assert.GreaterOrEqual(Info(mungel, BossMove.Signal).Length, MungelMath.ParrotRest);
        }

        static IEnumerable<string> Clips()
        {
            foreach (BossKind boss in Bosses)
                for (int i = 0; i < BossMoves.Count; i++)
                    if (BossMoves.Clip(boss, (BossMove)i) != null)
                        yield return boss + "/" + (BossMove)i;
        }

        [TestCaseSource(nameof(Clips))]
        public void ClipSet_HasTheClip(string name)
        {
            string[] part = name.Split('/');
            var boss = (BossKind)System.Enum.Parse(typeof(BossKind), part[0]);
            var move = (BossMove)System.Enum.Parse(typeof(BossMove), part[1]);
            var set = Resources.Load<CharacterClipSet>("BossClips");
            Assert.IsNotNull(set, "Resources/BossClips is missing: run Dustline > Build Boss Clips.");
            AnimationClip clip = set.Get(BossMoves.Clip(boss, move));
            Assert.IsTrue(clip != null, $"Clip '{BossMoves.Clip(boss, move)}' is missing: run Dustline > Build Boss Clips.");
            if (BossMoves.TryGet(boss, move, out BossMoveInfo info))
                Assert.AreEqual(info.Length, clip.length, 0.02f, "the clip and the table have different lengths");
        }

        [Test]
        public void Interrupt_EndsEveryAttack_AndFadesOut([ValueSource(nameof(Bosses))] BossKind boss)
        {
            for (int i = 0; i < BossMoves.Count; i++)
            {
                var move = (BossMove)i;
                if (!BossMoves.TryGet(boss, move, out BossMoveInfo info) || !info.Attack)
                    continue;
                var player = new MovePlayer(boss);
                Assert.IsTrue(player.Play(move, 10f));
                float now = Run(player, 10f, 0.3f);
                Assert.AreEqual(1f, player.Weight(move), $"{move} is not fully in after 0.3 s");
                player.Interrupt();
                Assert.AreEqual(BossMove.None, player.Current);
                Run(player, now, 0.3f);
                Assert.AreEqual(0f, player.Weight(move), $"{move} hangs on after it was broken off");
            }
        }

        [Test]
        public void EveryMoveButDeath_EndsByItself([ValueSource(nameof(Bosses))] BossKind boss)
        {
            for (int i = 0; i < BossMoves.Count; i++)
            {
                var move = (BossMove)i;
                if (!BossMoves.TryGet(boss, move, out BossMoveInfo info) || info.Loop)
                    continue;
                var player = new MovePlayer(boss);
                player.Play(move, 0f);
                Run(player, 0f, info.Length + 0.3f);
                Assert.AreEqual(move == BossMove.Death ? 1f : 0f, player.Weight(move), move.ToString());
            }
        }

        [Test]
        public void FollowThrough_PlaysOn_WhenTheAttackIsOver()
        {
            var player = new MovePlayer(BossKind.Foreman);
            player.Play(BossMove.Slam, 0f);
            Run(player, 0f, ForemanBoss.SlamWarn);
            player.Finish();
            Assert.AreEqual(BossMove.Slam, player.Current);

            // the charge has no end of its own
            player = new MovePlayer(BossKind.Compactor);
            player.Play(BossMove.Run, 0f);
            player.Finish();
            Assert.AreEqual(BossMove.None, player.Current);
        }

        [Test]
        public void Stun_SurvivesABlast()
        {
            var player = new MovePlayer(BossKind.Compactor);
            player.Play(BossMove.Run, 0f);
            player.Play(BossMove.Stun, 1f);
            player.Interrupt();
            Assert.AreEqual(BossMove.Stun, player.Current);
        }

        [Test]
        public void Ranks_AttacksBeforeShow_DeathBeforeAll()
        {
            var player = new MovePlayer(BossKind.Compactor);
            Assert.IsTrue(player.Play(BossMove.Hit, 0f));
            Assert.IsTrue(player.Play(BossMove.Shot, 0f));
            Assert.IsTrue(player.Play(BossMove.Roar, 0f));
            Assert.IsFalse(player.Play(BossMove.Shot, 0f), "a shot does not cut the roar");
            Assert.IsTrue(player.Play(BossMove.Rage, 0f));
            Assert.IsTrue(player.Play(BossMove.Warn, 0f));
            Assert.IsFalse(player.Play(BossMove.Crane, 0f), "the crane call does not cut a charge");
            Assert.IsTrue(player.Play(BossMove.Death, 0f));
            Assert.IsFalse(player.Play(BossMove.Warn, 0f));
            Assert.IsFalse(player.Play(BossMove.Slam, 0f), "not his move");
        }

        static float Run(MovePlayer player, float now, float seconds)
        {
            for (float end = now + seconds; now < end;)
            {
                now += 1f / 60f;
                player.Tick(now, 1f / 60f);
            }
            return now;
        }
    }
}
