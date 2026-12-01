using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class ResponsiveLayoutTests
    {
        private RectTransform root;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Responsive layout test", typeof(RectTransform)).GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(1600, 900);
        }

        [TearDown]
        public void TearDown() { UnityEngine.Object.DestroyImmediate(root.gameObject); }

        [Test]
        public void RightMenu_PreservesReferenceLayoutAndRightInsetOnWidePhone()
        {
            var region = Region("Fight", 1038, 104, 498, 148);
            Vector3 before = region.position;
            Anchor(region);
            Assert.That(Vector3.Distance(region.position, before), Is.LessThan(.001f));
            root.sizeDelta = new Vector2(2340, 900);
            Assert.That(region.rect.size, Is.EqualTo(new Vector2(498, 148)));
            Assert.That(RightInset(region), Is.EqualTo(64).Within(.001f));
        }

        [Test]
        public void HomeMenu_KeepsRelatedButtonsTogetherOnTablet()
        {
            root.name = "Home";
            var first = Region("Fight", 1038, 104, 498, 148);
            var next = Region("Create", 1038, 274, 498, 118);
            Anchor(first); Anchor(next);
            root.sizeDelta = new Vector2(1600, 1200);
            Assert.That(first.localPosition.y - next.localPosition.y, Is.EqualTo(170).Within(.001f));
        }

        [Test]
        public void BottomSettings_StaysInsideBothInsetsOnTablet()
        {
            var region = Region("Settings", 1314, 780, 222, 76);
            Anchor(region);
            root.sizeDelta = new Vector2(1600, 1200);
            Assert.That(RightInset(region), Is.EqualTo(64).Within(.001f));
            Assert.That(region.localPosition.y + region.rect.yMin - root.rect.yMin, Is.EqualTo(44).Within(.001f));
        }

        [Test]
        public void FullWidthFloor_ExpandsWithoutScalingItsHeight()
        {
            var region = Region("Floor", 0, 647, 1600, 253);
            Anchor(region);
            root.sizeDelta = new Vector2(2340, 1200);
            Assert.That(region.rect.size, Is.EqualTo(new Vector2(2340, 253)));
            Assert.That(region.localPosition.y + region.rect.yMin, Is.EqualTo(root.rect.yMin).Within(.001f));
        }

        [Test]
        public void Arena_BackgroundRenderStretchesAcrossTheWholeScreen()
        {
            var region = Region("Physical Arena", 0, 0, 1600, 900);
            region.anchorMin = Vector2.zero;
            region.anchorMax = Vector2.one;
            region.offsetMin = region.offsetMax = Vector2.zero;
            Anchor(region);
            root.sizeDelta = new Vector2(2340, 1200);
            Assert.That(region.rect.size, Is.EqualTo(root.rect.size));
        }

        [TestCase(1600, 900)]
        [TestCase(2340, 900)]
        [TestCase(1600, 1200)]
        public void CombatButtons_WithExplicitAnchors_StayInsideBottomRight(float width, float height)
        {
            root.sizeDelta = new Vector2(width, height);
            for (int i = 0; i < 4; i++)
            {
                var button = Region(((char)('A' + i)).ToString(), 0, 0, 145, 110);
                button.anchorMin = button.anchorMax = button.pivot = new Vector2(1, 0);
                button.anchoredPosition = new Vector2(i % 2 == 0 ? -185 : -20, i < 2 ? 145 : 20);
                Vector3 before = button.localPosition;
                Anchor(button);
                Assert.That(button.anchorMin, Is.EqualTo(new Vector2(1, 0)));
                Assert.That(button.anchorMax, Is.EqualTo(new Vector2(1, 0)));
                Assert.That(Vector3.Distance(button.localPosition, before), Is.LessThan(.001f));
                Assert.That(RightInset(button), Is.GreaterThanOrEqualTo(20));
                Assert.That(button.localPosition.x + button.rect.xMin, Is.GreaterThanOrEqualTo(root.rect.xMin));
                Assert.That(button.localPosition.y + button.rect.yMin, Is.GreaterThanOrEqualTo(root.rect.yMin));
                Assert.That(button.localPosition.y + button.rect.yMax, Is.LessThanOrEqualTo(root.rect.yMax));
            }
        }

        [Test]
        public void BottomCenterControl_KeepsItsExplicitAnchorAndInset()
        {
            var control = Region("Set controls", 0, 0, 280, 50);
            control.anchorMin = control.anchorMax = control.pivot = new Vector2(.5f, 0);
            control.anchoredPosition = new Vector2(0, 15);
            Anchor(control);
            root.sizeDelta = new Vector2(2340, 1200);
            Assert.That(control.anchorMin, Is.EqualTo(new Vector2(.5f, 0)));
            Assert.That(control.anchoredPosition, Is.EqualTo(new Vector2(0, 15)));
            Assert.That(control.localPosition.y + control.rect.yMin - root.rect.yMin, Is.EqualTo(15).Within(.001f));
        }

        [Test]
        public void AnchoringTwice_PreservesAnAlreadyResponsiveRegion()
        {
            var region = Region("Fight", 1038, 104, 498, 148);
            Anchor(region);
            Vector3 before = region.localPosition;
            Anchor(region);
            Assert.That(Vector3.Distance(region.localPosition, before), Is.LessThan(.001f));
            Assert.That(RightInset(region), Is.EqualTo(64).Within(.001f));
        }

        private RectTransform Region(string name, float x, float y, float width, float height)
        {
            var region = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            region.SetParent(root, false);
            region.anchorMin = region.anchorMax = region.pivot = new Vector2(0, 1);
            region.anchoredPosition = new Vector2(x, -y);
            region.sizeDelta = new Vector2(width, height);
            return region;
        }

        private static void Anchor(RectTransform region)
        {
            Type.GetType("StickFighter.UIReview.UiReviewSafeArea, Assembly-CSharp", true)
                .GetMethod("AnchorRegion", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { region });
        }

        private float RightInset(RectTransform region) => root.rect.xMax - region.localPosition.x - region.rect.xMax;
    }
}
