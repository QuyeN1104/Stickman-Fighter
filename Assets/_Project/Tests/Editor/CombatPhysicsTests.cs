using System.Collections;
using NUnit.Framework;
using StickCombat;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class CombatPhysicsTests
{
    [UnityTest]
    public IEnumerator Lab_StandsStrikesGuardsAndResets_UsingActualPhysics()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/CombatLab.unity", OpenSceneMode.Single);
        yield return new EnterPlayMode();
        yield return null;
        var lab = Object.FindFirstObjectByType<CombatLab>();
        Object.FindFirstObjectByType<CombatHUD>().ShowPause(false);
        var input = Object.FindFirstObjectByType<CombatInput>();
        input.enabled = false;
        var originalMode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        try
        {
            ResetAt(lab, 1.4f);
            float maxLean = 0;
            for (int i = 0; i < 600; i++)
            {
                Step(lab, 1);
                if (i > 60) maxLean = Mathf.Max(maxLean, Mathf.Abs(Mathf.DeltaAngle(0, lab.player.parts[1].body.rotation)));
            }
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal));
            Assert.That(maxLean, Is.LessThan(12), "Idle torso should remain controllable");
            Assert.That(lab.player.Health, Is.EqualTo(100));
            Assert.That(lab.player.Stamina, Is.EqualTo(100));
            Assert.That(Mathf.Abs(lab.player.Position.x + 1.4f), Is.LessThan(0.20f), "Idle should not slide away");

            foreach (var kind in new[] { SkillKind.Jab, SkillKind.Heavy, SkillKind.LowKick })
            {
                ResetAt(lab, 0.38f);
                Step(lab, 120);
                lab.player.RequestSkill(kind);
                Step(lab, 55);
                Assert.That(lab.HitCount, Is.EqualTo(1), kind + " should create exactly one physical hit; state=" + lab.player.State + "; effort=" + lab.player.TotalEffort + "; stamina=" + lab.player.Stamina + "; distance=" + Mathf.Abs(lab.player.Position.x-lab.dummy.Position.x) + "; active=" + lab.player.skills[(int)kind].activeStart + "-" + lab.player.skills[(int)kind].activeEnd + "; prep=" + lab.player.skills[(int)kind].tracks[1].keys[1].angle + "; dt=" + Time.fixedDeltaTime);
                Assert.That(lab.dummy.Health, Is.LessThan(100), kind + " must damage on contact");
                Assert.That(lab.player.TotalEffort, Is.GreaterThan(0), kind + " must spend actual motor effort");
            }
            ResetAt(lab, 0.38f);
            Step(lab, 120);
            lab.dummy.RequestSkill(SkillKind.Guard);
            Step(lab, 30);
            Assert.That(lab.dummy.GuardActive, Is.True);
            lab.player.RequestSkill(SkillKind.Jab);
            Step(lab, 40);
            Assert.That(lab.BlockCount, Is.EqualTo(1), "Forearm guard should intercept the strike");
            Assert.That(lab.dummy.Stamina, Is.LessThan(100));
            Step(lab, 180);
            Assert.That(lab.dummy.GuardActive, Is.True, "Guard must persist beyond entry timeline");

            ResetAt(lab, 1.4f);
            Step(lab, 120);
            float startX = lab.player.Position.x;
            lab.player.Move = 1;
            Step(lab, 45);
            lab.player.Move = 0;
            Step(lab, 30);
            Assert.That(lab.player.Position.x, Is.GreaterThan(startX + 0.3f), "Move command should move the physical rig");
            Assert.That(Mathf.Abs(lab.player.Root.linearVelocity.x), Is.LessThan(0.9f), "Release should brake within bounded force");
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal));

            lab.ResetLab();
            Assert.That(lab.HitCount, Is.Zero);
            Assert.That(lab.player.Health, Is.EqualTo(100));
            Assert.That(lab.player.Stamina, Is.EqualTo(100));
            foreach (var part in lab.player.parts) Assert.That(part.body.linearVelocity.sqrMagnitude, Is.LessThan(0.00001f));
        }
        finally { Physics2D.simulationMode = originalMode; }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Lab_JumpsCrouchesAndRecoversOnlyAfterPhysicalLossOfBalance()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/CombatLab.unity", OpenSceneMode.Single);
        yield return new EnterPlayMode();
        yield return null;
        var lab = Object.FindFirstObjectByType<CombatLab>();
        Object.FindFirstObjectByType<CombatHUD>().ShowPause(false);
        Object.FindFirstObjectByType<CombatInput>().enabled = false;
        var originalMode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        try
        {
            ResetAt(lab, 2);
            Step(lab, 120);
            float standing = lab.player.Position.y;
            lab.player.RequestJump();
            float apex = standing;
            for (int i = 0; i < 180; i++) { Step(lab, 1); apex = Mathf.Max(apex, lab.player.Position.y); }
            Assert.That(apex - standing, Is.InRange(0.45f, 1.2f));
            Assert.That(lab.player.Grounded, Is.True, "Must detect landing, including sleeping contacts");
            lab.player.Crouch = true;
            Step(lab, 90);
            Assert.That(standing - lab.player.Position.y, Is.GreaterThan(0.15f));

            // The sole/ankle rig can recover from 100; 180 still overwhelms its finite support.
            foreach (float impulse in new[] { 30f, 180f })
            {
                ResetAt(lab, 2);
                Step(lab, 120);
                lab.player.parts[0].body.AddForce(Vector2.right * impulse, ForceMode2D.Impulse);
                bool wentDown = false;
                for (int i = 0; i < 900; i++) { Step(lab, 1); wentDown |= lab.player.State == FighterState.Downed; }
                Assert.That(wentDown, Is.EqualTo(impulse > 30), "Only unrecoverable physical balance loss should cause downed");
                Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal), "Must physically stand up again");
            }
            ResetAt(lab, 2);
            Step(lab, 120);
            lab.player.ReceiveHit(1, 2, 0, false, lab.player.parts[1]);
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal), "Light contact must not steal control");
            lab.player.ReceiveHit(1, 20, 0, false, lab.player.parts[1]);
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Staggered), "Strong combat reaction interrupts, without automatically forcing a fall");
            Assert.That(lab.player.State, Is.Not.EqualTo(FighterState.Downed));
            Step(lab, 60);
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal));
        }
        finally { Physics2D.simulationMode = originalMode; }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Lab_LegsKeepSupportDuringStaggerAndRepeatedTransitions()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/CombatLab.unity", OpenSceneMode.Single);
        yield return new EnterPlayMode();
        yield return null;
        var lab = Object.FindFirstObjectByType<CombatLab>();
        Object.FindFirstObjectByType<CombatHUD>().ShowPause(false);
        Object.FindFirstObjectByType<CombatInput>().enabled = false;
        var originalMode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        try
        {
            foreach (var fighter in new[] { lab.player, lab.dummy })
            {
                ResetAt(lab, 3);
                Step(lab, 120);
                fighter.ReceiveHit(1, 10, 0, false, fighter.parts[1]);
                fighter.parts[0].body.AddForce(Vector2.right * fighter.Facing * 50, ForceMode2D.Impulse);
                for (int i = 0; i < 180; i++)
                {
                    Step(lab, 1);
                    Assert.That(fighter.State, Is.Not.EqualTo(FighterState.Downed), "Moderate shove during stagger must not switch off leg support: " + fighter.name);
                    Assert.That(fighter.Position.y, Is.GreaterThan(0.55f));
                }
                Assert.That(fighter.State, Is.EqualTo(FighterState.Normal));
            }
            ResetAt(lab, 3);
            Step(lab, 120);
            for (int cycle = 0; cycle < 10; cycle++)
            {
                lab.player.Move = cycle % 2 == 0 ? 0.6f : -0.6f;
                Step(lab, 24);
                lab.player.Move = 0;
                lab.player.Crouch = true;
                Step(lab, 24);
                lab.player.Crouch = false;
                lab.player.RequestSkill(SkillKind.LowKick);
                for (int i = 0; i < 60; i++)
                {
                    Step(lab, 1);
                    Assert.That(lab.player.State, Is.Not.EqualTo(FighterState.Downed), "Walking/crouching/kicking alone must not cause a fall");
                    foreach (var part in lab.player.parts)
                    {
                        Assert.That(float.IsNaN(part.body.position.x), Is.False);
                        if (part.joint == null) continue;
                        Vector2 a = part.body.GetRelativePoint(part.joint.anchor);
                        Vector2 b = part.joint.connectedBody.GetRelativePoint(part.joint.connectedAnchor);
                        Assert.That(Vector2.Distance(a, b), Is.LessThan(0.04f), "Joint anchors must remain joined: " + part.name + "; cycle=" + cycle);
                    }
                }
            }
        }
        finally { Physics2D.simulationMode = originalMode; }
        yield return new ExitPlayMode();
    }

    public static void ResetAt(CombatLab lab, float halfDistance)
    {
        lab.player.transform.position = new Vector3(-halfDistance, 0, 0);
        lab.dummy.transform.position = new Vector3(halfDistance, 0, 0);
        lab.dummyMode = DummyMode.Stand;
        lab.ResetLab();
        Assert.That(lab.player.Position.x, Is.EqualTo(-halfDistance).Within(0.001f), "Reset must not retain the previous physics position");
        Assert.That(lab.dummy.Position.x, Is.EqualTo(halfDistance).Within(0.001f));
    }
    public static void Step(CombatLab lab, int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            lab.SendMessage("FixedUpdate");
            Physics2D.Simulate(1f / 60);
        }
    }
}
