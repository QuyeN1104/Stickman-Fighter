using System;
using NUnit.Framework;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class GuardAndGestureTests
    {
        [TestCase(HurtRegion.Head, 12)]
        [TestCase(HurtRegion.Body, 4)]
        [TestCase(HurtRegion.Arms, 2)]
        [TestCase(HurtRegion.Legs, 5)]
        public void GuardDamage_DependsOnRegionAndNeverProtectsHead(HurtRegion region, int expected)
        {
            Assert.That(GuardRules.Damage(12, true, region, new GuardSettings()), Is.EqualTo(expected));
            Assert.That(GuardRules.Damage(12, false, region, new GuardSettings()), Is.EqualTo(12));
        }

        [Test]
        public void GuardCost_ChargesExtraMotionButNoAdditionalStationaryHold()
        {
            var profile = new FighterProportions(); var settings = new GuardSettings();
            var simple = MoveFactory.Guard();
            simple.duration = .4f;
            foreach (var track in simple.tracks)
                foreach (var key in track.keys) key.time *= .8f;
            float original = GuardRules.Cost(simple, profile, null, settings);
            var longer = MoveFactory.Clone(simple);
            longer.duration = MoveValidator.MaxDuration;
            foreach (var track in longer.tracks)
                track.keys.Add(new PoseKey { time = longer.duration, angle = track.keys[track.keys.Count - 1].angle });
            Assert.That(GuardRules.Cost(longer, profile, null, settings), Is.EqualTo(original).Within(.001f));
            var complex = MoveFactory.Clone(simple);
            var shoulder = complex.tracks.Find(track => track.joint == JointId.RightShoulder);
            shoulder.keys[1].angle = -120f; shoulder.keys[2].angle = 120f;
            Assert.That(GuardRules.Cost(complex, profile, null, settings), Is.GreaterThan(original));
            Assert.That(original, Is.GreaterThan(0).And.LessThan(100));
        }

        [TestCase(80f, 0f, SkillGesture.Right)]
        [TestCase(-80f, 0f, SkillGesture.Left)]
        [TestCase(0f, 80f, SkillGesture.Up)]
        [TestCase(0f, -80f, SkillGesture.Down)]
        public void Gesture_HoldAndDragResolvesOneDirection(float x, float y, SkillGesture expected)
        {
            Assert.That(GestureClassifier.Resolve(x, y, .2f, out var actual), Is.True);
            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(GestureClassifier.Resolve(x, y, .05f, out _), Is.False);
        }

        [Test]
        public void Gesture_StationaryHoldIsTapAndInvalidInputCannotTrigger()
        {
            Assert.That(GestureClassifier.Resolve(0, 0, 2f, out var actual), Is.True);
            Assert.That(actual, Is.EqualTo(SkillGesture.Tap));
            Assert.That(GestureClassifier.Resolve(float.NaN, 0, .2f, out _), Is.False);
            Assert.That(GestureClassifier.Resolve(0, 0, -1f, out _), Is.False);
        }

        [Test]
        public void GuardDrag_LongReachThenShortTurns_ChangesWithoutReturningToCenter()
        {
            var drag = new GuardDragState();
            Assert.That(drag.Begin(0, 0), Is.True);
            Assert.That(drag.Selected, Is.EqualTo(SkillGesture.Tap));
            Assert.That(drag.Move(1000, 0, out var choice), Is.True);
            Assert.That(choice, Is.EqualTo(SkillGesture.Right));
            Assert.That(drag.Move(1000, 40, out choice), Is.True);
            Assert.That(choice, Is.EqualTo(SkillGesture.Up));
            Assert.That(drag.Move(1040, 40, out choice), Is.True);
            Assert.That(choice, Is.EqualTo(SkillGesture.Right));
            Assert.That(drag.Move(1040, 0, out choice), Is.True);
            Assert.That(choice, Is.EqualTo(SkillGesture.Down));
            Assert.That(drag.Move(1000, 0, out choice), Is.True);
            Assert.That(choice, Is.EqualTo(SkillGesture.Left));
            Assert.That(drag.Move(0, 0, out choice), Is.True);
            Assert.That(choice, Is.EqualTo(SkillGesture.Tap));
        }

        [Test]
        public void GuardDrag_SmallMotionIsResponsive_ButRestAndDiagonalJitterDoNotReenter()
        {
            var drag = new GuardDragState(); drag.Begin(100, 100);
            Assert.That(drag.Move(107, 100, out _), Is.False);
            Assert.That(drag.Move(113, 100, out var choice), Is.True);
            Assert.That(choice, Is.EqualTo(SkillGesture.Right));
            for (int i = 0; i < 10; i++) Assert.That(drag.Move(113, 100, out choice), Is.False);
            Assert.That(GestureClassifier.GuardDirection(20, 21, SkillGesture.Right), Is.EqualTo(SkillGesture.Right));
            Assert.That(GestureClassifier.GuardDirection(20, 23, SkillGesture.Right), Is.EqualTo(SkillGesture.Up));
        }

        [Test]
        public void GuardDrag_CancelAndInvalidCoordinates_CannotIssueAnotherSelection()
        {
            var drag = new GuardDragState(); drag.Begin(0, 0);
            drag.Move(1000, 0, out _);
            Assert.That(drag.Move(float.NaN, 20, out var choice), Is.False);
            Assert.That(choice, Is.EqualTo(SkillGesture.Right));
            drag.End();
            Assert.That(drag.Move(0, 1000, out choice), Is.False);
            Assert.That(drag.Active, Is.False);
            Assert.That(drag.Begin(float.PositiveInfinity, 0), Is.False);
            Assert.That(drag.Active, Is.False);
            Assert.That(drag.Begin(200, 200), Is.True);
            Assert.That(drag.Selected, Is.EqualTo(SkillGesture.Tap));
        }

        [Test]
        public void BodyProfile_EvaluatedBonesMatchInspectorLengths()
        {
            var profile = new FighterProportions();
            var angles = new float[12]; var points = new Vector2[11];
            angles[(int)JointId.LeftHip] = 90; angles[(int)JointId.LeftKnee] = -40;
            MovePoseMath.Evaluate(angles, points, profile);
            Assert.That(Vector2.Distance(new Vector2(-.07f, 0), points[7]), Is.EqualTo(profile.Thigh).Within(.0001f));
            Assert.That(Vector2.Distance(points[7], points[8]), Is.EqualTo(profile.Shin).Within(.0001f));
            Assert.That(profile.Thigh, Is.GreaterThan(.51f));
        }

        [Test]
        public void Sweep_ThinLimbDetectsFastContactAndReturnsFirstEntry()
        {
            Assert.That(ContactGeometry.Sweep(new Vector2(-3, 0), new Vector2(3, 0),
                new Vector2(0, -1), new Vector2(0, 1), .25f, out var t), Is.True);
            Assert.That(t, Is.EqualTo(2.75f / 6f).Within(.0001f));
            Assert.That(ContactGeometry.Sweep(new Vector2(-3, 2), new Vector2(3, 2),
                new Vector2(0, -1), new Vector2(0, 1), .25f, out _), Is.False);
            Assert.That(ContactGeometry.Sweep(Vector2.zero, Vector2.zero, Vector2.zero, Vector2.up, .1f, out t), Is.True);
            Assert.That(t, Is.Zero);
        }
    }
}
