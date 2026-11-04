using NUnit.Framework;

namespace StickFighter.Tests
{
    public sealed class FighterKinematicsTests
    {
        [Test]
        public void StepBlend_StartAndLandingEaseWithoutOvershootOrReversal()
        {
            float previous = 0f;
            for (int i = 0; i <= 100; i++)
            {
                float current = FighterKinematics.StepBlend(i / 100f);
                Assert.That(current, Is.InRange(previous - 0.00001f, 1f));
                previous = current;
            }
            Assert.That(FighterKinematics.StepBlend(-1f), Is.Zero);
            Assert.That(FighterKinematics.StepBlend(2f), Is.EqualTo(1f));
            Assert.That(FighterKinematics.StepBlend(0.01f), Is.LessThan(0.00002f));
            Assert.That(1f - FighterKinematics.StepBlend(0.99f), Is.LessThan(0.00002f));
        }

        [Test]
        public void PredictTravel_AccelerationReachesCapThenCruises()
        {
            Assert.That(FighterKinematics.PredictTravel(0f, 2.4f, 10f, 0.5f),
                Is.EqualTo(0.912f).Within(0.0001f));
        }

        [Test]
        public void PredictTravel_BrakingStopsWithoutReversingOrSlidingBackwards()
        {
            Assert.That(FighterKinematics.PredictTravel(2.4f, 0f, 14f, 1f),
                Is.EqualTo(2.4f * 2.4f / 28f).Within(0.0001f));
            Assert.That(FighterKinematics.PredictTravel(-2.4f, 0f, 14f, 1f),
                Is.EqualTo(-2.4f * 2.4f / 28f).Within(0.0001f));
        }

        [Test]
        public void LegReach_ReservesKneeBendAtFullExtension()
        {
            float reach = FighterKinematics.LegReach(0.51f, 0.51f);
            Assert.That(reach, Is.LessThan(1.02f));
            float bend = (float)(System.Math.Acos((reach * reach - 2f * 0.51f * 0.51f)
                / (2f * 0.51f * 0.51f)) * 180.0 / System.Math.PI);
            Assert.That(bend, Is.EqualTo(FighterKinematics.MinimumKneeBend).Within(0.001f));
        }
    }
}
