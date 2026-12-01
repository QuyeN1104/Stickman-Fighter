using NUnit.Framework;

namespace StickFighter.Tests
{
    public sealed class MoveRuntimeTests
    {
        [Test]
        public void NativeTemplateDetection_IgnoresNamesButHonorsPoseAndTimingChanges()
        {
            var move = MoveFactory.Kick();
            Assert.That(move.duration, Is.EqualTo(MoveValidator.MaxDuration));
            move.name = "My kick";
            Assert.That(MoveFactory.IsUnmodifiedTemplate(move), Is.True);
            var edited = MoveFactory.Clone(move);
            edited.tracks[0].keys[1].angle += 1f;
            Assert.That(MoveFactory.IsUnmodifiedTemplate(edited), Is.False);
            edited = MoveFactory.Clone(move);
            edited.duration = .4f;
            foreach (var track in edited.tracks)
                foreach (var key in track.keys) key.time *= .8f;
            Assert.That(MoveValidator.Validate(edited), Is.Null);
            Assert.That(MoveFactory.IsUnmodifiedTemplate(edited), Is.False);
            Assert.That(MoveFactory.IsUnmodifiedTemplate(null), Is.False);
        }

        [Test]
        public void Templates_HaveFiveSynchronizedPosesAndValidLimits()
        {
            foreach (var move in new[] { MoveFactory.Punch(), MoveFactory.Kick(), MoveFactory.Guard() })
            {
                Assert.That(MoveValidator.Validate(move), Is.Null);
                Assert.That(move.tracks.Count, Is.EqualTo(12));
                foreach (var track in move.tracks)
                {
                    Assert.That(track.keys.Count, Is.EqualTo(5));
                    for (var i = 0; i < 5; i++) Assert.That(track.keys[i].time, Is.EqualTo(move.duration * i / 4f));
                }
            }
        }

        [TestCase(MoveKind.Punch, JointId.RightShoulder)]
        [TestCase(MoveKind.Kick, JointId.RightHip)]
        public void AttackPlayback_AdvancesStrikeJointsLinearlyWithoutChangingWindup(MoveKind kind, JointId joint)
        {
            var move = MoveFactory.CreateDefault(kind);
            var keys = move.tracks.Find(track => track.joint == joint).keys;
            keys[1].interpolation = PoseInterpolation.Hold;
            float expected = (keys[2].angle - keys[1].angle) * .25f;
            for (int i = 1; i <= 4; i++)
            {
                float time = keys[1].time + (keys[2].time - keys[1].time) * i / 4f;
                Assert.That(MoveEvaluator.SampleAttack(move, joint, time),
                    Is.EqualTo(keys[1].angle + expected * i).Within(.001f));
            }
            Assert.That(MoveEvaluator.SampleAttack(move, joint, .03f), Is.EqualTo(MoveEvaluator.Sample(move, joint, .03f)));
        }

        [Test]
        public void Validate_RejectsSkillsOverHalfASecond()
        {
            var move = MoveFactory.Guard();
            move.duration = .5001f;
            Assert.That(MoveValidator.Validate(move), Does.Contain("0.5 seconds"));
        }

        [TestCase(PoseInterpolation.Hold, -160f)]
        [TestCase(PoseInterpolation.Linear, 0f)]
        [TestCase(PoseInterpolation.Smooth, 0f)]
        public void Evaluate_BetweenAngles_DoesNotWrapAcross180(PoseInterpolation interpolation, float expected)
        {
            var move = MoveFactory.Punch();
            var track = move.tracks.Find(item => item.joint == JointId.RightShoulder);
            track.keys.Clear();
            track.keys.Add(new PoseKey { time = 0f, angle = -160f, interpolation = interpolation });
            track.keys.Add(new PoseKey { time = move.duration, angle = 160f });
            Assert.That(MoveEvaluator.Sample(move, track.joint, move.duration / 2f), Is.EqualTo(expected).Within(0.0001f));
            Assert.That(MoveEvaluator.Sample(move, track.joint, move.duration), Is.EqualTo(160f));
            Assert.That(MoveEvaluator.Sample(move, track.joint, -1f), Is.EqualTo(-160f));
            Assert.That(MoveEvaluator.Sample(move, track.joint, 10f), Is.EqualTo(160f));
        }

        [Test]
        public void Evaluate_MissingTrack_ReturnsFallback()
        {
            var move = MoveFactory.Punch();
            move.tracks.RemoveAll(track => track.joint == JointId.Neck);
            Assert.That(MoveEvaluator.Sample(move, JointId.Neck, 0.1f, 12f), Is.EqualTo(12f));
        }

        [Test]
        public void Clone_EditingDraft_DoesNotChangeExecutionSnapshot()
        {
            var draft = MoveFactory.Punch();
            var snapshot = MoveFactory.Clone(draft);
            draft.tracks[0].keys[0].angle = 20f;
            draft.name = "Edited";
            Assert.That(snapshot.tracks[0].keys[0].angle, Is.Zero);
            Assert.That(snapshot.name, Is.EqualTo("Power Punch"));
        }

        [Test]
        public void Validate_RejectsDuplicateTimeOutOfRangeAndNonFiniteAngles()
        {
            var move = MoveFactory.Punch();
            var key = move.tracks[0].keys[1];
            var originalTime = key.time;
            key.time = 0f;
            Assert.That(MoveValidator.Validate(move), Is.Not.Null);
            key.time = originalTime;
            foreach (var angle in new[] { 36f, float.NaN, float.PositiveInfinity })
            {
                key.angle = angle;
                Assert.That(MoveValidator.Validate(move), Is.Not.Null);
            }
            key.angle = 0f;
            Assert.That(MoveValidator.Validate(move), Is.Null);
        }

        [Test]
        public void Validate_RejectsMissingOpeningPoseDuplicateTracksAndUnsafeIds()
        {
            var move = MoveFactory.Kick();
            move.tracks[0].keys[0].time = 0.01f;
            Assert.That(MoveValidator.Validate(move), Is.Not.Null);
            move.tracks[0].keys[0].time = 0f;
            move.tracks.Add(move.tracks[0]);
            Assert.That(MoveValidator.Validate(move), Is.Not.Null);
            Assert.That(MoveValidator.IsValidId("../../loadout"), Is.False);
            Assert.That(MoveValidator.IsValidId("ABCDEF0123456789ABCDEF0123456789"), Is.False);
        }

        [Test]
        public void AttackProfiles_KeepDamageIndependentOfAuthoredPose()
        {
            var move = MoveFactory.Punch();
            var damage = AttackProfile.For(move.kind).Damage;
            move.duration = 2f;
            move.tracks[2].keys[2].angle = 150f;
            Assert.That(AttackProfile.For(move.kind).Damage, Is.EqualTo(damage));
            Assert.That(AttackProfile.For(move.kind).ActiveStart, Is.LessThan(AttackProfile.For(move.kind).ActiveEnd));
        }
    }
}
