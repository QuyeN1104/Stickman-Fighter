using System;
using UnityEngine;

namespace StickFighter
{
    public static class ImpactMotion
    {
        public const float KnockoutBraking = 8f;
        public const float MaximumLiftSpeed = .55f;
        public const float MaximumKnockoutSpeed = 4.8f;
        public static Vector2 Direction(Vector2 strikeTravel, Vector2 separation)
        {
            if (!Finite(strikeTravel.x) || !Finite(strikeTravel.y)) strikeTravel = Vector2.zero;
            float side = separation.x < 0f ? -1f : 1f;
            float forward = Math.Max(.01f, Math.Abs(strikeTravel.x));
            // A returning limb cannot pull an opponent back through the attacker.
            float rise = strikeTravel.x * side >= 0f ? strikeTravel.y / forward : 0f;
            rise = Math.Max(-.12f, Math.Min(.12f, rise));
            return new Vector2(side, rise);
        }
        public static Vector2 Velocity(int damage, float impulse, float mass, Vector2 direction, bool knockout)
        {
            if (!Finite(direction.x) || !Finite(direction.y) || Math.Abs(direction.x) < .001f) return Vector2.zero;
            float speed = CombatImpact.Evaluate(damage, impulse, mass).Speed;
            if (knockout) speed = Math.Min(MaximumKnockoutSpeed, speed * 1.05f);
            else speed = Math.Min(5.5f, speed);
            float lift = knockout ? Math.Min(MaximumLiftSpeed, Math.Max(0f, direction.y) * speed)
                : 0f;
            return new Vector2(direction.x < 0f ? -speed : speed, lift);
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    public enum RoundOutcome { Ongoing, PlayerWon, OpponentWon, Draw }
    public static class RoundResults
    {
        public static RoundOutcome Evaluate(int playerHealth, int opponentHealth)
        {
            if (playerHealth <= 0 && opponentHealth <= 0) return RoundOutcome.Draw;
            if (playerHealth <= 0) return RoundOutcome.OpponentWon;
            return opponentHealth <= 0 ? RoundOutcome.PlayerWon : RoundOutcome.Ongoing;
        }
    }
}
