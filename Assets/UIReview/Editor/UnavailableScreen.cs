using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class OverlayScreens
    {
        public static RectTransform BuildUnavailable()
        {
            var root = Dialog("Unavailable", "MORE WAYS TO PLAY", "Good things take a little practice.");
            Ui.Badge(root, "COMING LATER", 625, 348, 350, Ui.Yellow);
            Ui.Text(root, "Local 1v1 and Online are future modes.\nThis review shows their place in the UI;\nno battle or connection will start.", 470, 425, 660, 126, 27, Ui.Slate, false, TextAlignmentOptions.Center);
            Ui.Button(root, "BACK TO MODES", 500, 600, 600, 80, Ui.Yellow, "FightModes");
            return root;
        }
    }
}
