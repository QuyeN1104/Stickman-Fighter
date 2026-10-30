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

        private void Apply()
        {
            fitter.GetType().GetMethod("ApplyLayout").Invoke(fitter, new object[]
            {
                new Rect(96, 30, 2220, 1050), new Vector2(2340, 1080)
            });
        }
    }
}
