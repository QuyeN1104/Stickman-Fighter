using NUnit.Framework;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class MovePoseMathTests
    {
        [Test]
        public void HighKick_RaisesFootNearHeadWithoutReverseKnee()
        {
            var angles = new float[12];
            MovePoseMath.SolveTwoBone(Vector2.zero, new Vector2(0.46f, 1.19f),
                new Vector2(0.15f, -0.65f), new Vector2(0.05f, -0.65f),
                0f, JointId.RightHip, JointId.RightKnee, angles);
            var points = new Vector2[11];
            MovePoseMath.Evaluate(angles, points);
            Assert.That(angles[(int)JointId.RightKnee], Is.InRange(-150f, 0f));
            Assert.That(points[0].y - points[10].y, Is.LessThan(0.5f));
            Assert.That(Vector2.Distance(points[10], new Vector2(0.46f, 1.19f)), Is.LessThan(0.01f));
        }

        [Test]
        public void Validate_ReverseKneeIsRejectedButHighHipIsAllowed()
        {
            var move = MoveFactory.Kick();
            move.tracks.Find(track => track.joint == JointId.RightHip).keys[2].angle = 160f;
            Assert.That(MoveValidator.Validate(move), Is.Null);
            move.tracks.Find(track => track.joint == JointId.RightKnee).keys[2].angle = 1f;
            Assert.That(MoveValidator.Validate(move), Is.Not.Null);
        }

        [Test]
        public void Evaluate_RotatedArm_PreservesBothBoneLengths()
        {
            var angles = new float[12];
            angles[(int)JointId.Spine] = 20;
            angles[(int)JointId.RightShoulder] = 80;
            angles[(int)JointId.RightElbow] = -35;
            var points = new Vector2[11];
            MovePoseMath.Evaluate(angles, points);
            Assert.That(Vector2.Distance(points[1], points[4]), Is.EqualTo(new Vector2(.22f, -.55f).magnitude).Within(.0001f));
            Assert.That(Vector2.Distance(points[4], points[5]), Is.EqualTo(new Vector2(.12f, -.5f).magnitude).Within(.0001f));
        }

        [Test]
        public void SolveTwoBone_UnreachableTarget_StaysFiniteAndWithinLimits()
        {
            var angles = new float[12];
            MovePoseMath.SolveTwoBone(Vector2.zero, new Vector2(100, 100), new Vector2(.15f, -.65f), new Vector2(.05f, -.65f),
                0, JointId.RightHip, JointId.RightKnee, angles);
            Vector2 hip = JointLimits.Get(JointId.RightHip), knee = JointLimits.Get(JointId.RightKnee);
            Assert.That(angles[(int)JointId.RightHip], Is.InRange(hip.x, hip.y));
            Assert.That(angles[(int)JointId.RightKnee], Is.InRange(knee.x, knee.y));
            var points = new Vector2[11];
            MovePoseMath.Evaluate(angles, points);
            Assert.That(points[10].magnitude, Is.LessThanOrEqualTo(new Vector2(.15f, -.65f).magnitude + new Vector2(.05f, -.65f).magnitude + .0001f));
        }

        [Test]
        public void SolveTwoBone_ReachableWristTarget_PlacesEndpointAtTarget()
        {
            var angles = new float[12];
            Vector2 target = new Vector2(.7f, .9f);
            MovePoseMath.SolveTwoBone(new Vector2(0, 1.1f), target, new Vector2(.22f, -.55f), new Vector2(.12f, -.5f),
                0, JointId.RightShoulder, JointId.RightElbow, angles);
            var points = new Vector2[11];
            MovePoseMath.Evaluate(angles, points);
            Assert.That(Vector2.Distance(points[5], target), Is.LessThan(.001f));
        }

        [Test]
        public void Evaluate_PositiveRightHipRotation_KicksTowardRight()
        {
            var angles = new float[12];
            angles[(int)JointId.RightHip] = 90;
            var points = new Vector2[11];
            MovePoseMath.Evaluate(angles, points);
            Assert.That(points[10].x, Is.GreaterThan(1.2f));
        }
    }
}
