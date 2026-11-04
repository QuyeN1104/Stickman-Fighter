using NUnit.Framework;

namespace StickFighter.Tests
{
    public sealed class CombatImpactTests
    {
        [Test]
        public void Evaluate_TrustedKickTravelsFurtherThanPunchBeforeStopping()
        {
            var punch = CombatImpact.Evaluate(12, 3f, 1f);
            var kick = CombatImpact.Evaluate(18, 4.5f, 1f);
            Assert.That(kick.Speed * kick.Speed / (2f * CombatImpact.Braking),
                Is.GreaterThan(punch.Speed * punch.Speed / (2f * CombatImpact.Braking)));
            Assert.That(kick.Duration, Is.GreaterThan(kick.Speed / CombatImpact.Braking));
        }

        [Test]
        public void Evaluate_DamageAndImpulseIncreaseRecoilButMassReducesIt()
        {
            var baseline = CombatImpact.Evaluate(12, 3f, 1f);
            Assert.That(CombatImpact.Evaluate(18, 3f, 1f).Speed, Is.GreaterThan(baseline.Speed));
            Assert.That(CombatImpact.Evaluate(12, 4.5f, 1f).Speed, Is.GreaterThan(baseline.Speed));
            Assert.That(CombatImpact.Evaluate(12, 3f, 2f).Speed, Is.LessThan(baseline.Speed));
        }

        [TestCase(float.NaN, 1f)]
        [TestCase(float.PositiveInfinity, 1f)]
        [TestCase(-1f, 1f)]
        [TestCase(3f, 0f)]
        [TestCase(3f, float.NaN)]
        public void Evaluate_InvalidInputCannotCreateMotion(float impulse, float mass)
        {
            var impact = CombatImpact.Evaluate(12, impulse, mass);
            Assert.That(impact.Speed, Is.Zero);
            Assert.That(impact.Duration, Is.Zero);
        }

        [Test]
        public void Evaluate_HugeFiniteImpulseIsBoundedAndZeroContactDoesNotStun()
        {
            var impact = CombatImpact.Evaluate(int.MaxValue, float.MaxValue, 0.01f);
            Assert.That(impact.Speed, Is.EqualTo(7f));
            Assert.That(impact.Strength, Is.EqualTo(1f));
            Assert.That(CombatImpact.Evaluate(0, 0f, 1f).Duration, Is.Zero);
        }
    }
}
