using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StickFighter.Tests
{
    public sealed class MoveEditorDragTests
    {
        private GameObject root;
        private Component first, second;
        private int releases, drags, secondPresses;

        [SetUp]
        public void SetUp()
        {
            releases = drags = secondPresses = 0;
            root = new GameObject("Drag cancellation test");
            var type = Type.GetType("StickFighter.MoveEditorDrag, Assembly-CSharp", true);
            first = root.AddComponent(type);
            var other = new GameObject("Second handle");
            other.transform.SetParent(root.transform);
            second = other.AddComponent(type);
            type.GetField("Released").SetValue(first, (Action)(() => releases++));
            type.GetField("Dragged").SetValue(first, (Action<PointerEventData>)(_ => drags++));
            type.GetField("Pressed").SetValue(second, (Action<PointerEventData>)(_ => secondPresses++));
        }

        [TearDown]
        public void TearDown() { UnityEngine.Object.DestroyImmediate(root); }

        [Test]
        public void SecondPointerOnAnotherHandle_CancelsFirstAndCannotContinueDragging()
        {
            ((IPointerDownHandler)first).OnPointerDown(Pointer(1));
            ((IPointerDownHandler)second).OnPointerDown(Pointer(2));
            ((IDragHandler)first).OnDrag(Pointer(1));
            Assert.That(releases, Is.EqualTo(1));
            Assert.That(secondPresses, Is.Zero);
            Assert.That(drags, Is.Zero);
        }

        [Test]
        public void SecondPointerOnSameHandle_CancelsOnceAndAllowsFreshGesture()
        {
            ((IPointerDownHandler)first).OnPointerDown(Pointer(1));
            ((IPointerDownHandler)first).OnPointerDown(Pointer(2));
            ((IPointerUpHandler)first).OnPointerUp(Pointer(1));
            Assert.That(releases, Is.EqualTo(1));
            ((IPointerDownHandler)first).OnPointerDown(Pointer(3));
            ((IDragHandler)first).OnDrag(Pointer(3));
            Assert.That(drags, Is.EqualTo(1));
        }

        [Test]
        public void CancelThenDisable_ReleasesOnce()
        {
            ((IPointerDownHandler)first).OnPointerDown(Pointer(1));
            ((ICancelHandler)first).OnCancel(null);
            root.SetActive(false);
            Assert.That(releases, Is.EqualTo(1));
        }

        private static PointerEventData Pointer(int id) => new PointerEventData(null) { pointerId = id };
    }
}
