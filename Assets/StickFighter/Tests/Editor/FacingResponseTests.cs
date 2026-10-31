using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class FacingResponseTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject root;
        private Component controller;
        private Transform visual, arm;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Facing response test");
            root.SetActive(false);
            controller = root.AddComponent(Type.GetType("StickmanController, Assembly-CSharp", true));
            visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            Set("visual", visual);
            foreach (string name in new[] { "hips", "waist", "chest", "neck", "leftArm", "rightArm",
                "leftElbow", "rightElbow", "leftLeg", "rightLeg", "leftKnee", "rightKnee", "leftWrist", "rightWrist" })
            {
                var joint = new GameObject(name).transform;
                joint.SetParent(visual, false);
                joint.localRotation = Quaternion.Euler(0, 0, 90);
                Set(name, joint);
                if (name == "rightArm") arm = joint;
            }
            Set("stepping", true);
            Set("stepTime", .5f);
            Set("stepDuration", 1f);
            Set("landingPending", true);
            Set("landingTime", .2f);
        }

        [TearDown]
        public void TearDown() { UnityEngine.Object.DestroyImmediate(root); }

        [TestCase(-1f, 1f, true)]
        [TestCase(1f, -1f, true)]
        [TestCase(-1f, 1f, false)]
        [TestCase(1f, -1f, false)]
        public void ReverseInput_TurnsOnFirstUpdateDespiteOldVelocityAndMidStride(float facing, float input, bool grounded)
        {
            visual.localScale = new Vector3(facing, 1, 1);
            var body = root.GetComponent<Rigidbody2D>();
            body.linearVelocity = new Vector2(facing * 6, 2);
            Vector3 position = root.transform.position;
            Set("move", input);
            Set("grounded", grounded);
            Tick();
            Assert.That(visual.localScale.x, Is.EqualTo(input));
            Assert.That(body.linearVelocity, Is.EqualTo(new Vector2(facing * 6, 2)));
            Assert.That(root.transform.position, Is.EqualTo(position));
        }

        [Test]
        public void HeldDirection_WaitsForProtectedAttackThenTurnsWithoutAnotherPress()
        {
            visual.localScale = new Vector3(-1, 1, 1);
            Set("move", 1f);
            Set("actionTime", .3f);
            Tick();
            Assert.That(visual.localScale.x, Is.EqualTo(-1));
            Set("actionTime", 0f);
            Tick();
            Assert.That(visual.localScale.x, Is.EqualTo(1));
        }

        [TestCase(0f)]
        [TestCase(.005f)]
        public void NeutralInput_DoesNotChangeFacing(float input)
        {
            visual.localScale = new Vector3(-1, 1, 1);
            Set("move", input);
            Tick();
            Assert.That(visual.localScale.x, Is.EqualTo(-1));
        }

        [Test]
        public void SustainedDirection_DoesNotMirrorJointsRepeatedly()
        {
            visual.localScale = new Vector3(-1, 1, 1);
            Set("move", 1f);
            Tick();
            Quaternion rotation = arm.localRotation;
            Assert.That(Mathf.DeltaAngle(arm.localEulerAngles.z, -90), Is.EqualTo(0).Within(.01f));
            Tick();
            Assert.That(Quaternion.Angle(arm.localRotation, rotation), Is.LessThan(.01f));
        }

        private void Set(string name, object value) { controller.GetType().GetField(name, Fields).SetValue(controller, value); }
        private void Tick() { controller.GetType().GetMethod("UpdateFacing", Fields).Invoke(controller, new object[] { 1f / 60f }); }
    }
}
