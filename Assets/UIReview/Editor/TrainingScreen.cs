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
            Ui.Text(root, "Practice your loadout", 50, 103, 650, 42, 24, Ui.Navy);
            var homeSp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/StickFighter/Content/Sprites/UI/Icons/icon-home.png");
            var homeBtn = Ui.Button(root, homeSp != null ? "" : "HOME", 1226, 38, 96, 68, Ui.White, "Home");
            homeBtn.gameObject.name = "Button HOME";
            if (homeSp != null)
            {
                var hIcon = Ui.Panel(homeBtn.transform, "HomeIcon", 24, 10, 48, 48, Color.white, false);
                var hImg = hIcon.GetComponent<UnityEngine.UI.Image>();
                hImg.sprite = homeSp; hImg.preserveAspect = true;
            }
            var resetSp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/StickFighter/Content/Sprites/UI/Icons/icon-reset.png");
            var resetBtn = Ui.Button(root, resetSp != null ? "" : "RESET", 1338, 38, 96, 68, Ui.White, "ResetPreview");
            resetBtn.gameObject.name = "Button RESET";
            if (resetSp != null)
            {
                var rIcon = Ui.Panel(resetBtn.transform, "ResetIcon", 24, 10, 48, 48, Color.white, false);
                var rImg = rIcon.GetComponent<UnityEngine.UI.Image>();
                rImg.sprite = resetSp; rImg.preserveAspect = true;
            }
            var pauseSp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/StickFighter/Content/Sprites/UI/Icons/icon-pause.png");
            var pauseBtn = Ui.Button(root, pauseSp != null ? "" : "PAUSE", 1450, 38, 96, 68, Ui.Navy, "Pause");
            pauseBtn.gameObject.name = "Button PAUSE";
            if (pauseSp != null)
            {
                var pIcon = Ui.Panel(pauseBtn.transform, "PauseIcon", 24, 10, 48, 48, Color.white, false);
                var pImg = pIcon.GetComponent<UnityEngine.UI.Image>();
                pImg.sprite = pauseSp; pImg.preserveAspect = true;
            }

            Ui.Panel(root, "Floor", 0, 647, 1600, 253, Ui.Teal, false);
            Ui.Panel(root, "FloorLine", 0, 642, 1600, 6, Ui.Navy, false);
            Ui.Line(root, new Vector2(100, 700), new Vector2(1500, 700), 2, new Color(1, 1, 1, 0.15f));
            Ui.Stickman(root, 470, 276, 1.08f, new Color(0.02f, 0.11f, 0.28f, 0.12f), "guard");
            Ui.Stickman(root, 545, 276, 1.08f, Ui.Navy, "punch");
            Ui.Stickman(root, 940, 310, 0.98f, Ui.Coral, "guard", false);
            Ui.Text(root, "YOU", 588, 600, 220, 36, 24, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, "TRAINING DUMMY", 905, 222, 320, 38, 26, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Panel(root, "DummyHealthTrack", 940, 268, 240, 14, new Color(1, 1, 1, 0.7f));
            Ui.Panel(root, "DummyHealthFill", 940, 268, 176, 14, Ui.Coral);

            Ui.Button(root, "LEFT", 42, 733, 148, 110, Ui.White);
            Ui.Button(root, "RIGHT", 202, 733, 148, 110, Ui.White);
            Ui.Button(root, "JUMP", 374, 733, 170, 110, Ui.Yellow);
            Ui.Button(root, "A  /  JAB", 1080, 733, 216, 110, Ui.Navy);
            Ui.Button(root, "B  /  KICK", 1312, 733, 240, 110, Ui.Navy);
            Ui.Button(root, "EDIT MOVE", 630, 745, 330, 76, Ui.Yellow, "SimpleEditor");
            return root;
        }
    }
}
