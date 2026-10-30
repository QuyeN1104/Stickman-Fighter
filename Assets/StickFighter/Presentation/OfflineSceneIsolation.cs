using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StickFighter
{
    [DefaultExecutionOrder(-10000)]
    public sealed class OfflineSceneIsolation : MonoBehaviour
    {
        private readonly List<GameObject> suspended = new List<GameObject>();
        private bool quitting;

        private void Awake()
        {
            // Only the existing UI scene owns the running game; the old OfflineGame scene is archived.
            if (gameObject.scene.path != "Assets/UIReview/Scenes/UIReview.unity") return;
            for (int i = 0; i < SceneManager.sceneCount; i++) Suspend(SceneManager.GetSceneAt(i));
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Suspend(scene); }

        private void Suspend(Scene scene)
        {
            if (scene == gameObject.scene || !scene.isLoaded) return;
            var roots = scene.GetRootGameObjects();
            bool legacy = scene.path == "Assets/UIReview/Scenes/UIReview.unity"
                || scene.path == "Assets/Scenes/StickmanPrototype.unity"
                || scene.path == "Assets/StickFighter/Scenes/OfflineGame.unity";
            foreach (var root in roots)
                legacy |= root.GetComponentInChildren<UIReview.UiReviewController>(true) != null
                    || root.GetComponentInChildren<StickmanController>(true) != null;
            if (!legacy) return;
            // Preserve additive authoring scenes; suppress their mock UI, input and camera only while the game owns the screen.
            foreach (var root in roots)
            {
                if (!root.activeSelf) continue;
                suspended.Add(root);
                root.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (quitting) return;
            foreach (var root in suspended) if (root != null) root.SetActive(true);
        }

        private void OnApplicationQuit() { quitting = true; }
    }
}
