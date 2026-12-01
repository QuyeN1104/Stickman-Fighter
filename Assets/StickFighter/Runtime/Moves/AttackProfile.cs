namespace StickFighter
{
    public sealed class AttackProfile
    {
        public readonly int Damage;
        public readonly float StaminaCost;
        public readonly float ActiveStart;
        public readonly float ActiveEnd;
        public readonly float Recovery;
        public readonly float MaxRange;
        public readonly float MaxImpulse;
        public readonly float MaxTorque;

        private static readonly AttackProfile Punch = new AttackProfile(12, 24f, 0.25f, 0.58f, 0.10f, 1.8f, 3f, 30f);
        private static readonly AttackProfile Kick = new AttackProfile(22, 36f, 0.25f, 0.62f, 0.16f, 2.2f, 4.5f, 40f);

        public static float PlaybackDuration(MoveDefinition move, bool authored) =>
            authored ? move.duration : move.duration * .75f;

        private AttackProfile(int damage, float staminaCost, float activeStart, float activeEnd, float recovery, float maxRange, float maxImpulse, float maxTorque)
        {
            Damage = damage;
            StaminaCost = staminaCost;
            ActiveStart = activeStart;
            ActiveEnd = activeEnd;
            Recovery = recovery;
            MaxRange = maxRange;
            MaxImpulse = maxImpulse;
            MaxTorque = maxTorque;
        }

        private static readonly AttackProfile Guard = new AttackProfile(0, 0f, 0f, 1f, .1f, 0f, 0f, 0f);

        public int DamageAt(HurtRegion region, float limbSpeed)
        {
            if (Damage == 0) return 0;
            if (float.IsNaN(limbSpeed) || float.IsInfinity(limbSpeed)) limbSpeed = 0f;
            float strength = .75f + .60f * System.Math.Max(0f, System.Math.Min(1f, limbSpeed / 15f));
            float regionScale;
            switch (region)
            {
                case HurtRegion.Head: regionScale = 1.45f; break;
                case HurtRegion.Arms: regionScale = .55f; break;
                case HurtRegion.Legs: regionScale = .75f; break;
                default: regionScale = 1f; break;
            }
            return System.Math.Max(1, (int)System.Math.Round(Damage * strength * regionScale,
                System.MidpointRounding.AwayFromZero));
        }

        public static AttackProfile For(MoveKind kind)
        {
            switch (kind)
            {
                case MoveKind.Punch: return Punch;
                case MoveKind.Kick: return Kick;
                case MoveKind.Guard: return Guard;
                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
