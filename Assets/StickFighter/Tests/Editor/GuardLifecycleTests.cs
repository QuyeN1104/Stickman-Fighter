using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class GuardLifecycleTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject root;
        private Component fighter, controller;
        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Guard lifecycle"); root.SetActive(false);
            fighter = root.AddComponent(Type.GetType("StickFighter.PrototypeFighter, Assembly-CSharp", true));
            controller = root.GetComponent("StickmanController");
            Call("OnEnable");
        }
        [TearDown]
        public void TearDown() { Call("OnDisable"); UnityEngine.Object.DestroyImmediate(root); }
        [Test]
        public void Hold_ChargesEntryOnceAndReleaseDoesNotRefundStamina()
        {
            Hold(true);
            float remaining = Stamina();
            Assert.That(remaining, Is.InRange(0f, GuardRules.MaxStamina - .01f));
            Assert.That(Guarding(), Is.True);
            Hold(true);
            Assert.That(Stamina(), Is.EqualTo(remaining));
            Hold(false);
            Assert.That(Guarding(), Is.False);
            Assert.That(Stamina(), Is.EqualTo(remaining));
        }
        [Test]
        public void CancelAndReset_ClearGuardButOnlyResetRestoresStamina()
        {
            Hold(true);
            float remaining = Stamina();
            Call("CancelInput");
            Assert.That(Guarding(), Is.False);
            Assert.That(Stamina(), Is.EqualTo(remaining));
            Set("rig", Array.Empty<Transform>()); Set("restPositions", Array.Empty<Vector3>());
            Set("restScales", Array.Empty<Vector3>()); Set("restRotations", Array.Empty<Quaternion>());
            Call("ResetFighter");
            Assert.That(Stamina(), Is.EqualTo(GuardRules.MaxStamina));
            Assert.That(controller.GetType().GetProperty("HostedGuarding").GetValue(controller), Is.False);
        }
        [Test]
        public void InsufficientStamina_DoesNotEnterGuard()
        {
            Set("<Stamina>k__BackingField", 0f);
            Hold(true);
            Assert.That(Guarding(), Is.False);
            Assert.That(Stamina(), Is.Zero);
        }
        [Test]
        public void HeldDirectionChange_ReplacesTheGuardBeforeAnyAnimationUpdate()
        {
            Hold(true);
            var next = MoveFactory.Guard(SkillGesture.Up);
            fighter.GetType().GetMethod("SetGuardHeld").Invoke(fighter, new object[] { true, next });
            Assert.That(fighter.GetType().GetProperty("ActiveGuardName").GetValue(fighter), Is.EqualTo(next.name));
            Assert.That(Guarding(), Is.True);
            Assert.That(fighter.GetType().GetProperty("GuardStaminaBlocked").GetValue(fighter), Is.False);
            float afterSwitch = Stamina();
            fighter.GetType().GetMethod("SetGuardHeld").Invoke(fighter, new object[] { true, next });
            Assert.That(Stamina(), Is.EqualTo(afterSwitch));
        }

        [Test]
        public void UnaffordableDirection_PreservesGuardAndReportsWhy_ThenNewInputRetriesImmediately()
        {
            Hold(true);
            string original = (string)fighter.GetType().GetProperty("ActiveGuardName").GetValue(fighter);
            Set("<Stamina>k__BackingField", 0f);
            fighter.GetType().GetMethod("SetGuardHeld").Invoke(fighter, new object[] { true, MoveFactory.Guard(SkillGesture.Up) });
            Assert.That(fighter.GetType().GetProperty("ActiveGuardName").GetValue(fighter), Is.EqualTo(original));
            Assert.That(fighter.GetType().GetProperty("GuardStaminaBlocked").GetValue(fighter), Is.True);
            Set("<Stamina>k__BackingField", GuardRules.MaxStamina);
            var next = MoveFactory.Guard(SkillGesture.Left);
            fighter.GetType().GetMethod("SetGuardHeld").Invoke(fighter, new object[] { true, next });
            Assert.That(fighter.GetType().GetProperty("ActiveGuardName").GetValue(fighter), Is.EqualTo(next.name));
            Assert.That(fighter.GetType().GetProperty("GuardStaminaBlocked").GetValue(fighter), Is.False);
        }

        private void Hold(bool held) { fighter.GetType().GetMethod("SetGuardHeld").Invoke(fighter, new object[] { held, MoveFactory.Guard() }); }
        private float Stamina() => (float)fighter.GetType().GetProperty("Stamina").GetValue(fighter);
        private bool Guarding() => (bool)fighter.GetType().GetProperty("IsGuarding").GetValue(fighter);
        private void Set(string name, object value) { fighter.GetType().GetField(name, Fields).SetValue(fighter, value); }
        private void Call(string name) { fighter.GetType().GetMethod(name, Fields).Invoke(fighter, null); }
    }
}
