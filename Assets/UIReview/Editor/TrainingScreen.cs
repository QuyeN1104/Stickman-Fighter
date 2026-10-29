using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static class TrainingScreen
    {
        public static RectTransform Build()
        {
            var root = Ui.Root("Training", Ui.Aqua);
            Ui.Panel(root, "Training Title Surface", 32, 24, 640, 130, Ui.White);
            Ui.Text(root, "TRAINING", 48, 30, 520, 70, 48, Ui.Navy, true);
            Ui.Text(root, "Quick jab  /  your training loadout", 50, 103, 650, 42, 24, Ui.Navy);
            Ui.Badge(root, "UI PREVIEW", 695, 43, 200, Ui.Yellow);
            Ui.Button(root, "HOME", 998, 38, 148, 68, Ui.White, "Home");
            Ui.Button(root, "RESET", 1162, 38, 148, 68, Ui.White, "ResetPreview");
            Ui.Button(root, "PAUSE", 1326, 38, 226, 68, Ui.Navy, "Pause");

            Ui.Panel(root, "Floor", 0, 647, 1600, 253, Ui.Teal, false);
            Ui.Panel(root, "FloorLine", 0, 642, 1600, 6, Ui.Navy, false);
            Ui.Line(root, new Vector2(100, 700), new Vector2(1500, 700), 2, new Color(1, 1, 1, 0.15f));
            Ui.Stickman(root, 470, 276, 1.08f, new Color(0.02f, 0.11f, 0.28f, 0.12f), "guard");
            Ui.Stickman(root, 545, 276, 1.08f, Ui.Navy, "punch");
            Ui.Stickman(root, 940, 310, 0.98f, Ui.Coral, "guard", false);
            Ui.Text(root, "YOU", 588, 600, 220, 36, 24, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, "PRACTICE DUMMY", 905, 222, 320, 38, 26, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Panel(root, "DummyHealthTrack", 940, 268, 240, 14, new Color(1, 1, 1, 0.7f));
            Ui.Panel(root, "DummyHealthFill", 940, 268, 176, 14, Ui.Coral);
            Ui.Badge(root, "TARGET POSE", 682, 175, 230, Ui.White);

            Ui.Button(root, "LEFT", 42, 733, 148, 110, Ui.White);
            Ui.Button(root, "RIGHT", 202, 733, 148, 110, Ui.White);
            Ui.Button(root, "JUMP", 374, 733, 170, 110, Ui.Yellow);
            Ui.Button(root, "A  /  JAB", 1080, 733, 216, 110, Ui.Navy);
            Ui.Button(root, "B  /  KICK", 1312, 733, 240, 110, Ui.Navy);
            Ui.Button(root, "EDIT MOVE", 630, 745, 330, 76, Ui.Yellow, "SimpleEditor");
            Ui.Text(root, "Stationary preview · controls show pressed states only", 465, 855, 690, 30, 20, Ui.White, false, TextAlignmentOptions.Center);
            return root;
        }
    }
}
