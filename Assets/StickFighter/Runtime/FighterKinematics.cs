using System;

namespace StickFighter
{
    public static class FighterKinematics
    {
        public const float HipLimit = 180f;
        public const float AttackCarryDuration = .18f;

        public static float AttackCarryTarget(float normalTarget, float entrySpeed, float remaining)
        {
            float carry = Math.Max(0f, Math.Min(1f, remaining / AttackCarryDuration));
            return normalTarget + (entrySpeed - normalTarget) * carry;
        }
        public const float MinimumKneeBend = 12f;
        public const float MaximumKneeBend = 150f;

        // Zero velocity and acceleration at both ends of a planted-foot transition.
        public static float StepBlend(float phase)
        {
            float t = Math.Max(0f, Math.Min(1f, phase));
            return t * t * t * (t * (6f * t - 15f) + 10f);
        }

        public static float PredictTravel(float speed, float targetSpeed, float acceleration, float duration)
        {
            if (duration <= 0f || acceleration <= 0f) return 0f;
            float ramp = Math.Min(duration, Math.Abs(targetSpeed - speed) / acceleration);
            float reached = speed + Math.Sign(targetSpeed - speed) * acceleration * ramp;
            return (speed + reached) * 0.5f * ramp + targetSpeed * (duration - ramp);
        }

        public static float LegReach(float upperLength, float lowerLength)
        {
            return (float)Math.Sqrt(upperLength * upperLength + lowerLength * lowerLength
                + 2f * upperLength * lowerLength * Math.Cos(MinimumKneeBend * Math.PI / 180.0));
        }
    }
}
