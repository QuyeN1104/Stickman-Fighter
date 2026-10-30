using System;
using UnityEngine;

namespace StickFighter
{
    public static class MoveFactory
    {
        public static MoveDefinition Punch()
        {
            var move = Create("Power Punch", MoveKind.Punch, 0.64f);
            Set(move, JointId.Spine, 0f, -8f, 12f, 8f, 0f);
            Set(move, JointId.RightShoulder, 0f, -25f, 85f, 55f, 0f);
            Set(move, JointId.RightElbow, 0f, -35f, 35f, 25f, 0f);
            return move;
        }

        public static MoveDefinition Kick()
        {
            var move = Create("Rocket Kick", MoveKind.Kick, 0.70f);
            Set(move, JointId.Spine, 0f, -10f, -18f, -8f, 0f);
            Set(move, JointId.RightHip, 0f, 35f, 90f, 55f, 0f);
            Set(move, JointId.RightKnee, 0f, -70f, -5f, -45f, 0f);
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
            var template = move.kind == MoveKind.Punch ? Punch() : Kick();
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
