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
        public void Arena_FillsSpaceBetweenHeaderAndControls()
        {
            var region = Region("Physical Arena", 0, 210, 1600, 432);
            Anchor(region);
            root.sizeDelta = new Vector2(2340, 1200);
            Assert.That(region.rect.size, Is.EqualTo(new Vector2(2340, 732)));
            Assert.That(root.rect.yMax - region.localPosition.y - region.rect.yMax, Is.EqualTo(210).Within(.001f));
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
