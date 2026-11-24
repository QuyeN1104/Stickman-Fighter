using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace StickFighter.UIReview.Editor
{
    public static class UiReviewBuilder
    {
        public const string ScenePath = "Assets/UIReview/Scenes/UIReview.unity";
        private const string PrefabPath = "Assets/UIReview/Prefabs";
        private const string CapturePath = "output/ui-review";
        public static readonly string[] ScreenIds =
        {
            "Home", "FightModes", "Templates", "SimpleEditor", "AdvancedEditor", "Library",
            "Training", "Battle", "Settings", "Pause", "Results", "SaveDialog", "UnsavedDialog", "Unavailable",
            "Ready", "Defeat", "SaveError", "EmptyLibrary", "Achievements", "Shop"
        };

        [MenuItem("Tools/Stick Fighter/UI Review/Build review assets")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("UI assets are authored in Edit Mode only.");
            if (File.Exists(ScenePath))
            {
                var inspection = EditorSceneManager.OpenPreviewScene(ScenePath);
                try
                {
                    foreach (var root in inspection.GetRootGameObjects())
                        if (root.GetComponentInChildren<OfflineGameController>(true) != null)
                            throw new InvalidOperationException("UIReview is now the game scene. Update its existing prefabs or use Connect gameplay to existing UI scene; rebuilding the mockup would replace the game integration.");
                }
                finally { EditorSceneManager.ClosePreviewScene(inspection); }
            }
            var previousScene = SceneManager.GetActiveScene();
            var existing = SceneManager.GetSceneByPath(ScenePath);
            if (existing.IsValid() && existing.isLoaded)
            {
                if (existing.isDirty)
                    throw new InvalidOperationException("Save or discard your UIReview scene edits before rebuilding its assets.");
                EditorSceneManager.CloseScene(existing, true);
            }
            Directory.CreateDirectory(PrefabPath);
            Directory.CreateDirectory("Assets/UIReview/Scenes");
            Ui.PrepareAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var cameraObject = new GameObject("UI Review Camera", typeof(Camera));
                var camera = cameraObject.GetComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 5;
                camera.transform.position = new Vector3(0, 0, -10);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Ui.Aqua;
                camera.cullingMask = 1 << 5;
                camera.depth = 100;
                var canvasObject = new GameObject("UI Review Canvas", typeof(RectTransform), typeof(Canvas),
                    typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
                canvasObject.layer = 5;
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                canvas.sortingOrder = 100;
                var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1600, 900);
                scaler.matchWidthOrHeight = 0.5f;
                var safe = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
                safe.SetParent(canvas.transform, false);
                safe.anchorMin = Vector2.zero;
                safe.anchorMax = Vector2.one;
                safe.offsetMin = safe.offsetMax = Vector2.zero;
                var design = new GameObject("Design Frame", typeof(RectTransform)).GetComponent<RectTransform>();
                design.SetParent(safe, false);
                design.anchorMin = design.anchorMax = Vector2.one * 0.5f;
                design.sizeDelta = new Vector2(1600, 900);
                safe.gameObject.AddComponent<UiReviewSafeArea>().Configure(design);

                Func<RectTransform>[] builders =
                {
                    HomeScreen.Build, FightModesScreen.Build, TemplateScreen.Build, SimpleEditorScreen.Build,
                    AdvancedEditorScreen.Build, LibraryScreen.Build, TrainingScreen.Build, BattleScreen.Build,
                    SettingsScreen.Build, OverlayScreens.BuildPause, OverlayScreens.BuildResults,
                    OverlayScreens.BuildSaveDialog, OverlayScreens.BuildUnsavedDialog, OverlayScreens.BuildUnavailable,
                    AdditionalStates.BuildReady, AdditionalStates.BuildDefeat, AdditionalStates.BuildSaveError, AdditionalStates.BuildEmptyLibrary,
                    AchievementsScreen.Build, ShopScreen.Build
                };
                var screens = new List<GameObject>();
                foreach (var make in builders)
                {
                    var authored = make();
                    var prefab = PrefabUtility.SaveAsPrefabAsset(authored.gameObject, PrefabPath + "/" + authored.name + ".prefab");
                    UnityEngine.Object.DestroyImmediate(authored.gameObject);
                    var screen = (GameObject)PrefabUtility.InstantiatePrefab(prefab, design);
                    screen.name = prefab.name;
                    screen.SetActive(screen.name == "Home");
                    screens.Add(screen);
                }
                var toastPanel = Ui.Panel(design, "Preview Toast", 350, 790, 900, 72, Ui.Navy);
                var toast = Ui.Text(toastPanel, "Presentation preview", 16, 0, 868, 72, 24, Ui.White, true, TextAlignmentOptions.Center);
                toastPanel.gameObject.SetActive(false);
                canvasObject.AddComponent<UiReviewController>().Configure(screens.ToArray(), toast);
                new GameObject("UI Review EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule))
                    .GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException("Could not save UI review scene.");
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            finally
            {
                if (previousScene.IsValid()) SceneManager.SetActiveScene(previousScene);
            }
        }

        [MenuItem("Tools/Stick Fighter/UI Review/Refresh editor screens")]
        public static void RefreshEditors()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("UI assets are authored in Edit Mode only.");
            var previousScene = SceneManager.GetActiveScene();
            Ui.PrepareAssets();
            var scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scratch);
            try
            {
                foreach (var build in new Func<RectTransform>[] { SimpleEditorScreen.Build, AdvancedEditorScreen.Build })
                {
                    var screen = build();
                    PrefabUtility.SaveAsPrefabAsset(screen.gameObject, PrefabPath + "/" + screen.name + ".prefab");
                    UnityEngine.Object.DestroyImmediate(screen.gameObject);
                }
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (previousScene.IsValid()) SceneManager.SetActiveScene(previousScene);
                EditorSceneManager.CloseScene(scratch, true);
            }
        }

        [MenuItem("Tools/Stick Fighter/UI Review/Sync Achievements & Shop UI")]
        public static void SyncAchievementsAndShop()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("UI assets are authored in Edit Mode only.");
            EnsureUiSpritesImported();
            var previousScene = SceneManager.GetActiveScene();
            Ui.PrepareAssets();
            var scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scratch);
            try
            {
                Func<RectTransform>[] builders =
                {
                    HomeScreen.Build, FightModesScreen.Build, TemplateScreen.Build, SimpleEditorScreen.Build,
                    AdvancedEditorScreen.Build, LibraryScreen.Build, TrainingScreen.Build, BattleScreen.Build,
                    SettingsScreen.Build, OverlayScreens.BuildPause, OverlayScreens.BuildResults,
                    OverlayScreens.BuildSaveDialog, OverlayScreens.BuildUnsavedDialog, OverlayScreens.BuildUnavailable,
                    AdditionalStates.BuildReady, AdditionalStates.BuildDefeat, AdditionalStates.BuildSaveError, AdditionalStates.BuildEmptyLibrary,
                    AchievementsScreen.Build, ShopScreen.Build
                };
                foreach (var build in builders)
                {
                    var screen = build();
                    PrefabUtility.SaveAsPrefabAsset(screen.gameObject, PrefabPath + "/" + screen.name + ".prefab");
                    UnityEngine.Object.DestroyImmediate(screen.gameObject);
                }
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (previousScene.IsValid()) SceneManager.SetActiveScene(previousScene);
                EditorSceneManager.CloseScene(scratch, true);
            }

            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            var design = canvas != null ? canvas.transform.Find("Safe Area/Design Frame") as RectTransform : null;
            if (design == null) throw new InvalidOperationException("Safe Area/Design Frame missing in UIReview.unity");

            foreach (string id in ScreenIds)
            {
                var existing = design.Find(id);
                int siblingIndex = existing != null ? existing.GetSiblingIndex() : design.childCount;
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath + "/" + id + ".prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, design);
                instance.name = id;
                instance.transform.SetSiblingIndex(siblingIndex);
                instance.SetActive(id == "Home");
            }

            var game = canvas.GetComponent<OfflineGameController>();
            if (game != null)
            {
                var screensList = new List<GameObject>();
                foreach (string id in ScreenIds)
                {
                    var scr = design.Find(id);
                    if (scr != null) screensList.Add(scr.gameObject);
                }
                var serialized = new SerializedObject(game);
                var prop = serialized.FindProperty("screens");
                prop.arraySize = screensList.Count;
                for (int i = 0; i < screensList.Count; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = screensList[i];
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Synced Home, Library, Achievements, and Shop UI into UIReview.unity!");
        }

        private static void EnsureUiSpritesImported()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            const string spritesRoot = "Assets/StickFighter/Content/Sprites/UI";
            if (!Directory.Exists(spritesRoot)) return;
            foreach (var file in Directory.GetFiles(spritesRoot, "*.png", SearchOption.AllDirectories))
            {
                string assetPath = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                {
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                    importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                }
                if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single))
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.sRGBTexture = true;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.maxTextureSize = 256;
                    importer.SaveAndReimport();
                }
            }
        }

        [MenuItem("Tools/Stick Fighter/UI Review/Capture stills in Edit Mode")]
        public static void CaptureStills()
        {
            CaptureStills(1600, 900, CapturePath, ScreenIds);
        }

        public static void CaptureStills(int width, int height, string directory, string[] ids, Rect? safeBounds = null)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Capture authoring stills in Edit Mode, not Play Mode.");
            // Render an isolated copy so unsaved work in the open review scene stays untouched.
            var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            var camera = Find<Camera>(scene, "UI Review Camera");
            camera.scene = scene;
            var canvas = Find<Canvas>(scene, "UI Review Canvas");
            camera.enabled = true;
            camera.cullingMask = 1 << 5;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.GetComponent<UnityEngine.UI.CanvasScaler>().enabled = false;
            canvas.scaleFactor = Mathf.Min(width / 1600f, height / 900f);
            var design = canvas.transform.Find("Safe Area/Design Frame");
            var target = new RenderTexture(width, height, 24);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            Directory.CreateDirectory(directory);
            camera.targetTexture = target;
            try
            {
                foreach (string id in ids)
                {
                    string background = id == "Pause" || id == "Results" || id == "Defeat" ? "Battle"
                        : id == "Unavailable" || id == "Ready" ? "FightModes" : "SimpleEditor";
                    bool overlay = id == "Pause" || id == "Results" || id == "SaveDialog" || id == "UnsavedDialog" || id == "Unavailable"
                        || id == "Ready" || id == "Defeat" || id == "SaveError";
                    foreach (Transform child in design)
                        child.gameObject.SetActive(child.name == id || overlay && child.name == background);
                    var current = design.Find(id);
                    current.SetAsLastSibling();
                    Canvas.ForceUpdateCanvases();
                    // Switching an isolated overlay Canvas to the capture camera needs its first render to resolve camera-space bounds.
                    camera.Render();
                    Canvas.ForceUpdateCanvases();
                    var safe = (RectTransform)design.parent;
                    safe.GetComponent<UiReviewSafeArea>().ApplyLayout(safeBounds ?? new Rect(0, 0, width, height), new Vector2(width, height));
                    foreach (var label in canvas.GetComponentsInChildren<TextMeshProUGUI>()) label.ForceMeshUpdate(true, true);
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    RenderTexture.active = target;
                    var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    image.Apply();
                    File.WriteAllBytes(directory + "/" + id + ".png", image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                }
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static T Find<T>(Scene scene, string name) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == name) return root.GetComponent<T>();
            throw new InvalidOperationException("Missing authored UI object: " + name);
        }
    }
}
