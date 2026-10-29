using TMPro;
using UnityEngine;

namespace StickFighter.UIReview.Editor
{
    public static class SimpleEditorScreen
    {
        public static RectTransform Build()
        {
            var root = BuildShell("SimpleEditor", "Straight punch", false, out var canvas, out var inspector);
            Ui.Stickman(canvas, 264, 30, 1.04f, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.14f), "guard");
            Ui.Stickman(canvas, 366, 30, 1.04f, Ui.Navy, "punch");
            Vector2 wrist = new Vector2(366, 30) + new Vector2(224, 120) * 1.04f;
            Ui.Line(canvas, wrist, new Vector2(694, 134), 3, Ui.Yellow);
            Ui.Circle(canvas, wrist.x - 15, wrist.y - 15, 30, Ui.Yellow);
            Ui.Circle(canvas, wrist.x - 7, wrist.y - 7, 14, Ui.Navy);
            Ui.Badge(canvas, "Right wrist", 684, 106, 194, Ui.White);
            Ui.Text(canvas, "TARGET POSE", 24, 18, 300, 36, 20, Ui.Slate, true);
            Ui.Text(canvas, "Drag a handle to adjust a pose", 24, 410, 730, 28, 22, Ui.Slate);

            Ui.Text(inspector, "RIGHT ARM", 24, 20, 302, 40, 27, Ui.Navy, true);
            Ui.Badge(inspector, "Selected: wrist", 24, 72, 300, Ui.Mist);
            Ui.Text(inspector, "Elbow angle", 24, 132, 300, 36, 24, Ui.Slate);
            Ui.Text(inspector, "42°", 24, 174, 300, 68, 52, Ui.Navy, true);
            DrawAngleSlider(inspector, 24, 250, 302, 0.58f);
            Ui.Button(inspector, "Reset pose", 24, 346, 302, 64, Ui.Mist);

            var timeline = Ui.Panel(root, "SimpleTimeline", 24, 594, 1552, 282, Ui.White);
            Ui.Button(timeline, "Play", 24, 16, 102, 64, Ui.Navy);
            Ui.Text(timeline, "0.24 / 0.64 s", 148, 26, 312, 40, 28, Ui.Navy, true);
            Ui.Text(timeline, "POSE 3 OF 5", 474, 28, 270, 36, 21, Ui.Slate, true);
            Ui.Button(timeline, "+ Pose", 1120, 16, 178, 64, Ui.Mist);
            Ui.Button(timeline, "Duplicate", 1314, 16, 214, 64, Ui.Mist);

            var names = new[] { "Ready", "Wind up", "Strike", "Follow", "Recover" };
            var poses = new[] { "guard", "ready", "punch", "punch", "guard" };
            for (int i = 0; i < names.Length; i++)
            {
                float x = 24 + i * 304;
                var outline = Ui.Panel(timeline, "Pose" + (i + 1), x, 98, 280, 130, i == 2 ? Ui.Yellow : Ui.Mist);
                var tile = Ui.Panel(outline, "Thumbnail", 4, 4, 272, 122, Ui.Mist);
                Ui.Stickman(tile, 80, 6, 0.32f, Ui.Navy, poses[i]);
                Ui.Text(tile, (i + 1).ToString(), 12, 10, 40, 34, 22, Ui.Navy, true);
                if (i == 2)
                {
                    Ui.Badge(tile, "CURRENT", 156, 10, 104, Ui.Yellow);
                }
                Ui.Text(timeline, names[i], x, 234, 280, 36, 24, Ui.Navy, i == 2, TextAlignmentOptions.Center);
            }
            return root;
        }

        internal static void DrawAngleSlider(Transform parent, float x, float y, float width, float value)
        {
            var root = Ui.Panel(parent, "AngleSlider", x, y, width, 64, Color.clear, false);
            root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            Ui.Panel(root, "Track", 0, 25, width, 14, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.18f));
            var handleArea = Ui.Panel(root, "HandleArea", 18, 14, width - 36, 36, Color.clear, false);
            var handle = Ui.Circle(handleArea, 0, 0, 36, Ui.Navy);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.up;
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.sizeDelta = new Vector2(36, 0);
            handle.anchoredPosition = Vector2.zero;
            var handleImage = handle.GetComponent<UnityEngine.UI.Image>();
            handleImage.raycastTarget = true;
            var slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = value;
        }

        internal static RectTransform BuildShell(string id, string title, bool advanced, out RectTransform canvas, out RectTransform inspector)
        {
            var root = Ui.Root(id, Ui.Mist);
            Ui.Panel(root, "BrandEdge", 0, 0, 1600, 8, Ui.Aqua, false);
            Ui.Panel(root, "TopBar", 0, 8, 1600, 96, Ui.White, false);
            Ui.Button(root, "< Back", 24, 24, 112, 64, Ui.Mist, "UnsavedDialog");
            Ui.Text(root, title, 160, 28, 344, 56, 34, Ui.Navy, true);
            Ui.Button(root, "Simple", 532, 24, 132, 64, advanced ? Ui.Mist : Ui.Yellow, advanced ? "SimpleEditor" : null);
            Ui.Button(root, "Advanced", 672, 24, 164, 64, advanced ? Ui.Yellow : Ui.Mist, advanced ? null : "AdvancedEditor");
            Ui.Button(root, "Undo", 860, 24, 106, 64, Ui.Mist);
            Ui.Button(root, "Redo", 976, 24, 106, 64, Ui.Mist);
            Ui.Button(root, "Test", 1106, 24, 142, 64, Ui.Navy, "Training");
            Ui.Button(root, "Save", 1264, 24, 142, 64, Ui.Yellow, "SaveDialog");
            Ui.Badge(root, "DRAFT", 1422, 40, 154, Ui.Mist);

            var tools = Ui.Panel(root, "PoseTools", 24, 124, 136, 450, Ui.White);
            Ui.Text(tools, "POSE", 12, 14, 112, 32, 20, Ui.Slate, true, TextAlignmentOptions.Center);
            Ui.Button(tools, "Select", 8, 72, 120, 76, Ui.Mist);
            Ui.Button(tools, "Rotate", 8, 168, 120, 76, Ui.Mist);
            var ikTool = Ui.Button(tools, "Hand/Foot", 8, 264, 120, 100, Ui.Yellow);
            ikTool.GetComponentInChildren<TextMeshProUGUI>().fontSize = 18;
            Ui.Text(tools, "Tool preview", 8, 390, 120, 40, 17, Ui.Slate, false, TextAlignmentOptions.Center);

            canvas = Ui.Panel(root, "PoseCanvas", 176, 124, 1016, 450, Ui.Mist);
            var gridColor = new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.07f);
            for (int x = 40; x < 1016; x += 64)
            {
                Ui.Line(canvas, new Vector2(x, 0), new Vector2(x, 400), 1, gridColor);
            }
            for (int y = 24; y < 400; y += 64)
            {
                Ui.Line(canvas, new Vector2(0, y), new Vector2(1016, y), 1, gridColor);
            }
            Ui.Line(canvas, new Vector2(24, 392), new Vector2(992, 392), 3, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.28f));
            inspector = Ui.Panel(root, "Inspector", 1216, 124, 360, 450, Ui.White);
            return root;
        }
    }
}
