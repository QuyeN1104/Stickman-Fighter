using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class OverlayScreens
    {
        public static RectTransform BuildSaveDialog()
        {
            var root = Dialog("SaveDialog", "SAVE YOUR MOVE", "Give your next great move a name.");
            Ui.Text(root, "MOVE NAME", 500, 343, 600, 34, 22, Ui.Slate, true);
            var nameField = Ui.Panel(root, "MockNameField", 500, 392, 600, 82, Ui.Mist);
            nameField.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            nameField.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var input = nameField.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = nameField.GetComponent<UnityEngine.UI.Image>();
            input.textViewport = nameField;
            input.textComponent = Ui.Text(nameField, "", 24, 12, 552, 58, 30, Ui.Navy, true);
            input.characterLimit = 32;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.text = "Quick jab";
            Ui.Text(root, "Name field and save are a visual preview.\nNo move data will be written.", 500, 498, 600, 72, 23, Ui.Slate, false, TextAlignmentOptions.Center);
            Ui.Button(root, "CANCEL", 500, 600, 250, 76, Ui.Mist, "Back");
            Ui.Button(root, "PREVIEW SAVE", 770, 600, 330, 76, Ui.Yellow, "Library");
            Ui.Button(root, "Preview error state", 602, 690, 396, 40, Ui.White, "SaveError");
            return root;
        }
    }
}
