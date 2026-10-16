using System;
using UnityEngine;

namespace StickCombat
{
    public enum FighterState { Normal, UsingSkill, Staggered, Downed, GettingUp, KO }
    public enum SkillKind { Jab, Heavy, LowKick, Guard }
    public enum DummyMode { Stand, Guard, Jab, Sparring }
    public enum CurveMode { Hold, Linear, Smooth }

    [Serializable]
    public struct AngleKey
    {
        public float time;
        public float angle;
        public CurveMode curve;
        public AngleKey(float t, float a, CurveMode c = CurveMode.Smooth) { time = t; angle = a; curve = c; }
    }

    [Serializable]
    public sealed class JointTrack
    {
        public int part;
        public AngleKey[] keys;
        public float Evaluate(float time)
        {
            if (time <= keys[0].time) return keys[0].angle;
            for (int i = 1; i < keys.Length; i++)
            {
                if (time > keys[i].time) continue;
                if (time == keys[i].time) return keys[i].angle;
                float u = Mathf.InverseLerp(keys[i - 1].time, keys[i].time, time);
                if (keys[i - 1].curve == CurveMode.Hold) u = 0;
                else if (keys[i - 1].curve == CurveMode.Smooth) u = u * u * (3 - 2 * u);
                return Mathf.Lerp(keys[i - 1].angle, keys[i].angle, u);
            }
            return keys[keys.Length - 1].angle;
        }
    }

    [CreateAssetMenu(menuName = "Stick Combat/Skill")]
    public sealed class CombatSkill : ScriptableObject
    {
        public SkillKind kind;
        public float duration = 0.42f;
        public float activeStart = 0.11f;
        public float activeEnd = 0.22f;
        public float cancelStart = 0.30f;
        public int attackingPart = 6;
        [Range(0, 1)] public float movement = 0.5f;
        public JointTrack[] tracks;

        public bool Validate(out string error)
        {
            error = null;
            if (!Finite(duration) || duration < 0.15f || duration > 3) error = "Invalid duration";
            else if (!Finite(activeStart) || !Finite(activeEnd) || activeStart < 0 || activeEnd <= activeStart || activeEnd > duration) error = "Invalid active interval";
            else if (!Finite(cancelStart) || cancelStart < 0 || cancelStart > duration) error = "Invalid cancel time";
            else if (!Finite(movement) || movement < 0 || movement > 1) error = "Invalid movement";
            else if (attackingPart < 0 || attackingPart > 10 || attackingPart == 2) error = "Invalid attacking part";
            else if (tracks == null || tracks.Length == 0 || tracks.Length > 10) error = "Missing or excessive tracks";
            if (error != null) return false;
            var seen = new bool[11];
            foreach (var track in tracks)
            {
                if (track == null || track.part < 0 || track.part > 10 || track.part == 2 || seen[track.part] || track.keys == null || track.keys.Length < 2 || track.keys.Length > 64)
                { error = "Invalid or duplicate joint track"; return false; }
                seen[track.part] = true;
                float previous = -1;
                foreach (var key in track.keys)
                {
                    if (!Finite(key.time) || !Finite(key.angle) || key.time <= previous || key.time < 0 || key.time > duration || Mathf.Abs(key.angle) > 160 || !Enum.IsDefined(typeof(CurveMode), key.curve))
                    { error = "Invalid joint key"; return false; }
                    previous = key.time;
                }
            }
            return true;
        }
        private static bool Finite(float x) { return !float.IsNaN(x) && !float.IsInfinity(x); }
    }

    public static class CombatRules
    {
        public static float Energy(float mass, float closingSpeed) { return 0.5f * mass * closingSpeed * closingSpeed; }
        public static float BaseDamage(float energy, CombatTuning tuning) { return tuning.damageScale * Mathf.Pow(Mathf.Max(0, energy), tuning.damageExponent); }
        public static float Zone(int part) { return part == 0 ? 1.35f : part <= 2 ? 1 : part <= 6 ? 0.65f : 0.75f; }
        public static float Effort(float torque, float speedDeg, float dt, CombatTuning tuning)
        { return (tuning.workCost * Mathf.Abs(torque * speedDeg * Mathf.Deg2Rad) + tuning.holdCost * Mathf.Abs(torque)) * dt; }
        public static bool Active(float time, float start, float end) { return time >= start && time < end; }
        public static int Gesture(Vector2 delta, float threshold)
        {
            if (delta.magnitude < threshold) return 0;
            if (Mathf.Abs(delta.y) >= Mathf.Abs(delta.x)) return delta.y >= 0 ? 1 : 3;
            return delta.x >= 0 ? 2 : 4;
        }
    }
}
