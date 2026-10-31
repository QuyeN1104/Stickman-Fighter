using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StickFighter.UIReview.Editor
{
    public static class PolishReviewBuilder
    {
        private const string AssetPath = "Assets/UIReview/Polish";
        private const string OutputPath = "output/polish-review";

        [MenuItem("Tools/Stick Fighter/UI Review/Build polish proposal")]
        public static void Build()
        {
            Ui.LoadExistingAssets();
            AssetDatabase.ImportAsset(AssetPath + "/Art/SunsetGym.png");
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetPath + "/Art/SunsetGym.png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            var arena = AssetDatabase.LoadAssetAtPath<Sprite>(AssetPath + "/Art/SunsetGym.png");
            if (arena == null) throw new InvalidOperationException("Arena artwork is missing.");
            Directory.CreateDirectory(OutputPath);
            var scene = EditorSceneManager.NewPreviewScene();
            var cameraObject = new GameObject("Polish capture camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.GetComponent<Camera>();
            camera.scene = scene;
            camera.orthographic = true;
            camera.transform.position = new Vector3(0, 0, -10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ui.Navy;
            camera.cullingMask = 1 << 5;
            camera.enabled = false;
            var canvasObject = new GameObject("Polish proposal", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasObject, scene);
            canvasObject.layer = 5;
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            var safe = Ui.Panel(canvas.transform, "Safe Area", 0, 0, 1600, 900, Color.clear, false);
            safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            var design = Ui.Panel(safe, "Design Frame", 0, 0, 1600, 900, Color.clear, false);
            design.anchorMin = design.anchorMax = design.pivot = Vector2.one * .5f;
            design.anchoredPosition = Vector2.zero;
            var fitter = safe.gameObject.AddComponent<UiReviewSafeArea>();
            fitter.Configure(design);
            try
            {
                var screens = new[] { BuildEditor(false, design), BuildEditor(true, design), BuildBattle(arena, design) };
                foreach (var screen in screens)
                {
                    if (PrefabUtility.SaveAsPrefabAsset(screen.gameObject, AssetPath + "/" + screen.name + ".prefab") == null)
                        throw new IOException("Could not save proposal: " + screen.name);
                    screen.gameObject.SetActive(false);
                }
                foreach (var screen in screens)
                {
                    screen.gameObject.SetActive(true);
                    Capture(camera, canvas, fitter, 1600, 900, screen.name);
                    screen.gameObject.SetActive(false);
                }
                screens[0].gameObject.SetActive(true);
                Capture(camera, canvas, fitter, 1600, 1200, "SimpleEditor-tablet");
                screens[0].gameObject.SetActive(false);
                screens[2].gameObject.SetActive(true);
                Capture(camera, canvas, fitter, 2340, 1080, "Battle-wide", new Rect(96, 30, 2220, 1050));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static RectTransform BuildEditor(bool advanced, Transform parent)
        {
            var root = Ui.Root(advanced ? "AdvancedEditor" : "SimpleEditor", Ui.Mist);
            root.SetParent(parent, false);
            Ui.Panel(root, "Document bar", 0, 0, 1600, 80, Ui.Navy, false);
            Ui.Button(root, "<", 20, 12, 60, 56, Ui.White);
            Ui.Text(root, "MOVE STUDIO", 100, 12, 310, 56, 34, Ui.White, true);
            Ui.Text(root, "Rocket kick", 425, 12, 330, 56, 28, Ui.White);
            Ui.Button(root, "Undo", 824, 12, 112, 56, Ui.White);
            Ui.Button(root, "Redo", 948, 12, 112, 56, Ui.White);
            Ui.Button(root, "Test move", 1140, 12, 192, 56, Ui.White);
            Ui.Button(root, "SAVE", 1352, 12, 224, 56, Ui.Yellow);
            Ui.Text(root, "POSE WORKSPACE", 174, 96, 300, 32, 22, Ui.Slate, true);
            Ui.Button(root, "Joints", 678, 90, 120, 48, Ui.Yellow);
            Ui.Button(root, "Ghost", 810, 90, 120, 48, Ui.White);
            Ui.Button(root, "Grid", 942, 90, 100, 48, Ui.White);
            Ui.Button(root, "Fit", 1054, 90, 148, 48, Ui.White);

            var stage = Ui.Panel(root, "PoseCanvas", 174, 154, 1028, 438, Ui.White, false);
            for (int x = 36; x < 1020; x += 48)
                Ui.Line(stage, new Vector2(x, 30), new Vector2(x, 410), 1, WithAlpha(Ui.Teal, .055f));
            for (int y = 30; y < 420; y += 48)
                Ui.Line(stage, new Vector2(36, y), new Vector2(1000, y), 1, WithAlpha(Ui.Teal, .055f));
            Ui.Line(stage, new Vector2(96, 398), new Vector2(940, 398), 2, WithAlpha(Ui.Teal, .15f));
            var inspector = Ui.Panel(root, "Properties", 1232, 94, 344, 538, Ui.White, false);
            SimpleEditorScreen.DrawJointFigure(stage, inspector, "kick", "Right knee");
            foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (label.text == "Angle (sample)") label.text = "Angle";
                if (label.text == "Selection preview · no pose changes") label.text = "Fixed bones · Joint limits on";
            }
            Ui.Text(stage, "STRIKE", 752, 336, 212, 38, 28, Ui.Navy, true);
            Ui.Text(stage, "Pose 3 / 5", 752, 376, 212, 32, 22, Ui.Slate);
            var rail = Ui.Panel(root, "Tools", 20, 188, 124, 358, Ui.White);
            string[] tools = { "Select", "Rotate", "IK", "Pan", "Mirror" };
            for (int i = 0; i < tools.Length; i++) Ui.Button(rail, tools[i], 8, 8 + i * 70, 108, 60, i == 1 ? Ui.Yellow : Ui.Mist);
            Ui.Circle(root, 180, 606, 14, Ui.Coral);
            Ui.Text(root, "Joint", 206, 600, 100, 28, 20, Ui.Slate);
            Ui.Circle(root, 328, 602, 22, Ui.Yellow);
            Ui.Circle(root, 333, 607, 12, Ui.Coral);
            Ui.Text(root, "Selected", 366, 600, 160, 28, 20, Ui.Slate);
            Ui.Circle(root, 554, 606, 14, Ui.Yellow);
            Ui.Text(root, "Root", 582, 600, 100, 28, 20, Ui.Slate);
            Ui.Text(root, "Fixed lengths / Root locked", 772, 600, 428, 28, 20, Ui.Slate, false, TextAlignmentOptions.Right);
            BuildTimeline(root, advanced);
            return root;
        }

        private static void BuildTimeline(RectTransform root, bool advanced)
        {
            Ui.Panel(root, "Timeline dock", 0, 648, 1600, 252, Ui.White, false);
            Ui.Button(root, "Simple", 20, 658, 132, 52, advanced ? Ui.Mist : Ui.Yellow);
            Ui.Button(root, "Advanced", 164, 658, 164, 52, advanced ? Ui.Yellow : Ui.Mist);
            Ui.Button(root, advanced ? "+ Key" : "+ Pose", 352, 658, 152, 52, Ui.Mist);
            Ui.Button(root, "Delete", 516, 658, 108, 52, Ui.Mist);
            Ui.Button(root, "<", 638, 658, 60, 52, Ui.Mist);
            Ui.Button(root, "Play", 710, 658, 110, 52, Ui.Navy);
            Ui.Button(root, ">", 832, 658, 60, 52, Ui.Mist);
            Ui.Text(root, "0.28 / 0.70 s", 932, 666, 252, 36, 26, Ui.Navy, true);
            Ui.Button(root, "Loop", 1214, 658, 112, 52, Ui.Mist);
            Ui.Button(root, "1x speed", 1342, 658, 234, 52, Ui.Mist);
            var properties = Ui.Panel(root, "Frame properties", 0, 722, 290, 178, Ui.Mist, false);
            Ui.Text(properties, advanced ? "SELECTED KEY" : "POSE 3 OF 5", 20, 4, 252, 28, 20, Ui.Slate, true);
            Ui.Text(properties, advanced ? "Right knee" : "Strike · 0.14 s", 20, 32, 252, 36, 26, Ui.Navy, true);
            Ui.Button(properties, "Smooth", 20, 72, 252, 48, Ui.White);
            Ui.Button(properties, "Copy", 20, 128, 116, 48, Ui.White);
            Ui.Button(properties, "Paste", 148, 128, 124, 48, Ui.White);
            if (!advanced)
            {
                string[] names = { "Ready", "Wind-up", "Strike", "Follow", "Recover" };
                string[] poses = { "guard", "ready", "kick", "kick", "guard" };
                string[] times = { "0.00 s", "0.14 s", "0.28 s", "0.42 s", "0.70 s" };
                for (int i = 0; i < names.Length; i++)
                {
                    var card = Ui.Panel(root, "Pose " + i, 310 + i * 252, 728, 236, 164, i == 2 ? Ui.Yellow : Ui.Mist);
                    Ui.Text(card, names[i], 12, 4, 212, 30, 22, Ui.Navy, true);
                    Ui.Stickman(card, 90, 40, .23f, Ui.Navy, poses[i]);
                    Ui.Text(card, times[i], 12, 120, 212, 30, 21, Ui.Slate, false, TextAlignmentOptions.Center);
                }
                return;
            }
            var tracks = Ui.Panel(root, "Joint tracks", 302, 722, 1298, 178, Ui.Navy, false);
            string[] joints = { "Torso", "Right hip", "Right knee" };
            Ui.Text(tracks, "JOINT TRACKS", 16, 0, 204, 28, 18, Ui.Mist, true);
            for (int key = 0; key < 6; key++)
            {
                float x = 250 + key * 196;
                Ui.Text(tracks, (key * .14f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), x - 32, 0, 72, 26, 18, Ui.Mist, false, TextAlignmentOptions.Center);
                Ui.Line(tracks, new Vector2(x, 30), new Vector2(x, 174), 1, WithAlpha(Ui.White, .12f));
            }
            for (int row = 0; row < joints.Length; row++)
            {
                float y = 30 + row * 48;
                if (row == 2) Ui.Panel(tracks, "Selected track", 0, y, 1298, 48, WithAlpha(Ui.Aqua, .20f), false);
                Ui.Text(tracks, joints[row], 16, y + 8, 208, 32, 22, row == 2 ? Ui.Yellow : Ui.White);
                for (int key = 0; key < 6; key++)
                {
                    if (key == 3 || key == 1 && row % 2 == 0) continue;
                    var target = Ui.Panel(tracks, "Key target", 226 + key * 196, y, 48, 48, Color.clear, false);
                    var image = target.GetComponent<UnityEngine.UI.Image>();
                    image.raycastTarget = true;
                    target.gameObject.AddComponent<UnityEngine.UI.Button>().targetGraphic = image;
                    var diamond = Ui.Panel(target, "Key", 24, 24, 12, 12, key == 2 ? Ui.Yellow : Ui.Mist, false);
                    diamond.pivot = Vector2.one * .5f;
                    diamond.localRotation = Quaternion.Euler(0, 0, 45);
                }
            }
            Ui.Line(tracks, new Vector2(642, 26), new Vector2(642, 176), 3, Ui.Yellow);
        }

        private static RectTransform BuildBattle(Sprite arena, Transform parent)
        {
            var root = Ui.Root("Battle", Ui.Mist);
            root.SetParent(parent, false);
            var background = root.GetComponent<UnityEngine.UI.Image>();
            background.sprite = arena; background.color = Ui.White;
            Health(root, 28, "YOU", .86f, Ui.Aqua);
            Health(root, 1008, "COMPUTER", .54f, Ui.Coral);
            Ui.Panel(root, "Timer plate", 700, 24, 200, 100, WithAlpha(Ui.Navy, .94f));
            Ui.Text(root, "00:48", 710, 26, 180, 60, 44, Ui.White, true, TextAlignmentOptions.Center);
            Ui.Text(root, "VS COMPUTER", 704, 88, 192, 24, 18, Ui.Mist, false, TextAlignmentOptions.Center);
            Ui.Button(root, "PAUSE", 1380, 144, 192, 58, Ui.White);
            Ui.Panel(root, "Arena name plate", 28, 146, 304, 48, WithAlpha(Ui.Navy, .80f));
            Ui.Text(root, "SUNSET DOJO", 44, 152, 272, 36, 24, Ui.White, true);
            var exchange = Ui.Panel(root, "Sparring exchange", 450, 300, 700, 430, Color.clear, false);
            Shadow(exchange, 142, 385, 204);
            Shadow(exchange, 402, 385, 204);
            Ui.Stickman(exchange, 70, 30, 1.08f, WithAlpha(Ui.Teal, .14f), "punch");
            Ui.Stickman(exchange, 118, 30, 1.08f, Ui.Navy, "punch");
            var opponent = Ui.Stickman(exchange, 372, 30, 1.08f, Ui.Coral, "guard", false);
            opponent.localRotation = Quaternion.Euler(0, 0, -8);
            DrawImpact(exchange, new Vector2(374, 160));
            Ui.Panel(root, "Attack label", 638, 244, 324, 52, Ui.Yellow);
            Ui.Text(root, "CLEAN HIT", 650, 250, 300, 40, 30, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, "Straight punch  /  A", 580, 710, 440, 40, 24, Ui.White, true, TextAlignmentOptions.Center);
            Ui.Panel(root, "Control dock", 0, 768, 1600, 132, WithAlpha(Ui.Navy, .90f), false);
            Ui.Button(root, "<", 28, 790, 130, 86, Ui.White);
            Ui.Button(root, ">", 174, 790, 130, 86, Ui.White);
            Ui.Button(root, "JUMP", 328, 790, 182, 86, Ui.Yellow);
            Ui.Button(root, "A  /  PUNCH", 1090, 790, 218, 86, Ui.White);
            Ui.Button(root, "B  /  KICK", 1324, 790, 248, 86, Ui.Yellow);
            return root;
        }

        private static void Health(Transform root, float x, string name, float value, Color color)
        {
            var panel = Ui.Panel(root, name + " health", x, 24, 564, 100, WithAlpha(Ui.Navy, .94f));
            Ui.Circle(panel, 16, 16, 52, color);
            Ui.Text(panel, name == "YOU" ? "P1" : "AI", 16, 18, 52, 48, 22, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(panel, name, 84, 8, 348, 38, 27, Ui.White, true);
            Ui.Text(panel, Mathf.RoundToInt(value * 100) + " / 100", 420, 12, 126, 30, 20, Ui.Mist, false, TextAlignmentOptions.Right);
            Ui.Panel(panel, "Health track", 84, 58, 460, 22, WithAlpha(Ui.White, .17f));
            Ui.Panel(panel, "Damage echo", 84, 58, 460 * Mathf.Min(1, value + .14f), 22, WithAlpha(Ui.White, .6f));
            Ui.Panel(panel, "Health fill", 84, 58, 460 * value, 22, color);
        }

        private static void Shadow(Transform parent, float x, float y, float width)
        {
            var shadow = Ui.Circle(parent, x, y, width, WithAlpha(Ui.Navy, .19f));
            shadow.sizeDelta = new Vector2(width, 28);
        }

        private static void DrawImpact(Transform root, Vector2 center)
        {
            for (int i = 0; i < 10; i++)
            {
                float angle = (i * 36 + 12) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Ui.Line(root, center + direction * 30, center + direction * (i % 2 == 0 ? 100 : 72), i % 2 == 0 ? 12 : 7, i % 3 == 0 ? Ui.Coral : Ui.Yellow);
            }
            Ui.Circle(root, center.x - 24, center.y - 24, 48, Ui.Yellow);
            Ui.Circle(root, center.x - 12, center.y - 12, 24, Ui.White);
            for (int i = 0; i < 4; i++) Ui.Line(root, center + new Vector2(-130 - i * 20, -12 + i * 16), center + new Vector2(-66 - i * 16, -26 + i * 18), 5, WithAlpha(Ui.White, .75f));
        }

        private static Color WithAlpha(Color color, float alpha) { color.a = alpha; return color; }

        private static void Capture(Camera camera, Canvas canvas, UiReviewSafeArea fitter, int width, int height, string name, Rect? bounds = null)
        {
            var target = new RenderTexture(width, height, 24);
            var previousActive = RenderTexture.active;
            camera.targetTexture = target;
            canvas.scaleFactor = Mathf.Min(width / 1600f, height / 900f);
            try
            {
                Canvas.ForceUpdateCanvases(); camera.Render();
                fitter.ApplyLayout(bounds ?? new Rect(0, 0, width, height), new Vector2(width, height));
                foreach (var label in canvas.GetComponentsInChildren<TextMeshProUGUI>()) label.ForceMeshUpdate(true, true);
                Canvas.ForceUpdateCanvases(); camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                try
                {
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                    File.WriteAllBytes(OutputPath + "/" + name + ".png", image.EncodeToPNG());
                }
                finally { UnityEngine.Object.DestroyImmediate(image); }
            }
            finally
            {
                camera.targetTexture = null; RenderTexture.active = previousActive;
                target.Release(); UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
