using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class OfflineMenuCameraTests
    {
        [Test]
        public void MenuCamera_RendersToCanvasDisplayWithoutShowingWorldOrCreatingDuplicates()
        {
            var root = new GameObject("Menu camera test", typeof(RectTransform));
            root.SetActive(false);
            try
            {
                var canvas = root.AddComponent<Canvas>();
                canvas.targetDisplay = 1;
                var type = Type.GetType("StickFighter.OfflineGameController, Assembly-CSharp", true);
                var game = root.AddComponent(type);
                var initialize = type.GetMethod("EnsureDisplayCamera", BindingFlags.Instance | BindingFlags.NonPublic);
                initialize.Invoke(game, null);
                initialize.Invoke(game, null);
                var cameras = root.GetComponentsInChildren<Camera>(true);
                Assert.That(cameras.Length, Is.EqualTo(1));
                Assert.That(cameras[0].targetTexture, Is.Null);
                Assert.That(cameras[0].targetDisplay, Is.EqualTo(canvas.targetDisplay));
                Assert.That(cameras[0].cullingMask, Is.Zero);
                Assert.That(cameras[0].clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
                Assert.That(cameras[0].enabled, Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
