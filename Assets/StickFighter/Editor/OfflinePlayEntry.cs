using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace StickFighter.Editor
{
    public static class OfflinePlayEntry
    {
        [InitializeOnLoadMethod]
        private static void ClearLegacyOverride()
        {
            EditorApplication.delayCall += () =>
            {
                var scene = EditorSceneManager.playModeStartScene;
                if (!EditorApplication.isPlayingOrWillChangePlaymode && scene != null
                    && AssetDatabase.GetAssetPath(scene) == OfflineGameBuilder.LegacyScenePath)
                    EditorSceneManager.playModeStartScene = null;
            };
        }

        [MenuItem("Tools/Stick Fighter/Offline/Use open scenes for Play")]
        public static void UseOpenScenes()
        {
            EditorSceneManager.playModeStartScene = null;
        }

        [MenuItem("Tools/Stick Fighter/Offline/Use active scene for Play")]
        private static void UseActiveScene()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneManager.GetActiveScene().path);
            if (scene != null) EditorSceneManager.playModeStartScene = scene;
        }
    }
}
