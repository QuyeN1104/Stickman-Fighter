using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class OverlayScreens
    {
        public static RectTransform BuildPause()
        {
            var root = Dialog("Pause", "TAKE A BREATHER", "The action can wait.");
            Ui.Button(root, "RESUME PREVIEW", 500, 360, 600, 82, Ui.Yellow, "Back");
            Ui.Button(root, "SETTINGS", 500, 460, 600, 76, Ui.Mist, "Settings");
            Ui.Button(root, "HOME", 500, 554, 600, 76, Ui.Navy, "Home");
            Ui.Text(root, "UI preview · no simulation is running", 470, 662, 660, 36, 22, Ui.Slate, false, TextAlignmentOptions.Center);
            return root;
        }
    }
}
