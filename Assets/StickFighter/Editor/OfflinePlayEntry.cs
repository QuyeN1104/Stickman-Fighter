using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace StickFighter.Editor
{
    public static class OfflinePlayEntry
    {
        [InitializeOnLoadMethod]
        private static void ConfigureDefault()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.playModeStartScene == null)
                    UseOfflineGame();
            };
        }

        [MenuItem("Tools/Stick Fighter/Offline/Use offline game for Play")]
        public static void UseOfflineGame()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(OfflineGameBuilder.ScenePath);
            if (scene != null) EditorSceneManager.playModeStartScene = scene;
        }

        [MenuItem("Tools/Stick Fighter/Offline/Use active scene for Play")]
        private static void UseActiveScene()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneManager.GetActiveScene().path);
            if (scene != null) EditorSceneManager.playModeStartScene = scene;
        }
    }
}
