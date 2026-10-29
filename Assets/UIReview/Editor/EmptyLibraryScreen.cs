using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class AdditionalStates
    {
        public static RectTransform BuildEmptyLibrary()
        {
            var root = Ui.Root("EmptyLibrary", Ui.Mist);
            Ui.Header(root, "MY MOVES", "Home");
            Ui.Badge(root, "EMPTY STATE PREVIEW", 1135, 43, 420, Ui.Yellow);
            Ui.Panel(root, "PoseCardShadow", 679, 213, 242, 258, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.12f));
            Ui.Panel(root, "PoseCard", 665, 199, 242, 258, Ui.White);
            Ui.Stickman(root, 695, 210, 0.67f, Ui.Navy, "guard");
            Ui.Text(root, "YOUR FIRST MOVE STARTS HERE", 250, 492, 1100, 78, 46, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, "Take a template. Make it yours.\nYour saved moves will appear in this space.", 400, 579, 800, 82, 27, Ui.Slate, false, TextAlignmentOptions.Center);
            Ui.Button(root, "CREATE A MOVE", 510, 693, 580, 88, Ui.Yellow, "Templates");
            Ui.Button(root, "VIEW SAMPLE MOVES", 610, 804, 380, 64, Ui.White, "Library");
            return root;
        }
    }
}
