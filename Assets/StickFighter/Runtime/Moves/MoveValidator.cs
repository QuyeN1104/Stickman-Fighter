using System;
using System.Collections.Generic;

namespace StickFighter
{
    public static class MoveValidator
    {
        public const int MaxJsonBytes = 131072;
        public const int MaxMoves = 50;
        public const int MaxFrames = 20;
        public const int LegacyKeysPerTrack = 64;
        public const int MaxKeysPerTrack = MaxFrames;
        public const float MinDuration = .2f;
        public const float MaxDuration = .5f;

        public static string Validate(MoveDefinition move, bool allowLegacyKnees = false, bool allowLegacyFrames = false,
            bool allowLegacyDuration = false)
        {
            if (move == null) return "The move is missing.";
            if (move.schemaVersion != 1 || move.rigId != "fighter-v1") return "This move uses an unsupported format or fighter rig.";
            if (!IsValidId(move.id)) return "The move ID must be a 32-character hexadecimal GUID.";
            if (string.IsNullOrWhiteSpace(move.name) || move.name.Length > 32 || HasControlCharacter(move.name)) return "Use a move name of 1–32 printable characters.";
            if (!Enum.IsDefined(typeof(MoveKind), move.kind)) return "The attack type is unsupported.";
            if (!Finite(move.duration) || move.duration < MinDuration || move.duration > (allowLegacyDuration ? 2f : MaxDuration))
                return allowLegacyDuration ? "Legacy move duration is outside 0.2–2 seconds."
                    : "Move duration must be between 0.2 and 0.5 seconds.";
            if (move.tracks == null || move.tracks.Count == 0 || move.tracks.Count > 12) return "A move needs 1–12 joint tracks.";
            var joints = new HashSet<JointId>();
            var frames = new HashSet<float> { 0f, move.duration };
            foreach (var track in move.tracks)
            {
                if (track == null || !Enum.IsDefined(typeof(JointId), track.joint) || !joints.Add(track.joint)) return "Joint tracks must be valid and unique.";
                if (track.keys == null || track.keys.Count == 0 || track.keys.Count > (allowLegacyFrames ? LegacyKeysPerTrack : MaxKeysPerTrack)) return "Each joint track needs 1–20 keys.";
                var limits = JointLimits.Get(track.joint);
                if (allowLegacyKnees && (track.joint == JointId.LeftKnee || track.joint == JointId.RightKnee))
                    limits.y = 135f;
                var previousTime = -1f;
                foreach (var key in track.keys)
                {
                    if (key == null || !Finite(key.time) || !Finite(key.angle)) return "Pose values must be finite numbers.";
                    if (key.time < 0f || key.time > move.duration || key.time <= previousTime) return "Pose times must be unique, increasing and within the move duration.";
                    if (key.angle < limits.x || key.angle > limits.y) return "A pose exceeds the fighter's joint limits.";
                    if (!Enum.IsDefined(typeof(PoseInterpolation), key.interpolation)) return "Pose interpolation is unsupported.";
                    frames.Add(key.time);
                    previousTime = key.time;
                }
                if (track.keys[0].time != 0f) return "Each track needs an opening pose at time zero.";
            }
            if (!allowLegacyFrames && frames.Count > MaxFrames) return "A move may contain at most 20 frames across all joints.";
            return null;
        }

        public static int FrameCount(MoveDefinition move)
        {
            if (move == null || move.tracks == null) return 0;
            var times = new HashSet<float> { 0f, move.duration };
            foreach (var track in move.tracks)
                if (track != null && track.keys != null) foreach (var key in track.keys) if (key != null) times.Add(key.time);
            return times.Count;
        }

        public static bool IsValidId(string id)
        {
            return id != null && id.Length == 32 && Guid.TryParseExact(id, "N", out var guid) && guid.ToString("N") == id;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool HasControlCharacter(string value)
        {
            foreach (var character in value)
                if (char.IsControl(character)) return true;
            return false;
        }
    }
}
