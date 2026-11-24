using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class AdditionalStates
    {
        public static RectTransform BuildReady()
        {
            var root = Dialog("Ready", "READY?", "");
            var p1 = Ui.Stickman(root, 490, 310, 0.56f, Ui.Navy, "guard");
            p1.gameObject.AddComponent<UiIdleMotion>();
            var p2 = Ui.Stickman(root, 978, 310, 0.56f, Ui.Teal, "guard", false);
            p2.gameObject.AddComponent<UiIdleMotion>();
            Ui.Text(root, "VS", 725, 360, 150, 74, 54, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, "YOU", 465, 515, 210, 38, 26, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, "COMPUTER", 925, 515, 210, 38, 26, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Button(root, "BACK", 500, 610, 228, 78, Ui.Mist, "FightModes");
            Ui.Button(root, "FIGHT!", 748, 610, 352, 78, Ui.Yellow, "Battle");
            return root;
        }
    }
}
