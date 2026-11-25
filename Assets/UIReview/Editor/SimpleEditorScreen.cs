using TMPro;
using UnityEditor.Events;
using UnityEngine;

namespace StickFighter.UIReview.Editor
{
    public static class SimpleEditorScreen
    {
        public static RectTransform Build()
        {
            var root = BuildShell("SimpleEditor", "Straight punch", false, out var canvas, out var inspector);
            DrawJointFigure(canvas, inspector, "punch", "Right wrist");
            BuildTransport(root, false);

            Ui.Panel(root, "Frame Properties", 0, 686, 300, 214, Ui.White, false);
            Ui.Panel(root, "Frame Divider", 300, 686, 2, 214, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.18f), false);
            var frameLabel = Ui.Text(root, "Frame 3 of 5", 22, 698, 260, 36, 25, Ui.Navy, true);
            Ui.Text(root, "Holds 0.12 s  ·  0.64 s total", 22, 741, 260, 30, 20, Ui.Slate);
            Ui.Button(root, "Smooth", 22, 780, 256, 44, Ui.Mist);
            Ui.Button(root, "Copy", 22, 838, 76, 48, Ui.Mist);
            Ui.Button(root, "Paste", 108, 838, 76, 48, Ui.Mist);
            Ui.Button(root, "Delete", 194, 838, 84, 48, Ui.Mist);

            var names = new[] { "Ready", "Wind up", "Strike", "Follow", "Recover" };
            var poses = new[] { "guard", "ready", "punch", "punch", "guard" };
            var borders = new RectTransform[5];
            var buttons = new UnityEngine.UI.Button[5];
            for (int i = 0; i < names.Length; i++)
            {
                float x = 324 + i * 250;
                var card = Ui.Panel(root, "Frame " + (i + 1), x, 702, 232, 142, Ui.Mist);
                borders[i] = Ui.Panel(card, "Selected Frame", 0, 0, 232, 142, Ui.Yellow);
                buttons[i] = Ui.Button(card, "", 4, 4, 224, 134, Ui.White);
                Ui.Stickman(buttons[i].transform, 82, 6, 0.35f, Ui.Navy, poses[i]);
                Ui.Text(buttons[i].transform, (i + 1).ToString(), 12, 10, 32, 28, 20, Ui.Slate);
                borders[i].gameObject.SetActive(i == 2);
                Ui.Text(root, names[i], x, 850, 232, 32, 22, Ui.Navy, i == 2, TextAlignmentOptions.Center);
            }
            for (int i = 0; i < buttons.Length; i++)
            {
                for (int j = 0; j < borders.Length; j++)
                    UnityEventTools.AddBoolPersistentListener(buttons[i].onClick, borders[j].gameObject.SetActive, i == j);
                UnityEventTools.AddStringPersistentListener(buttons[i].onClick, frameLabel.SetText, "Frame " + (i + 1) + " of 5");
            }
            return root;
        }

        internal static RectTransform BuildShell(string id, string title, bool advanced, out RectTransform canvas, out RectTransform inspector)
        {
            var root = Ui.Root(id, Ui.Mist);
            Ui.Panel(root, "Brand Edge", 0, 0, 1600, 6, Ui.Aqua, false);
            Ui.Panel(root, "Document Bar", 0, 6, 1600, 82, Ui.White, false);
            Ui.Button(root, "< Back", 20, 20, 112, 52, Ui.Mist, "UnsavedDialog");
            Ui.Text(root, title, 154, 16, 370, 58, 32, Ui.Navy, true);
            Ui.Badge(root, "UI PREVIEW", 552, 26, 174, Ui.Mist);
            Ui.Button(root, "Undo", 770, 20, 96, 52, Ui.Mist);
            Ui.Button(root, "Redo", 878, 20, 96, 52, Ui.Mist);
            Ui.Button(root, "Test", 1268, 20, 140, 52, Ui.Navy, "Training");
            Ui.Button(root, "Save", 1424, 20, 156, 52, Ui.Yellow, "SaveDialog");

            Ui.Button(root, "Joints", 676, 94, 116, 46, Ui.Yellow);
            if (advanced)
            {
                Ui.Text(root, "POSE STUDIO", 126, 97, 330, 34, 21, Ui.Slate, true);
                Ui.Button(root, "Grid", 804, 94, 96, 46, Ui.White);
                Ui.Button(root, "100%", 912, 94, 112, 46, Ui.White);
                Ui.Button(root, "Fit", 1036, 94, 112, 46, Ui.White);
            }

            Ui.Panel(root, "Artboard Shadow", 230, 154, 864, 450, new Color(Ui.Navy.r, Ui.Navy.g, Ui.Navy.b, 0.08f), false);
            Ui.Panel(root, "Artboard Edge", 222, 146, 868, 454, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.22f), false);
            canvas = Ui.Panel(root, "PoseCanvas", 224, 148, 864, 450, Ui.White, false);
            if (advanced)
            {
                Ui.Text(canvas, "Pose preview", 16, 12, 260, 28, 18, Ui.Slate);
                Ui.Text(canvas, "Fixed bone lengths", 568, 12, 280, 28, 18, Ui.Slate, false, TextAlignmentOptions.MidlineRight);
            }

