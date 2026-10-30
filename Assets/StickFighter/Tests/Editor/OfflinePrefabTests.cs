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
            Assert.That(fields.FindProperty("moveSpeed").floatValue, Is.EqualTo(6f));
            Assert.That(fields.FindProperty("jumpSpeed").floatValue, Is.EqualTo(11f));
        }

        [Test]
        public void OfflineScene_HasSingleCanvasAndLegacySceneIsolation()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/StickFighter/Scenes/OfflineGame.unity");
            try
            {
                int canvases = 0;
                bool isolated = false;
                foreach (var root in scene.GetRootGameObjects())
                {
                    canvases += root.GetComponentsInChildren<Canvas>(true).Length;
                    isolated |= root.GetComponent("OfflineSceneIsolation") != null;
                }
                Assert.That(canvases, Is.EqualTo(1));
                Assert.That(isolated, Is.True);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
