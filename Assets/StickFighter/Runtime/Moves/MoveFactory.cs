using System;
using UnityEngine;

namespace StickFighter
{
    public static class MoveFactory
    {
        public static MoveDefinition CreateDefault(MoveKind kind)
        {
            switch (kind)
            {
                case MoveKind.Punch: return Punch();
                case MoveKind.Kick: return Kick();
                case MoveKind.Guard: return Guard();
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static MoveDefinition Punch()
        {
            var move = Create("Power Punch", MoveKind.Punch, MoveValidator.MaxDuration);
            Set(move, JointId.Spine, -6f, 8f, -14f, -10f, -6f);
            Set(move, JointId.Neck, 5f, -6f, 12f, 8f, 5f);
            Set(move, JointId.LeftShoulder, 25f, 45f, 22f, 24f, 25f);
            Set(move, JointId.LeftElbow, 95f, 85f, 112f, 102f, 95f);
            Set(move, JointId.RightShoulder, 42f, -28f, 102f, 70f, 42f);
            Set(move, JointId.RightElbow, 88f, 105f, 4f, 48f, 88f);
            Set(move, JointId.LeftHip, -16f, -22f, -26f, -20f, -16f);
            Set(move, JointId.LeftKnee, -18f, -24f, -12f, -16f, -18f);
            Set(move, JointId.LeftAnkle, 8f, 10f, 12f, 10f, 8f);
            Set(move, JointId.RightHip, 18f, 20f, 28f, 22f, 18f);
            Set(move, JointId.RightKnee, -24f, -22f, -34f, -28f, -24f);
            Set(move, JointId.RightAnkle, 6f, 6f, 8f, 6f, 6f);
            return move;
        }

        public static MoveDefinition Kick()
        {
            var move = Create("Rocket Kick", MoveKind.Kick, MoveValidator.MaxDuration);
            Set(move, JointId.Spine, -6f, 8f, 18f, 8f, -6f);
            Set(move, JointId.Neck, 5f, -5f, -14f, -6f, 5f);
            Set(move, JointId.LeftShoulder, 25f, 18f, 10f, 20f, 25f);
            Set(move, JointId.LeftElbow, 95f, 105f, 112f, 102f, 95f);
            Set(move, JointId.RightShoulder, 42f, 35f, -22f, 22f, 42f);
            Set(move, JointId.RightElbow, 88f, 95f, 95f, 92f, 88f);
            Set(move, JointId.LeftHip, -16f, -10f, -14f, -12f, -16f);
            Set(move, JointId.LeftKnee, -18f, -18f, -14f, -16f, -18f);
            Set(move, JointId.LeftAnkle, 8f, 6f, 8f, 6f, 8f);
            Set(move, JointId.RightHip, 18f, 95f, 112f, 68f, 18f);
            Set(move, JointId.RightKnee, -24f, -115f, -6f, -85f, -24f);
            Set(move, JointId.RightAnkle, 6f, -10f, -18f, -8f, 6f);
            return move;
        }

        public static MoveDefinition Guard()
        {
            var move = Create("Compact Guard", MoveKind.Guard, MoveValidator.MaxDuration);
            Set(move, JointId.Spine, -6f, -9f, -12f, -12f, -12f);
            Set(move, JointId.Neck, 5f, 10f, 14f, 14f, 14f);
            Set(move, JointId.LeftShoulder, 25f, 34f, 38f, 38f, 38f);
            Set(move, JointId.LeftElbow, 95f, 110f, 122f, 122f, 122f);
            Set(move, JointId.RightShoulder, 42f, 48f, 54f, 54f, 54f);
            Set(move, JointId.RightElbow, 88f, 115f, 118f, 118f, 118f);
            Set(move, JointId.LeftHip, -16f, -20f, -22f, -22f, -22f);
            Set(move, JointId.LeftKnee, -18f, -24f, -28f, -28f, -28f);
            Set(move, JointId.LeftAnkle, 8f, 9f, 10f, 10f, 10f);
            Set(move, JointId.RightHip, 18f, 22f, 26f, 26f, 26f);
            Set(move, JointId.RightKnee, -24f, -30f, -34f, -34f, -34f);
            Set(move, JointId.RightAnkle, 6f, 8f, 10f, 10f, 10f);
            return move;
        }

        public static MoveDefinition Guard(SkillGesture direction)
        {
            if (direction == SkillGesture.Tap) return Guard();
            if (!Enum.IsDefined(typeof(SkillGesture), direction)) throw new ArgumentOutOfRangeException(nameof(direction));
            var move = Create(direction + " Guard", MoveKind.Guard, .35f);
            float shoulder = direction == SkillGesture.Up ? 135f : direction == SkillGesture.Right ? 80f : direction == SkillGesture.Left ? -75f : 35f;
            float elbow = direction == SkillGesture.Up ? 40f : direction == SkillGesture.Right ? 15f : direction == SkillGesture.Left ? -25f : 45f;
            foreach (var track in move.tracks)
            {
                float angle = track.joint == JointId.LeftShoulder ? shoulder - 5f : track.joint == JointId.RightShoulder ? shoulder + 5f
                    : track.joint == JointId.LeftElbow ? elbow + 5f : track.joint == JointId.RightElbow ? elbow - 5f
                    : track.joint == JointId.LeftKnee || track.joint == JointId.RightKnee ? -24f : 0f;
                foreach (var key in track.keys) key.angle = angle;
            }
            return move;
        }

        public static MoveDefinition Clone(MoveDefinition move)
        {
            if (move == null) throw new ArgumentNullException(nameof(move));
            return JsonUtility.FromJson<MoveDefinition>(JsonUtility.ToJson(move));
        }

        public static bool IsUnmodifiedTemplate(MoveDefinition move)
        {
            if (MoveValidator.Validate(move) != null) return false;
            var template = move.kind == MoveKind.Punch ? Punch() : move.kind == MoveKind.Kick ? Kick() : Guard();
            if (move.duration != template.duration || move.tracks.Count != template.tracks.Count) return false;
            foreach (var track in template.tracks)
            {
                var candidate = move.tracks.Find(item => item.joint == track.joint);
                if (candidate == null || candidate.keys.Count != track.keys.Count) return false;
                for (int i = 0; i < track.keys.Count; i++)
                    if (candidate.keys[i].time != track.keys[i].time || candidate.keys[i].angle != track.keys[i].angle
                        || candidate.keys[i].interpolation != track.keys[i].interpolation) return false;
            }
            return true;
        }

        private static MoveDefinition Create(string name, MoveKind kind, float duration)
        {
            var move = new MoveDefinition { id = Guid.NewGuid().ToString("N"), name = name, kind = kind, duration = duration };
            foreach (JointId joint in Enum.GetValues(typeof(JointId)))
            {
                var track = new JointTrack { joint = joint };
                for (var i = 0; i < 5; i++)
                    track.keys.Add(new PoseKey { time = duration * i / 4f });
                move.tracks.Add(track);
            }
            return move;
        }

        private static void Set(MoveDefinition move, JointId joint, params float[] angles)
        {
            foreach (var track in move.tracks)
                if (track.joint == joint)
                    for (var i = 0; i < angles.Length; i++) track.keys[i].angle = angles[i];
        }
    }
}
