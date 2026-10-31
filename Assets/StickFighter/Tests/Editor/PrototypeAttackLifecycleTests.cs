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
            Assert.That(fighter.GetType().GetProperty("Health").GetValue(fighter), Is.EqualTo(100));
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

        private int SubscriptionCount()
        {
            var callback = (Delegate)controller.GetType().GetField("SkillStarted", Fields).GetValue(controller);
            return callback == null ? 0 : callback.GetInvocationList().Count(item => item.Target == fighter);
        }

        private void Set(string name, object value) { fighter.GetType().GetField(name, Fields).SetValue(fighter, value); }
        private object Get(string name) => fighter.GetType().GetField(name, Fields).GetValue(fighter);
        private void Call(string name) { fighter.GetType().GetMethod(name, Fields).Invoke(fighter, null); }
    }
}
