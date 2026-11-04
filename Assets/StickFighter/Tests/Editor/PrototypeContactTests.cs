using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class PrototypeContactTests
    {
        private GameObject root, obstacle;
        private Component controller;
        private BoxCollider2D target;
        private static readonly Vector2 Origin = new Vector2(1000f, 1000f);

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Contact query test");
            root.SetActive(false);
            controller = root.AddComponent(Type.GetType("StickmanController, Assembly-CSharp", true));
            obstacle = new GameObject("Thin opponent");
            obstacle.transform.position = Origin;
            target = obstacle.AddComponent<BoxCollider2D>();
            target.size = new Vector2(0.1f, 2f);
            Physics2D.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(obstacle);
        }

        [Test]
        public void Sweep_FastHandCrossingThinOpponent_FindsEntrySurface()
        {
            var args = new object[] { Origin + Vector2.left * 10f, Origin + Vector2.right * 10f,
                target, 0.16f, Vector2.zero, Vector2.zero };
            Assert.That(Query(args), Is.True);
            Assert.That(((Vector2)args[4]).x, Is.EqualTo(Origin.x - 0.21f).Within(0.005f));
            Assert.That(((Vector2)args[5]).x, Is.EqualTo(Origin.x - 0.05f).Within(0.005f));
        }

        [Test]
        public void Sweep_MotionEndingBeforeOpponent_DoesNotHit()
        {
            var args = new object[] { Origin + Vector2.left * 10f, Origin + Vector2.left,
                target, 0.16f, Vector2.zero, Vector2.zero };
            Assert.That(Query(args), Is.False);
        }

        [Test]
        public void Sweep_StationaryContactStillHits()
        {
            var point = Origin + Vector2.left * 0.1f;
            var args = new object[] { point, point, target, 0.16f, Vector2.zero, Vector2.zero };
            Assert.That(Query(args), Is.True);
        }

        [Test]
        public void Sweep_DisabledTargetCannotReportAFalseStationaryHit()
        {
            target.enabled = false;
            var point = Origin + Vector2.left * 10f;
            Assert.That(Query(new object[] { point, point, target, 0.16f, Vector2.zero, Vector2.zero }), Is.False);
        }

        [Test]
        public void Sweep_NonFiniteStrikeIsRejectedBeforeQueryingPhysics()
        {
            Assert.That(Query(new object[] { new Vector2(float.NaN, 0f), Origin, target, 0.16f,
                Vector2.zero, Vector2.zero }), Is.False);
        }

        private bool Query(object[] args) => (bool)controller.GetType()
            .GetMethod("TryHostedContact", BindingFlags.Instance | BindingFlags.Public).Invoke(controller, args);
    }
}
