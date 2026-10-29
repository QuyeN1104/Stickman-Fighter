using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static class BattleScreen
    {
        public static RectTransform Build()
        {
            var root = Ui.Root("Battle", Ui.Aqua);
            Ui.Panel(root, "Player Name Surface", 32, 20, 540, 94, Ui.White);
            Ui.Panel(root, "Opponent Name Surface", 1024, 20, 540, 94, Ui.White);
            Ui.Text(root, "YOU", 48, 26, 280, 40, 28, Ui.Navy, true);
            Ui.Text(root, "COMPUTER", 1140, 26, 410, 40, 28, Ui.Navy, true, TextAlignmentOptions.Right);
            Ui.Panel(root, "PlayerHealthTrack", 48, 80, 510, 22, Ui.White);
            Ui.Panel(root, "PlayerHealthFill", 48, 80, 430, 22, Ui.Navy);
            Ui.Panel(root, "OpponentHealthTrack", 1040, 80, 510, 22, Ui.White);
            Ui.Panel(root, "OpponentHealthFill", 1190, 80, 360, 22, Ui.Coral);
            Ui.Panel(root, "TimerPlate", 690, 20, 220, 100, Ui.White);
            Ui.Text(root, "00:48", 705, 24, 190, 58, 42, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(root, "MOCK ROUND", 705, 82, 190, 24, 18, Ui.Slate, true, TextAlignmentOptions.Center);
            Ui.Badge(root, "UI PREVIEW · NO MATCH LOGIC", 540, 150, 520, Ui.Yellow);
            Ui.Button(root, "BACK", 48, 143, 154, 64, Ui.White, "FightModes");
            Ui.Button(root, "PAUSE", 1340, 143, 212, 64, Ui.Navy, "Pause");
            Ui.Button(root, "Preview defeat", 1120, 143, 204, 64, Ui.White, "Defeat");

            Ui.Panel(root, "Floor", 0, 647, 1600, 253, Ui.Teal, false);
            Ui.Panel(root, "FloorLine", 0, 642, 1600, 6, Ui.Navy, false);
            Ui.Stickman(root, 478, 276, 1.08f, Ui.Navy, "guard");
            Ui.Stickman(root, 920, 276, 1.08f, Ui.Coral, "punch", false);
            Ui.Text(root, "Quick jab  +  Front kick", 52, 670, 560, 38, 24, Ui.White, true);
            Ui.Text(root, "VS COMPUTER", 1120, 670, 430, 38, 24, Ui.White, true, TextAlignmentOptions.Right);

            Ui.Button(root, "LEFT", 42, 733, 148, 110, Ui.White);
            Ui.Button(root, "RIGHT", 202, 733, 148, 110, Ui.White);
            Ui.Button(root, "JUMP", 374, 733, 170, 110, Ui.Yellow);
            Ui.Button(root, "A  /  JAB", 1080, 733, 216, 110, Ui.Navy);
            Ui.Button(root, "B  /  KICK", 1312, 733, 240, 110, Ui.Navy);
            Ui.Button(root, "PREVIEW RESULT", 630, 745, 330, 76, Ui.Yellow, "Results");
            Ui.Text(root, "Static match layout · timer, health and fighters are sample data", 400, 855, 800, 30, 20, Ui.White, false, TextAlignmentOptions.Center);
            return root;
        }
    }
}
