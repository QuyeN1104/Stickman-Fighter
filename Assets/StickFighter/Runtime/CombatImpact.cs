using System;

namespace StickFighter
{
    public readonly struct CombatImpact
    {
        public const float Braking = 16f;
        public readonly float Speed;
        public readonly float Duration;
        public readonly float Strength;

        private CombatImpact(float speed)
        {
            Speed = speed;
            Duration = speed / Braking + 0.12f;
            Strength = Math.Min(1f, speed / 5.5f);
        }

        public static CombatImpact Evaluate(int damage, float impulse, float mass)
        {
            if (damage < 0 || !Finite(impulse) || !Finite(mass) || impulse < 0f || mass <= 0f
                || damage == 0 && impulse == 0f) return default;
            float speed = Math.Min(7f, impulse / Math.Max(0.1f, mass) + Math.Min(100, damage) * 0.035f);
            return new CombatImpact(speed);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
