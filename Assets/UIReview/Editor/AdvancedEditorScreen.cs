using TMPro;
using UnityEngine;

namespace StickFighter.UIReview.Editor
{
    public static class AdvancedEditorScreen
    {
        public static RectTransform Build()
        {
            var root = SimpleEditorScreen.BuildShell("AdvancedEditor", "Custom kick", true, out var canvas, out var inspector);
            Ui.Stickman(canvas, 254, 30, 1.04f, new Color(Ui.Teal.r, Ui.Teal.g, Ui.Teal.b, 0.14f), "guard");
            Ui.Stickman(canvas, 350, 30, 1.04f, Ui.Navy, "kick");
            Vector2 origin = new Vector2(350, 30);
            Vector2 hip = origin + new Vector2(104, 205) * 1.04f;
            Vector2 knee = origin + new Vector2(178, 190) * 1.04f;
            Vector2 foot = origin + new Vector2(228, 178) * 1.04f;
            Ui.Line(canvas, hip, knee, 5, Ui.Yellow);
            Ui.Line(canvas, knee, foot, 5, Ui.Yellow);
            Ui.Line(canvas, foot, new Vector2(710, 180), 3, Ui.Yellow);
            Ui.Circle(canvas, hip.x - 8, hip.y - 8, 16, Ui.Yellow);
            Ui.Circle(canvas, knee.x - 13, knee.y - 13, 26, Ui.Yellow);
            Ui.Circle(canvas, knee.x - 6, knee.y - 6, 12, Ui.Navy);
            Ui.Circle(canvas, foot.x - 16, foot.y - 16, 32, Ui.Yellow);
            Ui.Circle(canvas, foot.x - 7, foot.y - 7, 14, Ui.Navy);
            Ui.Text(canvas, "TARGET POSE", 24, 18, 300, 36, 20, Ui.Slate, true);
            Ui.Badge(canvas, "Foot target", 698, 138, 210, Ui.White);
            Ui.Text(canvas, "Build a move, one key at a time", 24, 410, 730, 28, 22, Ui.Slate);

            Ui.Text(inspector, "RIGHT KNEE", 24, 20, 302, 40, 27, Ui.Navy, true);
            Ui.Text(inspector, "Angle", 24, 80, 160, 36, 24, Ui.Slate);
            Ui.Text(inspector, "38°", 182, 72, 144, 56, 36, Ui.Navy, true, TextAlignmentOptions.Right);
            SimpleEditorScreen.DrawAngleSlider(inspector, 24, 148, 302, 0.56f);
            Ui.Text(inspector, "Interpolation", 24, 242, 300, 34, 24, Ui.Slate);
            Ui.Button(inspector, "Smooth  v", 24, 288, 302, 64, Ui.Mist);
            Ui.Text(inspector, "Advanced view preview", 24, 380, 304, 42, 20, Ui.Slate);

            var timeline = Ui.Panel(root, "AdvancedTimeline", 24, 594, 1552, 282, Ui.Navy);
            Ui.Button(timeline, "Play", 20, 14, 104, 64, Ui.White);
            Ui.Text(timeline, "0.28 / 0.80 s", 146, 26, 314, 40, 28, Ui.White, true);
            Ui.Text(timeline, "JOINT TRACKS", 476, 28, 300, 36, 21, Ui.Mist, true);
            Ui.Button(timeline, "+ Key", 1112, 14, 180, 64, Ui.Yellow);
            Ui.Button(timeline, "Delete", 1308, 14, 220, 64, Ui.White);

            var trackNames = new[] { "Body", "Right hip", "Right knee", "Right ankle" };
            float[] times = { 0f, 0.2f, 0.4f, 0.6f, 0.8f };
            const float startX = 300f;
            const float spacing = 292f;
            for (int i = 0; i < times.Length; i++)
            {
                float x = startX + spacing * i;
                Ui.Text(timeline, times[i].ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), x - 28, 82, 64, 28, 19, Ui.Mist, false, TextAlignmentOptions.Center);
                Ui.Line(timeline, new Vector2(x, 112), new Vector2(x, 266), 1, new Color(1, 1, 1, 0.12f));
            }

            for (int row = 0; row < trackNames.Length; row++)
            {
                float y = 128 + row * 40;
                if (row == 2)
                {
                    Ui.Panel(timeline, "SelectedTrack", 12, y - 3, 1528, 38, new Color(Ui.Aqua.r, Ui.Aqua.g, Ui.Aqua.b, 0.22f), false);
                    Ui.Panel(timeline, "TrackMarker", 12, y - 3, 6, 38, Ui.Yellow, false);
                }
                Ui.Text(timeline, trackNames[row], 28, y - 1, 236, 34, 22, row == 2 ? Ui.Yellow : Ui.White, row == 2);
                Ui.Line(timeline, new Vector2(278, y + 15), new Vector2(1514, y + 15), 2, new Color(1, 1, 1, 0.24f));
                for (int key = 0; key < times.Length; key++)
                {
                    AddKey(timeline, startX + spacing * key, y + 15, row == 2 ? Ui.Yellow : Ui.Mist);
                }
            }

            const float playhead = startX + spacing * 1.4f;
            Ui.Line(timeline, new Vector2(playhead, 112), new Vector2(playhead, 272), 3, Ui.Yellow);
            AddKey(timeline, playhead, 223, Ui.Yellow);
            return root;
        }

        private static void AddKey(Transform parent, float centerX, float centerY, Color color)
        {
            var key = Ui.Panel(parent, "Key", centerX - 9, centerY - 9, 18, 18, color, false);
            key.pivot = new Vector2(0.5f, 0.5f);
            key.anchoredPosition = new Vector2(centerX, -centerY);
            key.localRotation = Quaternion.Euler(0, 0, 45);
        }
    }
}
