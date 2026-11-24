using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class AdditionalStates
    {
        public static RectTransform BuildEmptyLibrary()
        {
            var root = Ui.Root("EmptyLibrary", Ui.Mist);
            Ui.Header(root, "CUSTOMIZE FIGHTER", "Home");
            Ui.Panel(root, "PoseCardShadow", 679, 213, 242, 258, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.12f));
            Ui.Panel(root, "PoseCard", 665, 199, 242, 258, Ui.White);
            var pose = Ui.Stickman(root, 695, 210, 0.67f, Ui.Navy, "guard");
            pose.gameObject.AddComponent<UiIdleMotion>();
            Ui.Text(root, "NO CUSTOM MOVES YET", 250, 492, 1100, 78, 46, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Button(root, "CREATE A MOVE", 510, 620, 580, 88, Ui.Yellow, "Templates");
            return root;
        }
    }
}
