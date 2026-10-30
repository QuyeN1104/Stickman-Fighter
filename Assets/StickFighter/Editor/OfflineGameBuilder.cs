using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using StickFighter.UIReview;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StickFighter.Editor
{
    public static class OfflineGameBuilder
    {
        public const string ScenePath = "Assets/UIReview/Scenes/UIReview.unity";
        public const string LegacyScenePath = "Assets/StickFighter/Scenes/OfflineGame.unity";
        private const string PrototypePath = "Assets/StickFighter/Content/PrototypeFighter.prefab";

        [MenuItem("Tools/Stick Fighter/Offline/Refresh fighter from StickmanPrototype")]
        public static void RefreshPrototype()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
            Directory.CreateDirectory("Assets/StickFighter/Content");
            var source = EditorSceneManager.OpenPreviewScene("Assets/Scenes/StickmanPrototype.unity");
            try
            {
                StickmanController original = null;
                foreach (var root in source.GetRootGameObjects())
                    if (root.GetComponentInChildren<StickmanController>(true) != null)
                        original = root.GetComponentInChildren<StickmanController>(true);
                if (original == null) throw new InvalidOperationException("StickmanPrototype has no existing controller to reuse.");
                var copy = UnityEngine.Object.Instantiate(original.gameObject);
                SceneManager.MoveGameObjectToScene(copy, source);
                copy.name = "PrototypeFighter";
                var settings = new SerializedObject(copy.GetComponent<StickmanController>());
                settings.FindProperty("externalControl").boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
                copy.AddComponent<PrototypeFighter>();
                const string materialPath = "Assets/StickFighter/Content/PrototypeNoFriction.physicsMaterial2D";
                var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(materialPath);
                if (material == null)
                {
                    var originalMaterial = copy.GetComponent<CapsuleCollider2D>().sharedMaterial;
                    material = originalMaterial != null ? UnityEngine.Object.Instantiate(originalMaterial) : new PhysicsMaterial2D();
                    material.name = "Prototype No Friction";
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                copy.GetComponent<CapsuleCollider2D>().sharedMaterial = material;
                PrefabUtility.SaveAsPrefabAsset(copy, PrototypePath);
                UnityEngine.Object.DestroyImmediate(copy);
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(source); }
        }

        [MenuItem("Tools/Stick Fighter/Offline/Connect gameplay to existing UI scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Configure scenes in Edit Mode.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrototypePath) == null) RefreshPrototype();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var canvas = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Canvas>(true)).Single();
            var design = canvas.transform.Find("Safe Area/Design Frame") as RectTransform;
            if (design == null) throw new InvalidOperationException("The existing UI Design Frame is missing.");
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                canvas.transform.localScale = Vector3.one;
                var scaler = canvas.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1600, 900);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                var safe = (RectTransform)design.parent;
                safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one;
                safe.offsetMin = safe.offsetMax = Vector2.zero; safe.localScale = Vector3.one;
                design.anchorMin = design.anchorMax = design.pivot = Vector2.one * .5f;
                design.sizeDelta = new Vector2(1600, 900); design.anchoredPosition = Vector2.zero;
                design.localScale = Vector3.one;
                safe.GetComponent<UiReviewSafeArea>().Configure(design);
                var backdrop = canvas.transform.Find("Viewport Background") as RectTransform;
                if (backdrop == null) backdrop = Rect(canvas.transform, "Viewport Background", Vector2.zero, Vector2.zero);
                backdrop.anchorMin = Vector2.zero; backdrop.anchorMax = Vector2.one;
                backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
                backdrop.SetAsFirstSibling();
                var fill = backdrop.GetComponent<Image>() ?? backdrop.gameObject.AddComponent<Image>();
                fill.color = new Color(0.106f, .831f, .890f, 1f); fill.raycastTarget = false;
                var review = canvas.GetComponent<UiReviewController>();
                if (review != null) review.enabled = false;
                var game = canvas.GetComponent<OfflineGameController>() ?? canvas.gameObject.AddComponent<OfflineGameController>();
                game.enabled = true;
                if (canvas.GetComponent<OfflineSceneIsolation>() == null) canvas.gameObject.AddComponent<OfflineSceneIsolation>();
                if (canvas.GetComponent<AudioListener>() == null) canvas.gameObject.AddComponent<AudioListener>();
                var screens = new List<GameObject>();
                foreach (string id in StickFighter.UIReview.Editor.UiReviewBuilder.ScreenIds)
                {
                    var screen = design.Find(id);
                    if (screen == null) throw new InvalidOperationException("Existing UI screen is missing: " + id);
                    screens.Add(screen.gameObject);
                    screen.gameObject.SetActive(id == "Home");
                }
                var toast = design.Find("Preview Toast");
                if (toast == null) throw new InvalidOperationException("Existing status label is missing.");
                var label = toast.GetComponentInChildren<TextMeshProUGUI>(true);
                toast.gameObject.SetActive(false); label.richText = false;
                var world = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Offline Arena");
                var shape = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UIReview/Art/Rounded.png");
                if (world == null)
                {
                    world = new GameObject("Offline Arena");
                    Floor(world.transform, "Ground", new Vector2(0, -.18f), new Vector2(20, .36f), shape);
                    Floor(world.transform, "Left Boundary", new Vector2(-7.3f, 2), new Vector2(.4f, 5), shape);
                    Floor(world.transform, "Right Boundary", new Vector2(7.3f, 2), new Vector2(.4f, 5), shape);
                    var cameraObject = new GameObject("Arena Camera", typeof(Camera));
                    cameraObject.transform.SetParent(world.transform, false);
                    cameraObject.transform.position = new Vector3(0, 1.9f, -10);
                    var camera = cameraObject.GetComponent<Camera>();
                    camera.orthographic = true; camera.orthographicSize = 1.95f;
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = new Color(.69f, .96f, .96f);
                    camera.cullingMask = (1 << 0) | (1 << 8);
                }
                var arenaCamera = world.GetComponentInChildren<Camera>(true);
                foreach (var camera in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>(true)))
                {
                    if (camera == arenaCamera) continue;
                    camera.enabled = true;
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = fill.color;
                    camera.cullingMask = 0;
                    camera.depth = -100;
                }
                world.SetActive(false);
                var circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UIReview/Art/Circle.png");
                game.Configure(screens.ToArray(), world.transform, arenaCamera, shape, circle,
                    AssetDatabase.LoadAssetAtPath<GameObject>(PrototypePath), label);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save UI scene integration.");
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                    .Concat(EditorBuildSettings.scenes.Where(item => item.path != ScenePath && item.path != LegacyScenePath)).ToArray();
                OfflinePlayEntry.UseOpenScenes();
            }
            finally
            {
                if (previous.IsValid()) SceneManager.SetActiveScene(previous);
            }
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 5;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private static void Floor(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite)
        {
            var floor = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D));
            floor.transform.SetParent(parent, false);
            floor.transform.position = position;
            floor.layer = 8;
            floor.GetComponent<BoxCollider2D>().size = size;
            var renderer = floor.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size;
            renderer.color = new Color(.03f, .50f, .61f);
        }
    }
}
