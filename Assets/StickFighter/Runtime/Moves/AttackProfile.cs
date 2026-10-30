namespace StickFighter
{
    public sealed class AttackProfile
    {
        public readonly int Damage;
        public readonly float ActiveStart;
        public readonly float ActiveEnd;
        public readonly float Recovery;
        public readonly float MaxRange;
        public readonly float MaxImpulse;
        public readonly float MaxTorque;

        private static readonly AttackProfile Punch = new AttackProfile(12, 0.25f, 0.58f, 0.18f, 1.8f, 3f, 30f);
        private static readonly AttackProfile Kick = new AttackProfile(18, 0.25f, 0.62f, 0.3f, 2.2f, 4.5f, 40f);

        private AttackProfile(int damage, float activeStart, float activeEnd, float recovery, float maxRange, float maxImpulse, float maxTorque)
        {
            Damage = damage;
            ActiveStart = activeStart;
            ActiveEnd = activeEnd;
            Recovery = recovery;
            MaxRange = maxRange;
            MaxImpulse = maxImpulse;
            MaxTorque = maxTorque;
        }

        public static AttackProfile For(MoveKind kind)
        {
            switch (kind)
            {
                case MoveKind.Punch: return Punch;
                case MoveKind.Kick: return Kick;
                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
