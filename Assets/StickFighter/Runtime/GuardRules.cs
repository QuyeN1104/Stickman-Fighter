using System;
using UnityEngine;

namespace StickFighter
{
    public enum HurtRegion { Head, Body, Arms, Legs }

    [Serializable]
    public sealed class GuardSettings
    {
        [SerializeField, Range(0f, .9f)] private float bodyDamage = .30f;
        [SerializeField, Range(0f, .9f)] private float armDamage = .15f;
        [SerializeField, Range(0f, .9f)] private float legDamage = .40f;
        [SerializeField, Min(.1f)] private float staminaPerUnit = 1.34f;
        [SerializeField, Min(0f)] private float staminaRecovery = GuardRules.ReleasedRecoveryRate;
        [SerializeField, Min(0f)] private float heldStaminaRecovery = GuardRules.HeldRecoveryRate;
        [SerializeField, Min(0f)] private float recoveryComplexityScale;
        public float HeldRecovery => Math.Min(Recovery * .95f,
            Safe(heldStaminaRecovery, GuardRules.HeldRecoveryRate, 0f, 100f));
        public float StaminaPerUnit => 2f * Safe(staminaPerUnit, 1.34f, .1f, 100f);
        public float RecoveryComplexityScale => Safe(recoveryComplexityScale, 0f, 0f, 10f);
        public float Recovery => Safe(staminaRecovery, GuardRules.ReleasedRecoveryRate, 0f, 100f);
        public float Multiplier(HurtRegion region) => region == HurtRegion.Head ? 1f
            : region == HurtRegion.Arms ? Safe(armDamage, .15f, 0f, .9f)
            : region == HurtRegion.Legs ? Safe(legDamage, .4f, 0f, .9f) : Safe(bodyDamage, .3f, 0f, .9f);
        private static float Safe(float value, float fallback, float min, float max) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
    }

    public static class GuardRules
    {
        public const float MaxStamina = 200f;
        public const float ReleasedRecoverySeconds = 5f;
        public const float HeldRecoverySeconds = 7f;
        public const float ReleasedRecoveryRate = MaxStamina / ReleasedRecoverySeconds;
        public const float HeldRecoveryRate = MaxStamina / HeldRecoverySeconds;
        public static int Damage(int original, bool guarding, HurtRegion region, GuardSettings settings)
        {
            if (original <= 0) return 0;
            if (!guarding || region == HurtRegion.Head) return original;
            float multiplier = (settings ?? new GuardSettings()).Multiplier(region);
            return Math.Min(original - 1, Math.Max(0, (int)Math.Ceiling(original * multiplier)));
        }

        public static float Recover(float current, bool guarding, float seconds, GuardSettings settings, float complexity = 0f)
        {
            if (float.IsNaN(current) || float.IsInfinity(current)) current = 0f;
            current = Math.Max(0f, Math.Min(MaxStamina, current));
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f) return current;
            var profile = settings ?? new GuardSettings();
            return Math.Min(MaxStamina, current + seconds * (guarding ? HeldRecovery(complexity, profile) : profile.Recovery));
        }

        public static float HeldRecovery(float complexity, GuardSettings settings)
        {
            if (float.IsNaN(complexity) || float.IsInfinity(complexity)) return 0f;
            var profile = settings ?? new GuardSettings();
            return profile.HeldRecovery / (1f + Math.Max(0f, complexity) * profile.RecoveryComplexityScale);
        }

        // Intrinsic complexity includes reaching the authored stance from neutral and its full motion.
        // It never depends on the previous guard or on the frame rate at which the player holds it.
        public static float Complexity(MoveDefinition move, FighterProportions proportions) =>
            MovementLength(move, proportions, null);

        public static bool SameMotion(MoveDefinition a, MoveDefinition b)
        {
            if (a == null || b == null || a.kind != MoveKind.Guard || b.kind != MoveKind.Guard
                || a.duration != b.duration || a.tracks == null || b.tracks == null || a.tracks.Count != b.tracks.Count) return false;
            foreach (var track in a.tracks)
            {
                if (track == null || track.keys == null) return false;
                var other = b.tracks.Find(t => t != null && t.joint == track.joint);
                if (other == null || other.keys == null || track.keys.Count != other.keys.Count) return false;
                for (int i = 0; i < track.keys.Count; i++)
                    if (track.keys[i].time != other.keys[i].time || track.keys[i].angle != other.keys[i].angle
                        || track.keys[i].interpolation != other.keys[i].interpolation) return false;
            }
            return true;
        }

        public static float Cost(MoveDefinition move, FighterProportions proportions, float[] from, GuardSettings settings)
        {
            double cost = MovementLength(move, proportions, from) * (settings ?? new GuardSettings()).StaminaPerUnit;
            return double.IsNaN(cost) || double.IsInfinity(cost) ? float.PositiveInfinity : (float)cost;
        }

        private static float MovementLength(MoveDefinition move, FighterProportions proportions, float[] from)
        {
            if (move == null || move.kind != MoveKind.Guard || MoveValidator.Validate(move) != null) return float.PositiveInfinity;
            var angles = new float[12];
            var previous = new Vector2[11]; var current = new Vector2[11];
            MovePoseMath.Evaluate(from ?? angles, previous, proportions);
            double path = 0;
            int steps = Math.Max(1, (int)Math.Ceiling(move.duration * 90));
            for (int sample = 0; sample <= steps; sample++)
            {
                float time = move.duration * sample / steps;
                for (int joint = 0; joint < 12; joint++) angles[joint] = MoveEvaluator.Sample(move, (JointId)joint, time);
                MovePoseMath.Evaluate(angles, current, proportions);
                for (int point = 0; point < current.Length; point++) path += Vector2.Distance(previous[point], current[point]);
                var swap = previous; previous = current; current = swap;
            }
            return double.IsNaN(path) || double.IsInfinity(path) ? float.PositiveInfinity : (float)path;
        }
    }
}
