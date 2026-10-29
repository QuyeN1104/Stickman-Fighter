using TMPro;
using UnityEngine;

namespace StickFighter.UIReview.Editor
{
    public static class TemplateScreen
    {
        public static RectTransform Build()
        {
            var root = Ui.Root("Templates", Ui.Aqua);
            Ui.Header(root, "CREATE A MOVE", "Home");
            Ui.Panel(root, "Subtitle Surface", 40, 108, 1080, 56, Ui.White);
            Ui.Text(root, "Start with a move. Make it your own.", 48, 112, 1050, 48, 28, Ui.Navy);
            Ui.Badge(root, "UI PREVIEW", 1310, 120, 242, Ui.White);

            CreateCard(root, 48, "01", "STRAIGHT PUNCH", "A quick starting point for your first move.", "punch", "SIMPLE", "SimpleEditor", true);
            CreateCard(root, 560, "02", "FRONT KICK", "Find your balance. Add your own style.", "kick", "SIMPLE", "SimpleEditor", false);
            CreateCard(root, 1072, "03", "START FRESH", "Your character. Your poses. Your timeline.", "ready", "ADVANCED", "AdvancedEditor", false);

            Ui.Panel(root, "Creation Hint Surface", 40, 804, 1270, 88, Ui.White);
            Ui.Text(root, "Two ways to create", 48, 812, 400, 40, 28, Ui.Navy, true);
            Ui.Text(root, "Simple starts with a template. Advanced starts with you.", 48, 852, 1240, 32, 23, Ui.Navy);
            return root;
        }

        private static void CreateCard(Transform root, float x, string number, string title, string description, string pose, string mode, string destination, bool selected)
        {
            var border = Ui.Panel(root, title, x, 188, 480, 594, selected ? Ui.Yellow : Ui.White);
            var card = Ui.Panel(border, "Content", 5, 5, 470, 584, Ui.White);
            var stage = Ui.Panel(card, "Pose", 20, 20, 430, 300, Ui.Mist);
            Ui.Line(stage, new Vector2(24, 270), new Vector2(406, 270), 3, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.22f));
            Ui.Stickman(stage, 117, 2, 0.79f, Ui.Navy, pose);
            Ui.Badge(stage, number, 16, 16, 62, selected ? Ui.Yellow : Ui.White);
            if (selected)
            {
                Ui.Badge(stage, "SELECTED", 268, 16, 146, Ui.Yellow);
            }

            Ui.Badge(card, mode, 24, 340, 150, mode == "ADVANCED" ? Ui.Mist : Ui.Yellow);
            Ui.Text(card, title, 24, 388, 428, 48, title == "STRAIGHT PUNCH" ? 31 : 34, Ui.Navy, true);
            Ui.Text(card, description, 24, 441, 420, 62, 24, Ui.Slate);
            Ui.Button(card, mode == "ADVANCED" ? "OPEN ADVANCED  >" : "MAKE IT MINE  >", 24, 516, 422, 64, selected ? Ui.Yellow : Ui.Navy, destination);
        }
    }
}
