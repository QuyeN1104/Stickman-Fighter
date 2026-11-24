using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class AdditionalStates
    {
        public static RectTransform BuildSaveError()
        {
            var root = Dialog("SaveError", "SAVE FAILED", "");
            Ui.Panel(root, "ErrorExplanation", 500, 360, 600, 160, Ui.Mist);
            Ui.Text(root, "Could not save this move.\nCheck available storage or try a different name.", 525, 390, 550, 100, 24, Ui.Slate, false, TextAlignmentOptions.Center);
            Ui.Button(root, "BACK", 500, 580, 230, 78, Ui.Mist, "Back");
            Ui.Button(root, "RETRY", 750, 580, 350, 78, Ui.Yellow, "SaveDialog");
            return root;
        }
    }
}
