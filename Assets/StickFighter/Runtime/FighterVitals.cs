using System;

namespace StickFighter
{
    public static class FighterVitals
    {
        public const int MaxHealth = 500;

        public static float HealthFraction(int health) => Math.Max(0f, Math.Min(1f, health / (float)MaxHealth));
    }
}
