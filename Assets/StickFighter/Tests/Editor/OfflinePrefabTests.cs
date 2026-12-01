using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class OfflinePrefabTests
    {
        [Test]
        public void OfflineFighter_ReusesSingleBodyPrototypeWithoutStandaloneHud()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/StickFighter/Content/PrototypeFighter.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponentsInChildren<Rigidbody2D>(true).Length, Is.EqualTo(1));
            Assert.That(prefab.GetComponentsInChildren<HingeJoint2D>(true), Is.Empty);
            Assert.That(prefab.GetComponentsInChildren<Canvas>(true), Is.Empty);
            var controller = prefab.GetComponent("StickmanController");
            Assert.That(controller, Is.Not.Null);
            var fields = new SerializedObject(controller);
            Assert.That(fields.FindProperty("externalControl").boolValue, Is.True);
            Assert.That(fields.FindProperty("moveSpeed").floatValue, Is.EqualTo(2.4f));
            Assert.That(fields.FindProperty("jumpSpeed").floatValue, Is.EqualTo(11f));
        }

        [TestCase("block", .15f, .35f)]
        [TestCase("ko", .40f, .70f)]
        [TestCase("hit", .15f, .25f)]
        [TestCase("strongpunch", .25f, .40f)]
        [TestCase("stronghit", .25f, .40f)]
        public void CombatCue_LoadsAsASeparateClip(string name, float minLength, float maxLength)
        {
            var clip = Resources.Load<AudioClip>("StickFighterAudio/" + name);
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip, Is.Not.SameAs(Resources.Load<AudioClip>("StickFighterAudio/swing")));
            Assert.That(clip.length, Is.InRange(minLength, maxLength));
        }

        [Test]
        public void ExistingUiScene_OwnsOneOverlayCanvasAndOpaqueViewport()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/UIReview/Scenes/UIReview.unity");
            try
            {
                int canvases = 0;
                bool isolated = false;
                Canvas canvas = null;
                Camera arenaCamera = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    canvases += root.GetComponentsInChildren<Canvas>(true).Length;
                    isolated |= root.GetComponent("OfflineSceneIsolation") != null;
                    if (root.GetComponent<Canvas>() != null) canvas = root.GetComponent<Canvas>();
                    foreach (var camera in root.GetComponentsInChildren<Camera>(true))
                        if (camera.name == "Arena Camera") arenaCamera = camera;
                }
                Assert.That(canvases, Is.EqualTo(1));
                Assert.That(isolated, Is.True);
                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                Assert.That(canvas.GetComponent("OfflineGameController"), Is.Not.Null);
                var review = canvas.GetComponent("UiReviewController") as Behaviour;
                Assert.That(review.enabled, Is.False);
                var backdrop = canvas.transform.Find("Viewport Background") as RectTransform;
                Assert.That(backdrop, Is.Not.Null);
                Assert.That(backdrop.anchorMin, Is.EqualTo(Vector2.zero));
                Assert.That(backdrop.anchorMax, Is.EqualTo(Vector2.one));
                var image = new SerializedObject(backdrop.GetComponent("Image"));
                Assert.That(image.FindProperty("m_Color").colorValue.a, Is.EqualTo(1f));
                var scaler = new SerializedObject(canvas.GetComponent("CanvasScaler"));
                var mode = scaler.FindProperty("m_ScreenMatchMode");
                Assert.That(mode.enumDisplayNames[mode.enumValueIndex], Is.EqualTo("Expand"));
                Assert.That(arenaCamera, Is.Not.Null);
                Assert.That(arenaCamera.orthographic, Is.True);
                Assert.That(arenaCamera.orthographicSize, Is.EqualTo(2.55f));
                Assert.That(arenaCamera.transform.position.y - arenaCamera.orthographicSize,
                    Is.EqualTo(-.05f).Within(.001f));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
