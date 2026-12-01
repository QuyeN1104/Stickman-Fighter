using System;

namespace StickFighter
{
    public enum ComputerOpponentState
    {
        Approach,
        Retreat,
        Recover,
        Guard
    }

    public enum ComputerOpponentIntent
    {
        Hold,
        Approach,
        Retreat,
        Guard,
        Punch,
        Kick
    }

    public sealed class ComputerOpponentBrain
    {
        public const float AttackDistance = 1.55f;
        public const float GuardDistance = 2.15f;
        public const float RecoveryDistance = 2.25f;
        public const float RetreatDistance = 2.35f;
        public const float ArenaSoftLimit = 6.2f;
        public const float DefenseReserve = 35f;
        public const float GuardChance = .55f;
        public static readonly float ResumeStamina = GuardRules.MaxStamina * .50f;
        public static readonly float MinimumGuardStamina = GuardRules.MaxStamina * .18f;

        private const float GuardMinimumSeconds = .38f;
        private const float GuardVariableSeconds = .18f;
        private const float GuardCooldownSeconds = 1.1f;
        private const float RejectedAttackDelay = .15f;

        private float stateTimer;
        private float attackCooldown;
        private float guardCooldown;

        public ComputerOpponentState State { get; private set; }

        public ComputerOpponentBrain()
        {
            Reset();
        }

        public void Reset()
        {
            State = ComputerOpponentState.Approach;
            stateTimer = 0f;
            attackCooldown = .35f;
            guardCooldown = 0f;
        }

        public ComputerOpponentIntent Step(float deltaTime, float signedDistance, float selfPosition,
            float stamina, bool selfAttacking, bool opponentAttacking, float roll)
        {
            deltaTime = SafeNonNegative(deltaTime);
            signedDistance = Safe(signedDistance);
            selfPosition = Safe(selfPosition);
            stamina = SafeNonNegative(stamina);
            roll = Clamp01(roll);
            attackCooldown = Math.Max(0f, attackCooldown - deltaTime);
            guardCooldown = Math.Max(0f, guardCooldown - deltaTime);

            if (selfAttacking) return ComputerOpponentIntent.Hold;
            stateTimer = Math.Max(0f, stateTimer - deltaTime);

            float distance = Math.Abs(signedDistance);
            bool threatened = opponentAttacking && distance <= GuardDistance;
            if (State != ComputerOpponentState.Retreat && State != ComputerOpponentState.Guard
                && threatened && guardCooldown <= 0f && stamina >= MinimumGuardStamina && roll < GuardChance)
            {
                State = ComputerOpponentState.Guard;
                stateTimer = GuardMinimumSeconds + GuardVariableSeconds * roll;
                guardCooldown = GuardCooldownSeconds;
            }

            switch (State)
            {
                case ComputerOpponentState.Guard:
                    if (stateTimer > 0f && stamina > 0f) return ComputerOpponentIntent.Guard;
                    State = stamina < ResumeStamina ? ComputerOpponentState.Recover : ComputerOpponentState.Approach;
                    return ComputerOpponentIntent.Hold;

                case ComputerOpponentState.Retreat:
                    if (stateTimer > 0f && distance < RetreatDistance && CanRetreat(signedDistance, selfPosition))
                        return ComputerOpponentIntent.Retreat;
                    State = stamina < ResumeStamina ? ComputerOpponentState.Recover : ComputerOpponentState.Approach;
                    return ComputerOpponentIntent.Hold;

                case ComputerOpponentState.Recover:
                    if (stamina >= ResumeStamina && attackCooldown <= 0f)
                    {
                        State = ComputerOpponentState.Approach;
                        return ComputerOpponentIntent.Hold;
                    }
                    return distance < RecoveryDistance && CanRetreat(signedDistance, selfPosition)
                        ? ComputerOpponentIntent.Retreat : ComputerOpponentIntent.Hold;

                default:
                    float punchCost = AttackProfile.For(MoveKind.Punch).StaminaCost;
                    float kickCost = AttackProfile.For(MoveKind.Kick).StaminaCost;
                    if (stamina < punchCost + DefenseReserve)
                    {
                        State = ComputerOpponentState.Recover;
                        return distance < RecoveryDistance && CanRetreat(signedDistance, selfPosition)
                            ? ComputerOpponentIntent.Retreat : ComputerOpponentIntent.Hold;
                    }
                    if (distance > AttackDistance) return ComputerOpponentIntent.Approach;
                    if (attackCooldown > 0f) return ComputerOpponentIntent.Hold;
                    if (roll >= .60f && stamina >= kickCost + DefenseReserve) return ComputerOpponentIntent.Kick;
                    return ComputerOpponentIntent.Punch;
            }
        }

        public void OnAttackCommitted(float roll)
        {
            roll = Clamp01(roll);
            State = ComputerOpponentState.Retreat;
            stateTimer = .58f + .24f * roll;
            attackCooldown = .85f + .25f * (1f - roll);
        }

        public void OnAttackRejected()
        {
            attackCooldown = Math.Max(attackCooldown, RejectedAttackDelay);
        }

        private static bool CanRetreat(float signedDistance, float selfPosition)
        {
            float retreatDirection = signedDistance >= 0f ? -1f : 1f;
            return Math.Abs(selfPosition) < ArenaSoftLimit || selfPosition * retreatDirection < 0f;
        }

        private static float Safe(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        private static float SafeNonNegative(float value) => Math.Max(0f, Safe(value));
        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, Safe(value)));
    }
}
