using System.Collections;
using NUnit.Framework;
using StickCombat;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class CombatWalkingTests
{
    [TestCase(1)]
    [TestCase(-1)]
    public void SolveKnee_PreservesBoneLengthsAndBendsForward(int facing)
    {
        var hip = new Vector2(0, 0.85f);
        var ankle = Vector2.zero;
        Vector2 knee = CombatLocomotion.SolveKnee(hip, ankle, 0.45f, 0.45f, facing);
        Assert.That(Vector2.Distance(hip, knee), Is.EqualTo(0.45f).Within(0.0001f));
        Assert.That(Vector2.Distance(ankle, knee), Is.EqualTo(0.45f).Within(0.0001f));
        Assert.That(knee.x * facing, Is.GreaterThan(0.10f));
    }

    [Test]
    public void SolveKnee_UnreachableAndCoincidentTargets_RemainFinite()
    {
        foreach (Vector2 ankle in new[] { Vector2.zero, Vector2.down * 10 })
        {
            Vector2 knee = CombatLocomotion.SolveKnee(Vector2.zero, ankle, 0.45f, 0.45f, 1);
            Assert.That(float.IsNaN(knee.x) || float.IsNaN(knee.y), Is.False);
            Assert.That(knee.magnitude, Is.EqualTo(0.45f).Within(0.001f));
        }
    }

    [TestCase(1)]
    [TestCase(-1)]
    public void ReachableAnkle_OutOfReachAndCoincident_PreservesBothSegments(int facing)
    {
        var hip = new Vector2(1, 2);
        foreach (var target in new[] { hip, hip + Vector2.down * 10, hip + Vector2.right * 3 })
        {
            Vector2 ankle = CombatLocomotion.ReachableAnkle(hip, target, 0.45f, 0.35f);
            Vector2 knee = CombatLocomotion.SolveKnee(hip, ankle, 0.45f, 0.35f, facing);
            Assert.That(Vector2.Distance(hip, knee), Is.EqualTo(0.45f).Within(0.0001f));
            Assert.That(Vector2.Distance(knee, ankle), Is.EqualTo(0.35f).Within(0.0001f));
        }
    }

    [Test]
    public void SwingTrajectory_EndsWithZeroVelocity_AndReachesRequestedLift()
    {
        var start = new Vector2(-1, 0.06f);
        var end = new Vector2(1, 0.06f);
        CombatLocomotion.SwingTrajectory(start, end, 0, 0.16f, 0.22f, out var first, out var firstVelocity);
        CombatLocomotion.SwingTrajectory(start, end, 1, 0.16f, 0.22f, out var last, out var lastVelocity);
        CombatLocomotion.SwingTrajectory(start, end, 0.5f, 0.16f, 0.22f, out var middle, out _);
        Assert.That(Vector2.Distance(first, start), Is.LessThan(0.00001f));
        Assert.That(Vector2.Distance(last, end), Is.LessThan(0.00001f));
        Assert.That(firstVelocity.magnitude + lastVelocity.magnitude, Is.LessThan(0.00001f));
        Assert.That(middle.y, Is.EqualTo(0.22f).Within(0.00001f));
    }

    [TestCase(-334f, 1)]
    [TestCase(334f, -1)]
    public void KneeLimits_UnwrapReference_AllowOnlyAnatomicalBend(float reference, int facing)
    {
        var limits = CombatLocomotion.KneeLimits(reference, facing);
        float normalized = Mathf.DeltaAngle(0, reference);
        Assert.That(limits.min, Is.LessThanOrEqualTo(0));
        Assert.That(limits.max, Is.GreaterThanOrEqualTo(0));
        foreach (float angle in new[] { limits.min, limits.max })
            Assert.That((angle + normalized) * facing, Is.InRange(-0.001f, 150.001f));
    }

    [Test]
    public void ReachableAnkle_TooClose_RespectsMaximumKneeFlexion()
    {
        Vector2 ankle = CombatLocomotion.ReachableAnkle(Vector2.zero, Vector2.zero, 0.45f, 0.45f);
        Vector2 knee = CombatLocomotion.SolveKnee(Vector2.zero, ankle, 0.45f, 0.45f, 1);
        Assert.That(Mathf.Abs(Vector2.SignedAngle(knee, ankle - knee)), Is.LessThanOrEqualTo(150.001f));
    }

    [UnityTest]
    public IEnumerator Walking_AlternatesActualFeet_AndKeepsKneesBentInBothFacings()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/CombatLab.unity", OpenSceneMode.Single);
        yield return new EnterPlayMode();
        yield return null;
        var lab = Object.FindFirstObjectByType<CombatLab>();
        Object.FindFirstObjectByType<CombatHUD>().ShowPause(false);
        Object.FindFirstObjectByType<CombatInput>().enabled = false;
        var mode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        try
        {
            foreach (var fighter in new[] { lab.player, lab.dummy })
            {
                foreach (int direction in new[] { 1, -1 })
                {
                    CombatPhysicsTests.ResetAt(lab, direction > 0 ? 4 : 2);
                    CombatPhysicsTests.Step(lab, 120);
                    Assert.That(fighter.parts.Length, Is.EqualTo(13));
                    Assert.That(fighter.Grounded, Is.True);
                    Assert.That(fighter.BalanceState.Mass, Is.EqualTo(60).Within(0.001f));
                    Assert.That(fighter.BalanceState.Supported, Is.True);
                    Assert.That(fighter.BalanceState.SupportMin, Is.LessThanOrEqualTo(fighter.BalanceState.SupportMax));
                    Assert.That(fighter.BalanceState.CenterOfMass.y, Is.GreaterThan(fighter.Position.y), "COM must include the upper body, not use the pelvis as a proxy");
                    float startX = fighter.Position.x;
                    float[] lowest = { 10, 10 }, highest = { -10, -10 };
                    int supported = 0;
                    int completed = fighter.Locomotion.StepsCompleted;
                    int previousSwing = -1;
                    int lastCompletedLeg = -1;
                    GaitPhase previousPhase = GaitPhase.DoubleSupport;
                    fighter.Move = fighter.Facing * direction;
                    for (int i = 0; i < 150; i++)
                    {
                        CombatPhysicsTests.Step(lab, 1);
                        foreach (var part in fighter.parts)
                        {
                            if (part.joint == null) continue;
                            float gap = Vector2.Distance(part.body.GetRelativePoint(part.joint.anchor), part.joint.connectedBody.GetRelativePoint(part.joint.connectedAnchor));
                            Assert.That(gap, Is.LessThan(0.04f), "Walking must retain joint anchors: " + part.name);
                        }
                        Assert.That(fighter.State, Is.Not.EqualTo(FighterState.Downed), "Walking alone must not topple the rig");
                        for (int leg = 0; leg < 2; leg++)
                        {
                            float y = fighter.parts[11 + leg].body.position.y;
                            lowest[leg] = Mathf.Min(lowest[leg], y);
                            highest[leg] = Mathf.Max(highest[leg], y);
                        }
                        if (fighter.Locomotion.StepsCompleted > completed)
                        {
                            Assert.That(previousSwing, Is.GreaterThanOrEqualTo(0));
                            Assert.That(previousSwing, Is.Not.EqualTo(lastCompletedLeg), "Walking must alternate legs, not repeatedly shuffle the trailing foot");
                            lastCompletedLeg = previousSwing;
                            Assert.That(previousPhase, Is.EqualTo(GaitPhase.Landing), "Contact must settle before transferring weight");
                            Assert.That(fighter.parts[11 + previousSwing].body.position.y, Is.LessThan(0.14f), "A completed step must have actually landed, not only reached its target time");
                        }
                        completed = fighter.Locomotion.StepsCompleted;
                        if (fighter.Locomotion.Phase == GaitPhase.Airborne) lastCompletedLeg = -1;
                        previousSwing = fighter.Locomotion.SwingLeg;
                        previousPhase = fighter.Locomotion.Phase;
                        for (int leg = 0; leg < 2; leg++)
                        {
                            float bend = Mathf.DeltaAngle(fighter.parts[7 + leg * 2].body.rotation, fighter.parts[8 + leg * 2].body.rotation) * fighter.Facing;
                            Assert.That(bend, Is.InRange(-155f, 5f), "Walking must respect the anatomical knee direction");
                        }
                        if (fighter.parts[11].grounded || fighter.parts[12].grounded) supported++;
                    }
                    fighter.Move = 0;
                    Assert.That((fighter.Position.x - startX) * fighter.Facing * direction, Is.GreaterThan(1.0f));
                    Assert.That(fighter.Locomotion.StepsCompleted, Is.GreaterThanOrEqualTo(3), "Must finish real alternating steps");
                    for (int leg = 0; leg < 2; leg++) Assert.That(highest[leg] - lowest[leg], Is.GreaterThan(0.07f), "Each actual foot must lift off the floor");
                    Assert.That(Mathf.Max(highest[0], highest[1]), Is.LessThan(0.36f), "Normal walking must not launch a foot far above its swing arc");
                    Assert.That(supported, Is.GreaterThan(130), "Walking should retain a supporting foot most of the time");
                    CombatPhysicsTests.Step(lab, 90);
                    Assert.That(Mathf.Abs(fighter.Root.linearVelocity.x), Is.LessThan(0.6f));
                    for (int leg = 0; leg < 2; leg++)
                    {
                        float knee = Mathf.DeltaAngle(fighter.parts[7 + leg * 2].body.rotation, fighter.parts[8 + leg * 2].body.rotation) * fighter.Facing;
                        Assert.That(knee, Is.InRange(-100f, -5f), "Idle knee must stay softly bent forward, not lock straight or reverse");
                    }
                }
            }
            CombatPhysicsTests.ResetAt(lab, 3);
            CombatPhysicsTests.Step(lab, 120);
            lab.player.Move = 1;
            for (int i = 0; i < 90 && lab.player.Locomotion.SwingLeg != 0; i++) CombatPhysicsTests.Step(lab, 1);
            Assert.That(lab.player.Locomotion.SwingLeg, Is.EqualTo(0));
            CombatPhysicsTests.Step(lab, 4);
            lab.player.RequestSkill(SkillKind.LowKick);
            CombatPhysicsTests.Step(lab, 1);
            Assert.That(lab.player.Locomotion.SwingLeg, Is.EqualTo(-1), "Kick must stop the other leg's swing and give it a stance target");
            Assert.That(lab.player.Locomotion.FootForce(1), Is.EqualTo(Vector2.zero), "Foot plant must not actuate the skill-owned foot");
            CombatPhysicsTests.Step(lab, 60);
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal));

            CombatPhysicsTests.ResetAt(lab, 6);
            CombatPhysicsTests.Step(lab, 120);
            lab.player.Move = -1;
            CombatPhysicsTests.Step(lab, 180);
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal), "Pushing against a wall must not turn it into a foot landing platform");
            Assert.That(lab.player.Locomotion.FootTarget(0).y, Is.LessThan(0.3f));
            Assert.That(lab.player.Locomotion.FootTarget(1).y, Is.LessThan(0.3f));

            CombatPhysicsTests.ResetAt(lab, 3);
            CombatPhysicsTests.Step(lab, 120);
            lab.player.Crouch = true;
            CombatPhysicsTests.Step(lab, 60);
            lab.player.Move = 1;
            CombatPhysicsTests.Step(lab, 90);
            Assert.That(lab.player.Position.y, Is.InRange(0.5f, 0.9f), "Crouch walking must keep the shorter, bent-leg stance");
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal));

            CombatPhysicsTests.ResetAt(lab, -3);
            CombatPhysicsTests.Step(lab, 180);
            Assert.That(lab.player.Facing, Is.EqualTo(-1));
            float flippedKnee = Mathf.DeltaAngle(lab.player.parts[7].body.rotation, lab.player.parts[8].body.rotation) * lab.player.Facing;
            Assert.That(flippedKnee, Is.LessThan(-5), "Facing changes must also reverse the knee bend");
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal));
        }
        finally { Physics2D.simulationMode = mode; }
        yield return new ExitPlayMode();
    }
}
