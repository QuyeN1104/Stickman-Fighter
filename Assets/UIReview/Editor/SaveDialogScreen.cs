using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class OverlayScreens
    {
        public static RectTransform BuildSaveDialog()
        {
            var root = Dialog("SaveDialog", "SAVE MOVE", "");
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
            Ui.Button(root, "CANCEL", 500, 580, 250, 78, Ui.Mist, "Back");
            Ui.Button(root, "SAVE", 770, 580, 330, 78, Ui.Yellow, "Library");
            return root;
        }
    }
}
