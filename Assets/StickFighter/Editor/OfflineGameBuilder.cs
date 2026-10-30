using System;
using System.Collections.Generic;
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
        public const string ScenePath = "Assets/StickFighter/Scenes/OfflineGame.unity";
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

        [MenuItem("Tools/Stick Fighter/Offline/Build game scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Author the offline scene in Edit Mode.");
            var existing = SceneManager.GetSceneByPath(ScenePath);
            if (existing.IsValid())
            {
                if (existing.isDirty) throw new InvalidOperationException("Save or discard edits to OfflineGame first.");
                EditorSceneManager.CloseScene(existing, true);
            }
            Directory.CreateDirectory("Assets/StickFighter/Scenes");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrototypePath) == null) RefreshPrototype();
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var root = new GameObject("Offline Game");
                root.AddComponent<OfflineSceneIsolation>();
                var game = root.AddComponent<OfflineGameController>();
                var canvasObject = new GameObject("Offline Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1600, 900);
                scaler.matchWidthOrHeight = .5f;
                var safe = Rect(canvasObject.transform, "Safe Area", Vector2.zero, Vector2.zero);
                safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one;
                safe.offsetMin = safe.offsetMax = Vector2.zero;
                var design = Rect(safe, "Design Frame", new Vector2(1600, 900), Vector2.zero);
                design.anchorMin = design.anchorMax = design.pivot = new Vector2(.5f, .5f);
                safe.gameObject.AddComponent<UiReviewSafeArea>().Configure(design);
                string[] ids = { "Home", "FightModes", "Templates", "SimpleEditor", "Library", "Training", "Battle", "Settings",
                    "Pause", "Results", "SaveDialog", "UnsavedDialog", "Unavailable", "Ready", "Defeat", "SaveError", "EmptyLibrary" };
                var screens = new List<GameObject>();
                foreach (string id in ids)
                {
                    string path = "Assets/UIReview/Prefabs/" + id + ".prefab";
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null) throw new FileNotFoundException("Approved screen is missing.", path);
                    var screen = (GameObject)PrefabUtility.InstantiatePrefab(prefab, design);
                    PrefabUtility.UnpackPrefabInstance(screen, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    screen.name = id;
                    foreach (var link in screen.GetComponentsInChildren<UiReviewLink>(true))
                    {
                        string destination = new SerializedObject(link).FindProperty("destination").stringValue;
                        link.gameObject.AddComponent<OfflineRoute>().Configure(destination);
                        UnityEngine.Object.DestroyImmediate(link);
                    }
                    foreach (var button in screen.GetComponentsInChildren<Button>(true))
                        button.onClick = new Button.ButtonClickedEvent();
                    foreach (var label in screen.GetComponentsInChildren<TextMeshProUGUI>(true)) label.richText = false;
                    screen.SetActive(id == "Home");
                    screens.Add(screen);
                }
                var notice = Rect(design, "Status Notice", new Vector2(1000, 84), new Vector2(300, -12));
                var noticeImage = notice.gameObject.AddComponent<Image>();
                noticeImage.color = new Color(.024f, .114f, .286f, .96f);
                noticeImage.raycastTarget = false;
                var textRect = Rect(notice, "Status Text", new Vector2(956, 76), new Vector2(22, -4));
                var text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
                text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                text.fontSize = 25;
                text.alignment = TextAlignmentOptions.Center;
                text.color = Color.white;
                text.richText = false;
                text.raycastTarget = false;
                notice.gameObject.SetActive(false);
                var world = new GameObject("Offline Arena");
                var shape = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UIReview/Art/Rounded.png");
                Floor(world.transform, "Ground", new Vector2(0, -.18f), new Vector2(20, .36f), shape);
                Floor(world.transform, "Left Boundary", new Vector2(-7.3f, 2), new Vector2(.4f, 5), shape);
                Floor(world.transform, "Right Boundary", new Vector2(7.3f, 2), new Vector2(.4f, 5), shape);
                var cameraObject = new GameObject("Arena Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.transform.SetParent(world.transform, false);
                cameraObject.transform.position = new Vector3(0, 1.9f, -10);
                var camera = cameraObject.GetComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 1.95f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.69f, .96f, .96f);
                camera.cullingMask = (1 << 0) | (1 << 8);
                world.SetActive(false);
                // A menu still needs an enabled listener while the arena is inactive.
                UnityEngine.Object.DestroyImmediate(cameraObject.GetComponent<AudioListener>());
                root.AddComponent<AudioListener>();
                new GameObject("Offline EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule))
                    .GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                var circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UIReview/Art/Circle.png");
                game.Configure(screens.ToArray(), world.transform, camera, shape, circle,
                    AssetDatabase.LoadAssetAtPath<GameObject>(PrototypePath), text);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save offline scene.");
                AssetDatabase.SaveAssets();
                OfflinePlayEntry.UseOfflineGame();
            }
            finally
            {
                if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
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
