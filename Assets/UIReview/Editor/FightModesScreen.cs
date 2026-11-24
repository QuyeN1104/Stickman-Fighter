using TMPro;
using UnityEngine;

namespace StickFighter.UIReview.Editor
{
    public static class FightModesScreen
    {
        public static RectTransform Build()
        {
            var root = Ui.Root("FightModes", Ui.Aqua);
            Ui.Header(root, "CHOOSE YOUR FIGHT", "Home");
            var homeSp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/StickFighter/Content/Sprites/UI/Icons/icon-home.png");
            var homeBtn = Ui.Button(root, homeSp != null ? "" : "HOME", 1446f, 28f, 90f, 68f, Ui.White, "Home");
            homeBtn.gameObject.name = "Button HOME";
            if (homeSp != null)
            {
                var hIcon = Ui.Panel(homeBtn.transform, "HomeIcon", 21f, 10f, 48f, 48f, Color.white, false);
                var hImg = hIcon.GetComponent<UnityEngine.UI.Image>();
                hImg.sprite = homeSp;
                hImg.preserveAspect = true;
            }

            Card(root, 64f, "VS COMPUTER", "Battle AI opponent", "FIGHT",
                "Ready", Ui.Yellow, "SOLO", Ui.Teal, true);
            Card(root, 564f, "LOCAL 1V1", "2 players · 1 device", "SOON",
                "Unavailable", Ui.Navy, "COMING SOON", Ui.Coral, false);
            Card(root, 1064f, "ONLINE", "Ranked & casual duels", "SOON",
                "Unavailable", Ui.Coral, "COMING SOON", Ui.Coral, false);

            return root;
        }

        private static void Card(RectTransform root, float x, string title, string caption,
            string action, string destination, Color actionColor, string badge, Color opponentColor,
            bool selected)
        {
            var outline = Ui.Panel(root, title + "Outline", x, 178f, 472f, 604f,
                selected ? Ui.Yellow : Ui.White);
            var card = Ui.Panel(outline, title, 8f, 8f, 456f, 588f, Ui.White);
            Ui.Badge(card, badge, 22f, 22f, 200f, selected ? Ui.Yellow : Ui.Mist);

            Ui.Line(card, new Vector2(26f, 310f), new Vector2(430f, 310f), 5f, Ui.Mist);
            var leftFighter = Ui.Stickman(card, 35f, 92f, 0.64f, Ui.Navy, "guard");
            if (selected) leftFighter.gameObject.AddComponent<UiIdleMotion>();
            Ui.Stickman(card, 256f, 92f, 0.64f, opponentColor, "guard", false);
            Ui.Text(card, "VS", 192f, 168f, 72f, 66f, 38f, Ui.Navy, true,
                TextAlignmentOptions.Center);
            Ui.Line(card, new Vector2(197f, 135f), new Vector2(209f, 108f), 8f, Ui.Yellow);
            Ui.Line(card, new Vector2(245f, 129f), new Vector2(259f, 106f), 8f, Ui.Coral);

            Ui.Text(card, title, 20f, 334f, 416f, 62f, 39f, Ui.Navy, true,
                TextAlignmentOptions.Center);
            Ui.Text(card, caption, 20f, 400f, 416f, 54f, 23f, Ui.Slate,
                false, TextAlignmentOptions.Center);
            Ui.Button(card, action, 24f, 480f, 408f, 82f, actionColor, destination);
        }
    }
}
