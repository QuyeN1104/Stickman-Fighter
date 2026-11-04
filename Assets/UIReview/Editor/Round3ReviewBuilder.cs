using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StickFighter.UIReview.Editor
{
    public static class Round3ReviewBuilder
    {
        private const string ScenePath = "Assets/UIReview/Scenes/Round3Review.unity";

        [MenuItem("Tools/Stick Fighter/UI Review/Open Round 3 Preview")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath)) { EditorSceneManager.OpenScene(ScenePath); return; }
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UIReview/Art/Rounded.png");
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UIReview/Art/Circle.png");
            if (font == null || rounded == null || circle == null)
                throw new System.InvalidOperationException("The existing UI font and shape assets are required.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Round 3 UI Review");
            var preview = root.AddComponent<Round3UiReview>();
            preview.Configure(font, rounded, circle);
            preview.Build();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = root;
        }
    }
}
