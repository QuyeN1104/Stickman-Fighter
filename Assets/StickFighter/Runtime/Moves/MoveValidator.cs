using System;
using System.Collections.Generic;

namespace StickFighter
{
    public static class MoveValidator
    {
        public const int MaxJsonBytes = 131072;
        public const int MaxMoves = 128;
        public const int MaxKeysPerTrack = 64;

        public static string Validate(MoveDefinition move)
        {
            if (move == null) return "The move is missing.";
            if (move.schemaVersion != 1 || move.rigId != "fighter-v1") return "This move uses an unsupported format or fighter rig.";
            if (!IsValidId(move.id)) return "The move ID must be a 32-character hexadecimal GUID.";
            if (string.IsNullOrWhiteSpace(move.name) || move.name.Length > 32 || HasControlCharacter(move.name)) return "Use a move name of 1–32 printable characters.";
            if (!Enum.IsDefined(typeof(MoveKind), move.kind)) return "The attack type is unsupported.";
            if (!Finite(move.duration) || move.duration < 0.2f || move.duration > 2f) return "Move duration must be between 0.2 and 2 seconds.";
            if (move.tracks == null || move.tracks.Count == 0 || move.tracks.Count > 12) return "A move needs 1–12 joint tracks.";
            var joints = new HashSet<JointId>();
            foreach (var track in move.tracks)
            {
                if (track == null || !Enum.IsDefined(typeof(JointId), track.joint) || !joints.Add(track.joint)) return "Joint tracks must be valid and unique.";
                if (track.keys == null || track.keys.Count == 0 || track.keys.Count > MaxKeysPerTrack) return "Each joint track needs 1–64 keys.";
                var limits = JointLimits.Get(track.joint);
                var previousTime = -1f;
                foreach (var key in track.keys)
                {
                    if (key == null || !Finite(key.time) || !Finite(key.angle)) return "Pose values must be finite numbers.";
                    if (key.time < 0f || key.time > move.duration || key.time <= previousTime) return "Pose times must be unique, increasing and within the move duration.";
                    if (key.angle < limits.x || key.angle > limits.y) return "A pose exceeds the fighter's joint limits.";
                    if (!Enum.IsDefined(typeof(PoseInterpolation), key.interpolation)) return "Pose interpolation is unsupported.";
                    previousTime = key.time;
                }
                if (track.keys[0].time != 0f) return "Each track needs an opening pose at time zero.";
            }
            return null;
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
