using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class AdditionalStates
    {
        public static RectTransform BuildDefeat()
        {
            var root = Dialog("Defeat", "DEFEAT", "Try a new move and go again.");
            Ui.Badge(root, "EXAMPLE RESULT", 625, 330, 350, Ui.Yellow);
            Ui.Text(root, "YOU  0  :  1  COMPUTER", 450, 405, 700, 60, 32, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Button(root, "REMATCH PREVIEW", 500, 492, 600, 76, Ui.Yellow, "Battle");
            Ui.Button(root, "EDIT MOVE", 500, 584, 286, 74, Ui.Mist, "SimpleEditor");
            Ui.Button(root, "HOME", 802, 584, 298, 74, Ui.Navy, "Home");
            Ui.Text(root, "Sample result · no match has been played", 450, 682, 700, 30, 21, Ui.Slate, false, TextAlignmentOptions.Center);
            return root;
        }
    }
}
