using System;
using NUnit.Framework;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class Round5CombatRulesTests
    {
        [TestCase(0, 0, SkillGesture.Tap)]
        [TestCase(0, 80, SkillGesture.Up)]
        [TestCase(80, 0, SkillGesture.Right)]
        [TestCase(0, -80, SkillGesture.Down)]
        [TestCase(-80, 0, SkillGesture.Left)]
        public void HeldGuard_SelectsImmediatelyWithoutARelease(float x, float y, SkillGesture expected)
        {
            Assert.That(GestureClassifier.GuardDirection(x, y), Is.EqualTo(expected));
        }

        [Test]
        public void GuardRecovery_FillsInFiveSecondsReleasedAndSevenSecondsHeld_AndNeverExceedsCapacity()
        {
            var settings = new GuardSettings();
            Assert.That(GuardRules.Recover(0, false, GuardRules.ReleasedRecoverySeconds, settings),
                Is.EqualTo(GuardRules.MaxStamina).Within(.001));
            Assert.That(GuardRules.Recover(0, true, GuardRules.HeldRecoverySeconds, settings, 100f),
                Is.EqualTo(GuardRules.MaxStamina).Within(.001));
            Assert.That(GuardRules.Recover(GuardRules.MaxStamina - 2f, true, 1, settings),
                Is.EqualTo(GuardRules.MaxStamina));
            Assert.That(GuardRules.Recover(20, false, float.NaN, settings), Is.EqualTo(20));
            float split = 0;
            for (int i = 0; i < 70; i++) split = GuardRules.Recover(split, true, .1f, settings, 100f);
            Assert.That(split, Is.EqualTo(GuardRules.MaxStamina).Within(.001));
        }

        [Test]
        public void AllGuardDefaults_AreValidDistinctAndAffordable()
        {
            for (int i = 0; i < SkillLoadout.GuardCount; i++)
            {
                var move = SkillLoadout.Builtin(SkillLoadout.DefaultGuardId(i));
                Assert.That(MoveValidator.Validate(move), Is.Null);
                Assert.That(move.kind, Is.EqualTo(MoveKind.Guard));
                Assert.That(GuardRules.Cost(move, new FighterProportions(), null, null),
                    Is.InRange(0.01f, GuardRules.MaxStamina - .01f));
                if (i > 0) Assert.That(GuardRules.SameMotion(move, MoveFactory.Guard()), Is.False);
            }
        }

        [Test]
        public void SameMotion_IgnoresNamesAndIdsButDetectsChangedJointTravel()
        {
            var first = MoveFactory.Guard();
            var copy = MoveFactory.Clone(first); copy.id = Guid.NewGuid().ToString("N"); copy.name = "New title";
            Assert.That(GuardRules.SameMotion(first, copy), Is.True);
            copy.tracks.Find(t => t.joint == JointId.RightElbow).keys[2].angle -= 10;
            Assert.That(GuardRules.SameMotion(first, copy), Is.False);
        }

        [Test]
        public void SaveSelection_UpdatesAllChosenSlotsAndPreservesUnselectedSources()
        {
            var skills = new string[20]; var guards = new string[5];
            for (int i = 0; i < skills.Length; i++) skills[i] = SkillLoadout.DefaultId(i);
            for (int i = 0; i < guards.Length; i++) guards[i] = SkillLoadout.DefaultGuardId(i);
            var move = MoveFactory.Guard(); var selection = new bool[25];
            selection[4] = selection[11] = selection[20] = selection[24] = true;
            Assert.That(SkillLoadout.ApplySelection(move.id, move.kind, selection, skills, guards, out var next, out var nextGuards), Is.True);
            Assert.That(next[4], Is.EqualTo(move.id)); Assert.That(next[11], Is.EqualTo(move.id));
            Assert.That(nextGuards[0], Is.EqualTo(move.id)); Assert.That(nextGuards[4], Is.EqualTo(move.id));
            Assert.That(next[5], Is.EqualTo(skills[5])); Assert.That(nextGuards[2], Is.EqualTo(guards[2]));
            Assert.That(skills[4], Is.Not.EqualTo(move.id)); Assert.That(guards[4], Is.Not.EqualTo(move.id));
            Assert.That(SkillLoadout.ApplySelection(move.id, MoveKind.Kick, selection, skills, guards, out _, out _), Is.False);
        }

        [TestCase(-1f)]
        [TestCase(0f)]
        [TestCase(1f)]
        public void KnockoutMotion_StaysMostlyHorizontalWithOnlyASmallLift(float rise)
        {
            var direction = ImpactMotion.Direction(new Vector2(1, rise * 100), Vector2.right);
            var velocity = ImpactMotion.Velocity(18, 4.5f, 1, direction, true);
            Assert.That(velocity.x, Is.GreaterThan(0));
            Assert.That(Mathf.Abs(velocity.x), Is.LessThanOrEqualTo(ImpactMotion.MaximumKnockoutSpeed));
            Assert.That(velocity.y, Is.InRange(0f, ImpactMotion.MaximumLiftSpeed));
            Assert.That(Mathf.Abs(velocity.x), Is.GreaterThan(velocity.y * 4));
            if (rise <= 0) Assert.That(velocity.y, Is.Zero);
        }

        [Test]
        public void Knockback_MirrorsAndMassReducesSpeed_WithoutPullingVictimThroughAttacker()
        {
            var left = ImpactMotion.Direction(new Vector2(-2, 1), Vector2.left);
            Assert.That(left.x, Is.LessThan(0));
            Assert.That(ImpactMotion.Direction(Vector2.left, Vector2.right).x, Is.GreaterThan(0));
            var normal = ImpactMotion.Velocity(18, 4.5f, 1, left, true);
            var heavy = ImpactMotion.Velocity(18, 4.5f, 3, left, true);
            Assert.That(Mathf.Abs(heavy.x), Is.LessThan(Mathf.Abs(normal.x)));
        }

        [Test]
        public void SlowMotion_RestoresSpeedAndPausePreservesRemainingEffect()
        {
            var clock = new CombatTimeState(); clock.Hit();
            Assert.That(clock.Scale, Is.EqualTo(.4f));
            clock.Advance(.05f); clock.Paused = true;
            clock.Advance(3); Assert.That(clock.Age, Is.EqualTo(.05f));
            Assert.That(clock.Scale, Is.Zero);
            clock.Paused = false; clock.Advance(.061f);
            Assert.That(clock.Scale, Is.EqualTo(1f));
        }

        [Test]
        public void Knockout_HasPriority_ShowsBannerAfterTravel_ThenFinishes()
        {
            var clock = new CombatTimeState(); clock.BeginKnockout();
            clock.Advance(.7f); clock.Hit();
            Assert.That(clock.Age, Is.EqualTo(.7f));
            Assert.That(clock.RevealKnockout, Is.False);
            clock.Advance(.4f); Assert.That(clock.RevealKnockout, Is.True);
            Assert.That(clock.RoundFinished, Is.False);
            clock.Advance(.6f); Assert.That(clock.RoundFinished, Is.True);
            clock.Reset(); Assert.That(clock.Scale, Is.EqualTo(1f));
            Assert.That(clock.RevealKnockout, Is.False);
        }

        [TestCase(0, 0, RoundOutcome.Draw)]
        [TestCase(0, 10, RoundOutcome.OpponentWon)]
        [TestCase(10, 0, RoundOutcome.PlayerWon)]
        [TestCase(10, 10, RoundOutcome.Ongoing)]
        public void Outcome_AccountsForBothFightersBeforeChoosingAWinner(int a, int b, RoundOutcome expected)
        {
            Assert.That(RoundResults.Evaluate(a, b), Is.EqualTo(expected));
        }
    }
}
