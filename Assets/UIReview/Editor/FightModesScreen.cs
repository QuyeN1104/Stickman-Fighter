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
            Ui.Button(root, "HOME", 1414f, 30f, 122f, 66f, Ui.White, "Home");
            Ui.Panel(root, "SubtitleSurface", 64f, 112f, 360f, 44f, Ui.Mist);
            Ui.Text(root, "Pick a way to play", 80f, 114f, 328f, 40f, 27f, Ui.Navy);

            Card(root, 64f, "VS COMPUTER", "Try the match-screen preview", "PREVIEW MATCH",
                "Ready", Ui.Yellow, "UI PREVIEW", Ui.Teal, true);
            Card(root, 564f, "LOCAL 1V1", "Two players. One device.", "COMING LATER",
                "Unavailable", Ui.Navy, "PLANNED MODE", Ui.Coral, false);
            Card(root, 1064f, "ONLINE", "Challenge players online.", "COMING LATER",
                "Unavailable", Ui.Coral, "PLANNED MODE", Ui.Coral, false);

            Ui.Panel(root, "MoreModes", 464f, 804f, 672f, 60f, Ui.Mist);
            Ui.Text(root, "+  More modes coming", 484f, 806f, 632f, 54f, 28f, Ui.Navy,
                true, TextAlignmentOptions.Center);
            return root;
        }

        private static void Card(RectTransform root, float x, string title, string caption,
            string action, string destination, Color actionColor, string badge, Color opponentColor,
            bool selected)
        {
            var outline = Ui.Panel(root, title + "Outline", x, 178f, 472f, 584f,
                selected ? Ui.Yellow : Ui.White);
            var card = Ui.Panel(outline, title, 8f, 8f, 456f, 568f, Ui.White);
            Ui.Badge(card, badge, 22f, 22f, 240f, selected ? Ui.Yellow : Ui.Mist);

            Ui.Line(card, new Vector2(26f, 298f), new Vector2(430f, 298f), 5f, Ui.Mist);
            Ui.Stickman(card, 35f, 84f, 0.64f, Ui.Navy, "guard");
            Ui.Stickman(card, 256f, 84f, 0.64f, opponentColor, "guard", false);
            Ui.Text(card, "VS", 192f, 160f, 72f, 66f, 38f, Ui.Navy, true,
                TextAlignmentOptions.Center);
            Ui.Line(card, new Vector2(197f, 127f), new Vector2(209f, 100f), 8f, Ui.Yellow);
            Ui.Line(card, new Vector2(245f, 121f), new Vector2(259f, 98f), 8f, Ui.Coral);

            Ui.Text(card, title, 20f, 322f, 416f, 62f, 39f, Ui.Navy, true,
                TextAlignmentOptions.Center);
            Ui.Text(card, caption, 20f, 388f, 416f, 54f, 23f, Ui.Slate,
                false, TextAlignmentOptions.Center);
            Ui.Button(card, action, 24f, 466f, 408f, 78f, actionColor, destination);
        }
    }
}
