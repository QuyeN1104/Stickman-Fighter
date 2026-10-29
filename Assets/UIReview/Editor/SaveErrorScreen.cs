using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class AdditionalStates
    {
        public static RectTransform BuildSaveError()
        {
            var root = Dialog("SaveError", "SAVE NEEDS ANOTHER TRY", "An example of a recoverable error.");
            Ui.Badge(root, "SAMPLE ERROR STATE", 590, 346, 420, Ui.Coral);
            Ui.Panel(root, "ErrorExplanation", 500, 410, 600, 150, Ui.Mist);
            Ui.Text(root, "Example: storage is unavailable.\nKeep editing or return to the save dialog.\nNo save was attempted in this preview.", 525, 430, 550, 112, 24, Ui.Slate, false, TextAlignmentOptions.Center);
            Ui.Button(root, "BACK", 500, 610, 230, 76, Ui.Mist, "Back");
            Ui.Button(root, "RETRY PREVIEW", 750, 610, 350, 76, Ui.Yellow, "SaveDialog");
            return root;
        }
    }
}
