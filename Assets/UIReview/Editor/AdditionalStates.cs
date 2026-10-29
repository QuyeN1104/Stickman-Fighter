using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class AdditionalStates
    {
        private static RectTransform Dialog(string id, string title, string subtitle)
        {
            var root = Ui.Root(id, new Color(Ui.Navy.r, Ui.Navy.g, Ui.Navy.b, 0.84f));
            root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            Ui.Panel(root, "DialogShadow", 392, 184, 832, 562, new Color(0, 0, 0, 0.12f));
            Ui.Panel(root, "DialogSurface", 384, 172, 832, 562, Ui.White);
            Ui.Panel(root, "Accent", 440, 210, 72, 8, Ui.Yellow);
            Ui.Text(root, title, 430, 236, 740, 60, 42, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, subtitle, 440, 298, 720, 38, 25, Ui.Slate, false, TextAlignmentOptions.Center);
            return root;
        }
    }
}
