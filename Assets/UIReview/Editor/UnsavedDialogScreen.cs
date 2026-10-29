using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class OverlayScreens
    {
        public static RectTransform BuildUnsavedDialog()
        {
            var root = Dialog("UnsavedDialog", "LEAVE THE EDITOR?", "Your draft deserves a second look.");
            Ui.Panel(root, "DraftNotice", 500, 352, 600, 118, Ui.Mist);
            Ui.Text(root, "This is a sample unsaved-changes state.\nNo real draft will be saved or discarded.", 524, 372, 552, 78, 24, Ui.Slate, false, TextAlignmentOptions.Center);
            Ui.Button(root, "KEEP EDITING", 500, 510, 600, 80, Ui.Yellow, "Back");
            Ui.Button(root, "LEAVE PREVIEW", 500, 610, 600, 76, Ui.Coral, "Templates");
            return root;
        }
    }
}
