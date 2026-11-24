using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class OverlayScreens
    {
        public static RectTransform BuildUnsavedDialog()
        {
            var root = Dialog("UnsavedDialog", "UNSAVED CHANGES", "");
            Ui.Panel(root, "DraftNotice", 500, 340, 600, 118, Ui.Mist);
            Ui.Text(root, "Leave the editor and discard your unsaved changes?", 524, 364, 552, 70, 24, Ui.Slate, false, TextAlignmentOptions.Center);
            Ui.Button(root, "KEEP EDITING", 500, 500, 600, 82, Ui.Yellow, "Back");
            Ui.Button(root, "DISCARD", 500, 602, 600, 78, Ui.Coral, "Templates");
            return root;
        }
    }
}
