using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class OverlayScreens
    {
        public static RectTransform BuildUnavailable()
        {
            var root = Dialog("Unavailable", "COMING SOON", "");
            Ui.Badge(root, "IN DEVELOPMENT", 625, 348, 350, Ui.Yellow);
            Ui.Text(root, "Local 1v1 and Online Multiplayer\nare coming in a future update.", 470, 430, 660, 110, 28, Ui.Slate, false, TextAlignmentOptions.Center);
            Ui.Button(root, "BACK", 500, 590, 600, 80, Ui.Yellow, "FightModes");
            return root;
        }
    }
}
