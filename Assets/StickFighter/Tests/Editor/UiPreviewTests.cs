using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StickFighter.Tests
{
    public sealed class UiPreviewTests
    {
        private Scene scene;
        private MonoBehaviour fitter;
        private RectTransform content, home;
        private Vector2 originalSize, originalHomeSize;

        [SetUp]
        public void SetUp()
        {
            scene = EditorSceneManager.OpenPreviewScene("Assets/UIReview/Scenes/UIReview.unity");
            fitter = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
                .Single(component => component != null && component.GetType().Name == "UiReviewSafeArea");
            var canvas = fitter.GetComponentInParent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.GetComponent<UnityEngine.UI.CanvasScaler>().enabled = false;
            canvas.GetComponent<RectTransform>().sizeDelta = new Vector2(1600, 900);
            content = (RectTransform)fitter.transform.Find("Design Frame");
            home = (RectTransform)content.Find("Home");
            originalSize = content.sizeDelta;
            originalHomeSize = home.sizeDelta;
        }

        [TearDown]
        public void TearDown() { EditorSceneManager.ClosePreviewScene(scene); }

        [Test]
        public void DisablePreview_RestoresAuthoredRectsAndBackgrounds()
        {
            var image = home.GetComponent<UnityEngine.UI.Image>();
            bool originalEnabled = image.enabled;
            Apply();
            Assert.That(image.enabled, Is.False);
            Assert.That(home.anchorMin, Is.EqualTo(Vector2.zero));
            fitter.enabled = false;
            Assert.That(content.sizeDelta, Is.EqualTo(originalSize));
            Assert.That(home.sizeDelta, Is.EqualTo(originalHomeSize));
            Assert.That(home.anchorMin, Is.EqualTo(Vector2.one * .5f));
            Assert.That(image.enabled, Is.EqualTo(originalEnabled));
        }

        [Test]
        public void RepeatedPreview_UsesOneTemporaryAtmosphereAndDoesNotStartGameplay()
        {
            Apply(); Apply();
            var backdrop = fitter.GetComponentInParent<Canvas>().transform.Find("Viewport Background");
            Assert.That(backdrop.childCount, Is.EqualTo(1));
            Assert.That(backdrop.GetChild(0).gameObject.hideFlags & HideFlags.DontSave, Is.EqualTo(HideFlags.DontSave));
            Assert.That(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<AudioSource>(true)), Is.Empty);
            fitter.enabled = false;
            Assert.That(backdrop.childCount, Is.Zero);
        }

        [Test]
        public void UnchangedViewport_DoesNotRewritePreviewGeometry()
        {
            Apply();
            content.hasChanged = false;
            ((RectTransform)fitter.transform).hasChanged = false;
            Apply();
            Assert.That(content.hasChanged, Is.False);
            Assert.That(((RectTransform)fitter.transform).hasChanged, Is.False);
        }

        [Test]
        public void ParentResize_RefitsEvenWhenDeviceDimensionsStayTheSame()
        {
            Apply();
            var canvasRect = fitter.GetComponentInParent<Canvas>().GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(2000, 900);
            Apply();
            var safe = (RectTransform)fitter.transform;
            Assert.That(content.rect.width * content.localScale.x, Is.EqualTo(safe.rect.width).Within(.01f));
            Assert.That(content.rect.height * content.localScale.y, Is.EqualTo(safe.rect.height).Within(.01f));
        }

        [Test]
        public void EmptySafeArea_DoesNotCollapseOrInitializePreview()
        {
            fitter.GetType().GetMethod("ApplyLayout").Invoke(fitter, new object[]
            {
                Rect.zero, new Vector2(2340, 1080)
            });
            Assert.That(content.sizeDelta, Is.EqualTo(originalSize));
            Assert.That(home.GetComponent<UnityEngine.UI.Image>().enabled, Is.True);
        }

        private void Apply()
        {
            fitter.GetType().GetMethod("ApplyLayout").Invoke(fitter, new object[]
            {
                new Rect(96, 30, 2220, 1050), new Vector2(2340, 1080)
            });
        }
    }
}
