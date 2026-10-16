using System.Collections;
using NUnit.Framework;
using StickCombat;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class CombatEdgeTests
{
    [UnityTest]
    public IEnumerator Combat_PreservesRemainingStun_AndInterruptsOnlyStrongHits()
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
            CombatPhysicsTests.ResetAt(lab, 2);
            CombatPhysicsTests.Step(lab, 120);
            lab.player.ReceiveHit(1, 0, 0, true, lab.player.parts[1]);
            CombatPhysicsTests.Step(lab, 6);
            lab.player.ReceiveHit(1, 4.1f, 0, false, lab.player.parts[1]);
            CombatPhysicsTests.Step(lab, 20);
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Staggered), "A new short stun must not shorten the previous guard-break recovery");
            CombatPhysicsTests.Step(lab, 16);
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal));

            lab.player.RequestSkill(SkillKind.Heavy);
            CombatPhysicsTests.Step(lab, 3);
            int instance = lab.player.Instance;
            lab.player.ReceiveHit(1, 2, 0, false, lab.player.parts[1]);
            Assert.That(lab.player.CurrentSkill, Is.Not.Null);
            Assert.That(lab.player.Instance, Is.EqualTo(instance));
            lab.player.ReceiveHit(1, 12, 0, false, lab.player.parts[1]);
            Assert.That(lab.player.CurrentSkill, Is.Null);
            Assert.That(lab.player.DamageActive, Is.False);
            Assert.That(lab.player.State, Is.EqualTo(FighterState.Staggered));
            CombatPhysicsTests.Step(lab, 1);
            float spent = lab.player.TotalEffort;
            CombatPhysicsTests.Step(lab, 5);
            Assert.That(lab.player.TotalEffort, Is.EqualTo(spent).Within(0.0001f), "Interrupted skill must not continue charging future effort");
        }
        finally { Physics2D.simulationMode = mode; }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Combat_BatchesTradeAndGuardCandidates_WithoutCallbackOrderBias()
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
            CombatPhysicsTests.ResetAt(lab, 2);
            CombatPhysicsTests.Step(lab, 120);
            lab.player.RequestSkill(SkillKind.Jab);
            lab.dummy.RequestSkill(SkillKind.Jab);
            CombatPhysicsTests.Step(lab, 12);
            lab.player.ReceiveHit(99, 0, 0, false, lab.player.parts[1]);
            lab.dummy.ReceiveHit(99, 0, 0, false, lab.dummy.parts[1]);
            SetContactVelocity(lab.player.parts[6], Vector2.right * 8);
            SetContactVelocity(lab.dummy.parts[6], Vector2.left * 8);
            SetContactVelocity(lab.player.parts[1], Vector2.zero);
            SetContactVelocity(lab.dummy.parts[1], Vector2.zero);
            // Synthetic candidates isolate resolution ordering; real collision coverage lives in CombatPhysicsTests.
            lab.Collect(lab.player.parts[6], lab.dummy.parts[1], lab.dummy.Position, Vector2.right);
            lab.Collect(lab.dummy.parts[6], lab.player.parts[1], lab.player.Position, Vector2.left);
            CombatPhysicsTests.Step(lab, 1);
            Assert.That(lab.player.State, Is.EqualTo(FighterState.KO));
            Assert.That(lab.dummy.State, Is.EqualTo(FighterState.KO));
            Assert.That(lab.HitCount, Is.EqualTo(2));

            foreach (bool guardFirst in new[] { false, true })
            {
                CombatPhysicsTests.ResetAt(lab, 2);
                CombatPhysicsTests.Step(lab, 120);
                lab.player.RequestSkill(SkillKind.Jab);
                lab.dummy.RequestSkill(SkillKind.Guard);
                CombatPhysicsTests.Step(lab, 12);
                Assert.That(lab.player.DamageActive && lab.dummy.GuardActive, Is.True);
                SetContactVelocity(lab.dummy.parts[0], Vector2.zero);
                SetContactVelocity(lab.dummy.parts[6], Vector2.zero);
                if (guardFirst) GuardContact(lab); else HeadContact(lab);
                if (guardFirst) HeadContact(lab); else GuardContact(lab);
                CombatPhysicsTests.Step(lab, 1);
                Assert.That(lab.HitCount, Is.EqualTo(1));
                Assert.That(lab.BlockCount, Is.EqualTo(1), "A stronger head candidate must not bypass a valid guard in the same batch");
                Assert.That(lab.dummy.Health, Is.GreaterThan(90));
                Assert.That(lab.dummy.Stamina, Is.LessThan(100));
            }
            CombatPhysicsTests.ResetAt(lab, 2);
            CombatPhysicsTests.Step(lab, 120);
            lab.player.RequestSkill(SkillKind.LowKick);
            CombatPhysicsTests.Step(lab, 12);
            SetContactVelocity(lab.player.parts[12], Vector2.right * 4);
            SetContactVelocity(lab.player.parts[10], Vector2.right * 4);
            SetContactVelocity(lab.dummy.parts[10], Vector2.zero);
            lab.Collect(lab.player.parts[12], lab.dummy.parts[10], lab.dummy.Position, Vector2.right);
            lab.Collect(lab.player.parts[10], lab.dummy.parts[10], lab.dummy.Position, Vector2.right);
            CombatPhysicsTests.Step(lab, 1);
            Assert.That(lab.HitCount, Is.EqualTo(1), "A foot and its shin share the kick's hit registry");
            float kickDamage = CombatRules.BaseDamage(CombatRules.Energy(3.5f, 4), lab.player.tuning) * 0.75f;
            Assert.That(lab.LastDamage, Is.EqualTo(kickDamage).Within(0.001f), "Splitting the old shin mass into shin/foot must preserve the impact proxy");

            CombatPhysicsTests.ResetAt(lab, 2);
            CombatPhysicsTests.Step(lab, 120);
            lab.player.RequestSkill(SkillKind.Jab);
            lab.dummy.RequestSkill(SkillKind.Guard);
            CombatPhysicsTests.Step(lab, 12);
            lab.dummy.ReceiveHit(0, 0, lab.dummy.Stamina - 0.5f, false, lab.dummy.parts[6]);
            SetContactVelocity(lab.dummy.parts[6], Vector2.zero);
            GuardContact(lab);
            CombatPhysicsTests.Step(lab, 1);
            Assert.That(lab.BlockCount, Is.Zero);
            Assert.That(lab.dummy.LastOutcome, Is.EqualTo("GUARD BREAK"));
            Assert.That(lab.dummy.State, Is.EqualTo(FighterState.Staggered));
            Assert.That(lab.dummy.Stamina, Is.Zero);
            Assert.That(lab.dummy.State, Is.Not.EqualTo(FighterState.Downed), "Guard break must not script a physical fall");
        }
        finally { Physics2D.simulationMode = mode; }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Combat_ResetDuringAction_ClearsPhysicsResourcesAndPendingInput()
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
            for (int i = 0; i < 50; i++)
            {
                CombatPhysicsTests.ResetAt(lab, 2);
                CombatPhysicsTests.Step(lab, 20);
                lab.player.RequestSkill((SkillKind)(i % 4));
                CombatPhysicsTests.Step(lab, 8);
                lab.player.Move = 1;
                lab.player.RequestJump();
                lab.player.RequestSkill(SkillKind.Heavy);
                lab.ResetLab();
                Assert.That(lab.player.CurrentSkill, Is.Null);
                Assert.That(lab.player.State, Is.EqualTo(FighterState.Normal));
                Assert.That(lab.player.Health, Is.EqualTo(100));
                Assert.That(lab.player.Stamina, Is.EqualTo(100));
                Assert.That(lab.player.TotalEffort, Is.Zero);
                Assert.That(lab.player.Move, Is.Zero);
                Assert.That(lab.HitCount, Is.Zero);
                CombatPhysicsTests.Step(lab, 12);
                Assert.That(lab.player.CurrentSkill, Is.Null, "No buffered action may leak across reset");
                Assert.That(lab.player.Stamina, Is.EqualTo(100));
                foreach (var part in lab.player.parts)
                {
                    Assert.That(float.IsNaN(part.body.position.x) || float.IsNaN(part.body.position.y), Is.False);
                    Assert.That(part.body.position.y, Is.GreaterThan(-0.1f));
                }
            }
        }
        finally { Physics2D.simulationMode = mode; }
        yield return new ExitPlayMode();
    }

    private static void SetContactVelocity(CombatBodyPart part, Vector2 velocity)
    {
        part.sampledVelocity = velocity;
        part.sampledAngularVelocity = 0;
    }
    private static void HeadContact(CombatLab lab)
    {
        SetContactVelocity(lab.player.parts[6], Vector2.right * 12);
        lab.Collect(lab.player.parts[6], lab.dummy.parts[0], lab.dummy.parts[0].body.position, Vector2.right);
    }
    private static void GuardContact(CombatLab lab)
    {
        SetContactVelocity(lab.player.parts[6], Vector2.right * 5);
        lab.Collect(lab.player.parts[6], lab.dummy.parts[6], lab.dummy.parts[6].body.position, Vector2.right);
    }
}