            var tools = Ui.Panel(root, "Floating Pose Tools", 20, 220, 124, 306, Ui.White);
            Ui.Text(tools, "TOOLS", 8, 8, 108, 28, 16, Ui.Slate, true, TextAlignmentOptions.Center);
            Ui.Button(tools, "Select", 8, 44, 108, 54, Ui.Yellow);
            Ui.Button(tools, "Rotate", 8, 110, 108, 54, Ui.Mist);
            Ui.Button(tools, "IK", 8, 176, 108, 54, Ui.Mist);
            if (advanced) Ui.Button(tools, "Pan", 8, 242, 108, 54, Ui.Mist);

            Ui.Circle(root, 246, 605, 12, Ui.Coral);
            Ui.Text(root, "Joint", 268, 598, 88, 26, 17, Ui.Slate);
            Ui.Circle(root, 366, 605, 12, Ui.Yellow);
            Ui.Text(root, "Root", 388, 598, 80, 26, 17, Ui.Slate);
            Ui.Text(root, "Select handles to preview properties · posing comes after UI approval", 490, 598, 740, 26, 17, Ui.Slate);
            inspector = Ui.Panel(root, "Properties", 1276, 88, 324, 532, Ui.White, false);
            return root;
        }

        internal static void BuildTransport(RectTransform root, bool advanced)
        {
            Ui.Panel(root, "Timeline Surface", 0, 630, 1600, 270, Ui.White, false);
            Ui.Panel(root, "Timeline Border", 0, 628, 1600, 2, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.15f), false);
            if (advanced)
            {
                Ui.Button(root, "Simple", 16, 636, 132, 46, Ui.Mist, "SimpleEditor");
                Ui.Button(root, "Advanced", 160, 636, 160, 46, Ui.Yellow);
            }
            Ui.Button(root, advanced ? "+ Key" : "+ Frame", 344, 636, 148, 46, Ui.Mist);
            Ui.Button(root, "<", 646, 636, 56, 46, Ui.Mist);
            Ui.Button(root, "Play", 714, 636, 96, 46, Ui.Navy);
            Ui.Button(root, ">", 822, 636, 56, 46, Ui.Mist);
            Ui.Text(root, advanced ? "0.28 / 0.80 s" : "0.24 / 0.64 s", 916, 640, 212, 36, 24, Ui.Navy, true);
            Ui.Button(root, "Loop", 1150, 636, 104, 46, Ui.Mist);
            if (advanced) Ui.Text(root, "60 fps", 1290, 644, 114, 30, 20, Ui.Slate);
            Ui.Badge(root, "DRAFT", 1430, 639, 150, Ui.Mist);
        }

        internal static void DrawJointFigure(RectTransform canvas, RectTransform inspector, string pose, string selectedName, bool advanced = false)
        {
            var origin = new Vector2(284, 44);
            const float scale = 1.02f;
            Ui.Stickman(canvas, origin.x - 58, origin.y + 4, scale,
                new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.09f), "guard");
            var figure = Ui.Stickman(canvas, origin.x, origin.y, scale, Ui.Navy, pose);
            Ui.Line(figure, new Vector2(114, 92), new Vector2(114, 110), 20, Ui.Navy);

            Ui.Text(inspector, "PROPERTIES", 18, 14, 288, 38, 28, Ui.Navy, true);
            if (advanced)
            {
                Ui.Button(inspector, "Joint", 18, 62, 134, 48, Ui.Yellow);
                Ui.Button(inspector, "Move", 168, 62, 138, 48, Ui.Mist);
            }
            Ui.Panel(inspector, "Selected Joint", 18, 126, 288, 58, Ui.Mist);
            Ui.Circle(inspector, 34, 146, 18, Ui.Coral);
            var selectionLabel = Ui.Text(inspector, selectedName, 66, 132, 232, 46, 26, Ui.Navy, true);
            Ui.Text(inspector, "TRANSFORM", 18, 206, 288, 30, 21, Ui.Slate, true);
            Ui.Text(inspector, "Parent", 18, 248, 92, 32, 22, Ui.Slate);
            var parentLabel = Ui.Text(inspector, pose == "kick" ? "Right hip" : "Right elbow", 118, 248, 188, 32, 22, Ui.Navy, true, TextAlignmentOptions.MidlineRight);
            Ui.Text(inspector, "Angle (sample)", 18, 290, 180, 34, 21, Ui.Slate);
            Ui.Text(inspector, pose == "kick" ? "38°" : "42°", 206, 284, 100, 46, 34, Ui.Navy, true, TextAlignmentOptions.MidlineRight);
            DrawAngleSlider(inspector, 18, 340, 288, pose == "kick" ? 0.56f : 0.58f);
            Ui.Button(inspector, "Reset joint", 18, 424, 288, 52, Ui.Mist);
            Ui.Text(inspector, "Selection preview · no pose changes", 18, 490, 288, 30, 17, Ui.Slate);

            var points = new[]
            {
                new Vector2(117, 18), new Vector2(114, 110), new Vector2(73, 155), new Vector2(96, 173),
                pose == "punch" ? new Vector2(180, 120) : new Vector2(156, 137),
                pose == "punch" ? new Vector2(224, 120) : new Vector2(184, 93),
                new Vector2(104, 205), new Vector2(73, 270), new Vector2(33, 326),
                pose == "kick" ? new Vector2(178, 190) : new Vector2(158, 266),
                pose == "kick" ? new Vector2(228, 178) : new Vector2(202, 326)
            };
            var names = new[] { "Head", "Neck", "Left elbow", "Left wrist", "Right elbow", "Right wrist",
                "Root", "Left knee", "Left ankle", "Right knee", "Right ankle" };
            var parents = new[] { "Neck", "Torso", "Left shoulder", "Left elbow", "Right shoulder", "Right elbow",
                "Body origin", "Left hip", "Left knee", "Right hip", "Right knee" };
            var halos = new RectTransform[points.Length];
            var handles = new UnityEngine.UI.Button[points.Length];
            var targets = new RectTransform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 position = origin + points[i] * scale;
                var target = Ui.Panel(canvas, names[i] + " Handle", position.x - 24, position.y - 24, 48, 48, Color.clear, false);
                targets[i] = target;
                var image = target.GetComponent<UnityEngine.UI.Image>();
                image.raycastTarget = true;
                handles[i] = target.gameObject.AddComponent<UnityEngine.UI.Button>();
                handles[i].targetGraphic = image;
                handles[i].transition = UnityEngine.UI.Selectable.Transition.None;
                handles[i].navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                halos[i] = Ui.Circle(target, 8, 8, 32, Ui.Yellow);
                halos[i].gameObject.SetActive(names[i] == selectedName);
                Ui.Circle(target, 14, 14, 20, Ui.Navy);
                Ui.Circle(target, 17, 17, 14, i == 6 ? Ui.Yellow : Ui.Coral);
            }
            for (int i = 0; i < handles.Length; i++)
            {
                targets[i].gameObject.AddComponent<UiReviewJointTarget>().Configure(targets);
                for (int j = 0; j < halos.Length; j++)
                    UnityEventTools.AddBoolPersistentListener(handles[i].onClick, halos[j].gameObject.SetActive, i == j);
                UnityEventTools.AddStringPersistentListener(handles[i].onClick, selectionLabel.SetText, names[i]);
                UnityEventTools.AddStringPersistentListener(handles[i].onClick, parentLabel.SetText, parents[i]);
            }
        }

        internal static void DrawAngleSlider(Transform parent, float x, float y, float width, float value)
        {
            var root = Ui.Panel(parent, "AngleSlider", x, y, width, 64, Color.clear, false);
            root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            Ui.Panel(root, "Track", 0, 25, width, 14, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.18f));
            var area = Ui.Panel(root, "HandleArea", 18, 14, width - 36, 36, Color.clear, false);
            var handle = Ui.Circle(area, 0, 0, 36, Ui.Navy);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.up;
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.sizeDelta = new Vector2(36, 0);
            handle.anchoredPosition = Vector2.zero;
            var image = handle.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = true;
            var slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = image;
            slider.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            slider.value = value;
        }
    }
}
