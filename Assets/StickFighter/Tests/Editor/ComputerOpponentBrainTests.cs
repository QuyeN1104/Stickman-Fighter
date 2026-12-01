using NUnit.Framework;

namespace StickFighter.Tests
{
    public sealed class ComputerOpponentBrainTests
    {
        [Test]
        public void CommittedAttack_IsAlwaysFollowedByRetreat()
        {
            var brain = new ComputerOpponentBrain();
            Assert.That(brain.Step(.4f, 1.2f, 0f, GuardRules.MaxStamina, false, false, .1f),
                Is.EqualTo(ComputerOpponentIntent.Punch));

            brain.OnAttackCommitted(.5f);

            Assert.That(brain.State, Is.EqualTo(ComputerOpponentState.Retreat));
            Assert.That(brain.Step(.8f, 1.4f, 0f, GuardRules.MaxStamina, true, false, .9f),
                Is.EqualTo(ComputerOpponentIntent.Hold));
            Assert.That(brain.Step(.1f, 1.4f, 0f, GuardRules.MaxStamina, false, false, .9f),
                Is.EqualTo(ComputerOpponentIntent.Retreat));
        }

        [Test]
        public void LowStamina_WaitsUntilRecoveryThresholdBeforeApproaching()
        {
            var brain = new ComputerOpponentBrain();

            Assert.That(ComputerOpponentBrain.ResumeStamina,
                Is.EqualTo(GuardRules.MaxStamina * .5f));
            Assert.That(brain.Step(.4f, 3f, 0f, 40f, false, false, .1f),
                Is.EqualTo(ComputerOpponentIntent.Hold));
            Assert.That(brain.State, Is.EqualTo(ComputerOpponentState.Recover));
            Assert.That(brain.Step(1f, 3f, 0f, ComputerOpponentBrain.ResumeStamina - 1f, false, false, .1f),
                Is.EqualTo(ComputerOpponentIntent.Hold));
            Assert.That(brain.Step(.1f, 3f, 0f, ComputerOpponentBrain.ResumeStamina, false, false, .1f),
                Is.EqualTo(ComputerOpponentIntent.Hold));
            Assert.That(brain.Step(.1f, 3f, 0f, ComputerOpponentBrain.ResumeStamina, false, false, .1f),
                Is.EqualTo(ComputerOpponentIntent.Approach));
        }

        [Test]
        public void HalfStamina_IsEnoughToAttackWhileKeepingADefenseReserve()
        {
            var brain = new ComputerOpponentBrain();

            Assert.That(brain.Step(.4f, 1.2f, 0f, ComputerOpponentBrain.ResumeStamina,
                    false, false, .1f),
                Is.EqualTo(ComputerOpponentIntent.Punch));
            Assert.That(ComputerOpponentBrain.ResumeStamina
                - AttackProfile.For(MoveKind.Punch).StaminaCost,
                Is.GreaterThan(ComputerOpponentBrain.DefenseReserve));
        }

        [Test]
        public void NearbyAttack_CanTriggerATimedGuard()
        {
            var brain = new ComputerOpponentBrain();

            Assert.That(brain.Step(.1f, 1.4f, 0f, GuardRules.MaxStamina, false, true, .1f),
                Is.EqualTo(ComputerOpponentIntent.Guard));
            Assert.That(brain.State, Is.EqualTo(ComputerOpponentState.Guard));
            Assert.That(brain.Step(.2f, 1.4f, 0f, GuardRules.MaxStamina, false, false, .9f),
                Is.EqualTo(ComputerOpponentIntent.Guard));
            Assert.That(brain.Step(.3f, 1.4f, 0f, GuardRules.MaxStamina, false, false, .9f),
                Is.EqualTo(ComputerOpponentIntent.Hold));
        }

        [Test]
        public void RecoveryRetreat_DoesNotWalkFartherOutOfTheArena()
        {
            var brain = new ComputerOpponentBrain();
            brain.Step(.4f, -1f, ComputerOpponentBrain.ArenaSoftLimit + .1f, 20f, false, false, .9f);

            Assert.That(brain.State, Is.EqualTo(ComputerOpponentState.Recover));
            Assert.That(brain.Step(.1f, -1f, ComputerOpponentBrain.ArenaSoftLimit + .1f, 20f, false, false, .9f),
                Is.EqualTo(ComputerOpponentIntent.Hold));
        }
    }
}
