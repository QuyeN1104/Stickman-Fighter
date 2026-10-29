using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class AdditionalStates
    {
        public static RectTransform BuildReady()
        {
            var root = Dialog("Ready", "READY TO SPAR?", "A little practice. A lot of possibility.");
            Ui.Stickman(root, 490, 322, 0.54f, Ui.Navy, "guard");
            Ui.Stickman(root, 978, 322, 0.54f, Ui.Teal, "guard", false);
            Ui.Text(root, "VS", 725, 364, 150, 74, 52, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, "YOU", 465, 513, 210, 38, 25, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, "COMPUTER", 925, 513, 210, 38, 25, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, "Example matchup · no countdown or battle is running", 445, 560, 710, 34, 22, Ui.Slate, false, TextAlignmentOptions.Center);
            Ui.Button(root, "BACK", 500, 620, 228, 76, Ui.Mist, "FightModes");
            Ui.Button(root, "START PREVIEW", 748, 620, 352, 76, Ui.Yellow, "Battle");
            return root;
        }
    }
}
