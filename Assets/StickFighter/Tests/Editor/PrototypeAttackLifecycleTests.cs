using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class PrototypeAttackLifecycleTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject root;
        private Component fighter, controller;
        private float previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1;
            root = new GameObject("Attack lifecycle test");
            root.SetActive(false);
            fighter = root.AddComponent(Type.GetType("StickFighter.PrototypeFighter, Assembly-CSharp", true));
            controller = root.GetComponent("StickmanController");
        }

        [TearDown]
        public void TearDown()
        {
            Call("OnDisable");
            UnityEngine.Object.DestroyImmediate(root);
            Time.timeScale = previousTimeScale;
        }

        [Test]
        public void LateUpdate_WithMissingProfile_DiscardsAttackWithoutChangingHealth()
        {
            Call("OnEnable");
            Set("attack", MoveFactory.Punch());
            Set("pending", MoveFactory.Kick());
            Set("profile", null);
            Call("LateUpdate");
            Assert.That(Get("attack"), Is.Null);
            Assert.That(Get("pending"), Is.Null);
            Assert.That(fighter.GetType().GetProperty("Health").GetValue(fighter), Is.EqualTo(FighterVitals.MaxHealth));
        }

        [Test]
        public void Disable_CancelsActiveAndBufferedAttacksAndRemovesSubscription()
        {
            Call("OnEnable");
            Set("attack", MoveFactory.Punch());
            Set("pending", MoveFactory.Kick());
            Set("profile", AttackProfile.For(MoveKind.Punch));
            Set("axis", 1f);
            Call("OnDisable");
            Assert.That(Get("attack"), Is.Null);
            Assert.That(Get("pending"), Is.Null);
            Assert.That(Get("profile"), Is.Null);
            Assert.That(Get("axis"), Is.EqualTo(0f));
            Assert.That(SubscriptionCount(), Is.Zero);
        }

        [Test]
        public void Reenable_AfterReloadedEvent_BindsExactlyOnce()
        {
            Call("OnEnable");
            Call("OnEnable");
            Assert.That(SubscriptionCount(), Is.EqualTo(1));
            controller.GetType().GetField("SkillStarted", Fields).SetValue(controller, null);
            Call("OnEnable");
            Assert.That(SubscriptionCount(), Is.EqualTo(1));
        }

        [Test]
        public void Disable_BeforeInitialization_IsSafe()
        {
            Assert.DoesNotThrow(() => Call("OnDisable"));
        }

        [TestCase(MoveKind.Punch, false, 176f)]
        [TestCase(MoveKind.Kick, false, 164f)]
        [TestCase(MoveKind.Kick, true, 164f)]
        public void BeginAttack_WithoutATarget_SpendsOnceAndCancellationDoesNotRefund(MoveKind kind, bool custom, float remaining)
        {
            PrepareStrikePoints();
            var move = kind == MoveKind.Punch ? MoveFactory.Punch() : MoveFactory.Kick();
            if (custom) move.tracks.Find(track => track.joint == JointId.LeftHip).keys[2].angle = 90f;
            Set("pending", move);
            Set("pendingAuthored", custom);
            fighter.GetType().GetMethod("BeginAttack", Fields).Invoke(fighter, new object[] { kind == MoveKind.Kick });
            Assert.That(Stamina(), Is.EqualTo(remaining), "A miss must cost the same as a hit.");
            Assert.That(Get("duration"), Is.EqualTo(custom ? move.duration : move.duration * .75f));
            fighter.GetType().GetMethod("BeginAttack", Fields).Invoke(fighter, new object[] { kind == MoveKind.Kick });
            Assert.That(Stamina(), Is.EqualTo(remaining), "The same started move must not be charged twice.");
            fighter.GetType().GetMethod("CancelInput").Invoke(fighter, null);
            Assert.That(Stamina(), Is.EqualTo(remaining), "Cancelling an executed move must not refund it.");
        }

        [Test]
        public void BufferedMove_ReplacedBeforeStarting_OnlyChargesTheMoveThatStarts()
        {
            PrepareStrikePoints();
            Set("pending", MoveFactory.Punch());
            Set("pending", MoveFactory.Kick());
            Assert.That(Stamina(), Is.EqualTo(GuardRules.MaxStamina));
            fighter.GetType().GetMethod("BeginAttack", Fields).Invoke(fighter, new object[] { true });
            Assert.That(Stamina(), Is.EqualTo(164));
        }

        [Test]
        public void BufferedMove_CancelledBeforeStarting_DoesNotSpend()
        {
            Call("OnEnable");
            Set("pending", MoveFactory.Kick());
            fighter.GetType().GetMethod("CancelInput").Invoke(fighter, null);
            fighter.GetType().GetMethod("BeginAttack", Fields).Invoke(fighter, new object[] { true });
            Assert.That(Stamina(), Is.EqualTo(GuardRules.MaxStamina));
        }

        [Test]
        public void Attack_WithoutEnoughStamina_IsRejectedWithoutSpending()
        {
            Call("OnEnable");
            Set("<Stamina>k__BackingField", 11f);
            bool accepted = (bool)fighter.GetType().GetMethod("Attack").Invoke(fighter, new object[] { MoveFactory.Punch() });
            Assert.That(accepted, Is.False);
            Assert.That(Get("pending"), Is.Null);
            Assert.That(Stamina(), Is.EqualTo(11));
        }

        [Test]
        public void Attack_RejectedByInactiveController_DoesNotSpend()
        {
            Call("OnEnable");
            bool accepted = (bool)fighter.GetType().GetMethod("Attack").Invoke(fighter, new object[] { MoveFactory.Kick() });
            Assert.That(accepted, Is.False);
            Assert.That(Get("pending"), Is.Null);
            Assert.That(Stamina(), Is.EqualTo(GuardRules.MaxStamina));
        }

        private float Stamina() => (float)fighter.GetType().GetProperty("Stamina").GetValue(fighter);

        private void PrepareStrikePoints()
        {
            Call("OnEnable");
            foreach (string jointName in new[] { "leftWrist", "rightWrist", "leftKnee", "rightKnee" })
            {
                var joint = new GameObject(jointName).transform;
                joint.SetParent(root.transform, false);
                controller.GetType().GetField(jointName, Fields).SetValue(controller, joint);
                if (jointName.EndsWith("Knee"))
                {
                    var tip = new GameObject("Tip").transform;
                    tip.SetParent(joint, false);
                }
            }
        }

        private int SubscriptionCount()
        {
            var callback = (Delegate)controller.GetType().GetField("SkillStarted", Fields).GetValue(controller);
            return callback == null ? 0 : callback.GetInvocationList().Count(item => ReferenceEquals(item.Target, fighter));
        }

        private void Set(string name, object value) { fighter.GetType().GetField(name, Fields).SetValue(fighter, value); }
        private object Get(string name) => fighter.GetType().GetField(name, Fields).GetValue(fighter);
        private void Call(string name) { fighter.GetType().GetMethod(name, Fields).Invoke(fighter, null); }
    }
}
