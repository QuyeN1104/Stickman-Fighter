using NUnit.Framework;

namespace StickFighter.Tests
{
    public sealed class CombatRulesTests
    {
        [Test]
        public void ResolveContact_TouchingDuringMove_HitsImmediatelyAndOnlyOnce()
        {
            var contacts = new AttackContacts();
            Assert.That(contacts.ResolveContact(7, true, true, true, true, false), Is.False);
            Assert.That(contacts.ResolveContact(7, true, true, true, true, true), Is.True);
            Assert.That(contacts.ResolveContact(7, true, true, true, true, true), Is.False);
            contacts.Reset();
            Assert.That(contacts.ResolveContact(7, true, true, true, true, true), Is.True);
        }

        [TestCase(false, true, true, true)]
        [TestCase(true, false, true, true)]
        [TestCase(true, true, false, true)]
        [TestCase(true, true, true, false)]
        public void ResolveContact_IneligibleContactDoesNotConsumeNextValidHit(bool attackerAlive,
            bool victimAlive, bool executing, bool correctLimb)
        {
            var contacts = new AttackContacts();
            Assert.That(contacts.ResolveContact(7, attackerAlive, victimAlive, executing, correctLimb, true), Is.False);
            Assert.That(contacts.ResolveContact(7, true, true, true, true, true), Is.True);
        }

        [Test]
        public void Resolve_WrongLimb_DoesNotConsumeEligibleHit()
        {
            var contacts = new AttackContacts();
            Assert.That(contacts.Resolve(7, true, true, true, false, 1f, 2f), Is.False);
            Assert.That(contacts.Resolve(7, true, true, true, true, 1f, 2f), Is.True);
        }

        [Test]
        public void Resolve_OutsideActiveWindow_DoesNotConsumeEligibleHit()
        {
            var contacts = new AttackContacts();
            Assert.That(contacts.Resolve(7, true, true, false, true, 1f, 2f), Is.False);
            Assert.That(contacts.Resolve(7, true, true, true, true, 1f, 2f), Is.True);
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(false, false)]
        public void Resolve_DeadAttackerOrVictim_DoesNotDamage(bool attackerAlive, bool victimAlive)
        {
            var contacts = new AttackContacts();
            Assert.That(contacts.Resolve(7, attackerAlive, victimAlive, true, true, 1f, 2f), Is.False);
        }

        [Test]
        public void Resolve_RangeBoundaryIsInclusive_OutsideRangeCannotConsumeHit()
        {
            var contacts = new AttackContacts();
            Assert.That(contacts.Resolve(7, true, true, true, true, 2.001f, 2f), Is.False);
            Assert.That(contacts.Resolve(7, true, true, true, true, 2f, 2f), Is.True);
        }

        [Test]
        public void Resolve_InvalidDistanceOrRange_IsRejected()
        {
            var contacts = new AttackContacts();
            foreach (var distance in new[] { -1f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
                Assert.That(contacts.Resolve(7, true, true, true, true, distance, 2f), Is.False);
            foreach (var range in new[] { -1f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
                Assert.That(contacts.Resolve(7, true, true, true, true, 1f, range), Is.False);
            Assert.That(contacts.Resolve(7, true, true, true, true, 1f, 2f), Is.True);
        }

        [Test]
        public void Resolve_RepeatedContact_DamagesEachVictimOncePerAttack()
        {
            var contacts = new AttackContacts();
            Assert.That(contacts.Resolve(7, true, true, true, true, 1f, 2f), Is.True);
            Assert.That(contacts.Resolve(7, true, true, true, true, 1f, 2f), Is.False);
            Assert.That(contacts.Resolve(8, true, true, true, true, 1f, 2f), Is.True);
            Assert.That(contacts.Resolve(8, true, true, true, true, 1f, 2f), Is.False);
        }

        [Test]
        public void Reset_NewAttackCanHitPreviousVictimAgain()
        {
            var contacts = new AttackContacts();
            Assert.That(contacts.Resolve(7, true, true, true, true, 1f, 2f), Is.True);
            contacts.Reset();
            Assert.That(contacts.Resolve(7, true, true, true, true, 1f, 2f), Is.True);
        }
    }
}
