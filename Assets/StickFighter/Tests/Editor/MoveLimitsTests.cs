using System.Collections.Generic;
using NUnit.Framework;

namespace StickFighter.Tests
{
    public sealed class MoveLimitsTests
    {
        [Test]
        public void Validate_TwentyFramesAcceptedButTwentyOneRejected()
        {
            var move = Frames(20);
            Assert.That(MoveValidator.Validate(move), Is.Null);
            move = Frames(21);
            Assert.That(MoveValidator.Validate(move), Is.Not.Null);
            Assert.That(MoveValidator.Validate(move, allowLegacyFrames: true), Is.Null);
        }

        [Test]
        public void Validate_CountsUnionOfJointTimesNotJustEachTrack()
        {
            var move = Frames(20);
            move.tracks[0].keys[1].time += .001f;
            Assert.That(move.tracks[0].keys.Count, Is.EqualTo(20));
            Assert.That(MoveValidator.Validate(move), Does.Contain("20 frames"));
        }

        [Test]
        public void GuardTemplate_IsIndependentKindAndValidMove()
        {
            var guard = MoveFactory.Guard();
            Assert.That(guard.kind, Is.EqualTo(MoveKind.Guard));
            Assert.That(MoveValidator.Validate(guard), Is.Null);
            Assert.That(MoveFactory.IsUnmodifiedTemplate(guard), Is.True);
        }

        internal static MoveDefinition Frames(int count)
        {
            var move = MoveFactory.Guard();
            foreach (var track in move.tracks)
            {
                track.keys = new List<PoseKey>();
                for (int i = 0; i < count; i++) track.keys.Add(new PoseKey { time = move.duration * i / (count - 1) });
            }
            return move;
        }
    }
}
