using UnityEngine;

namespace StickFighter
{
    public static class MoveEvaluator
    {
        // The caller validates a snapshot once before playback, rather than on every joint sample.
        public static float Sample(MoveDefinition move, JointId joint, float time, float fallback = 0f)
        {
            if (move == null || move.tracks == null || float.IsNaN(time)) return fallback;
            foreach (var track in move.tracks)
            {
                if (track == null || track.joint != joint || track.keys == null || track.keys.Count == 0) continue;
                var first = track.keys[0];
                if (time <= first.time) return first.angle;
                for (var i = 1; i < track.keys.Count; i++)
                {
                    var next = track.keys[i];
                    var previous = track.keys[i - 1];
                    if (time >= next.time) continue;
                    if (previous.interpolation == PoseInterpolation.Hold) return previous.angle;
                    var t = Mathf.InverseLerp(previous.time, next.time, time);
                    if (previous.interpolation == PoseInterpolation.Smooth) t = t * t * (3f - 2f * t);
                    return Mathf.Lerp(previous.angle, next.angle, t);
                }
                return track.keys[track.keys.Count - 1].angle;
            }
            return fallback;
        }
    }
}
