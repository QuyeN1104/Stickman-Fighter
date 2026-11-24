using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class OverlayScreens
    {
        public static RectTransform BuildPause()
        {
            var root = Dialog("Pause", "PAUSED", "");
            Ui.Button(root, "RESUME", 500, 352, 600, 84, Ui.Yellow, "Back");
            Ui.Button(root, "SETTINGS", 500, 456, 600, 78, Ui.Mist, "Settings");
            Ui.Button(root, "HOME", 500, 554, 600, 78, Ui.Navy, "Home");
            return root;
        }
    }
}
