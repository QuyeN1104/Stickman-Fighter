using TMPro;
using UnityEngine;

namespace StickFighter.UIReview.Editor
{
    public static class AdvancedEditorScreen
    {
        public static RectTransform Build()
        {
            var root = SimpleEditorScreen.BuildShell("AdvancedEditor", "Custom kick", true, out var canvas, out var inspector);
            SimpleEditorScreen.DrawJointFigure(canvas, inspector, "kick", "Right knee", advanced: true);
            SimpleEditorScreen.BuildTransport(root, true);

            var selection = Ui.Panel(root, "TrackProperties", 0, 686, 300, 214, Ui.White, false);
            Ui.Text(selection, "SELECTED TRACK", 20, 10, 260, 28, 20, Ui.Slate, true);
            Ui.Text(selection, "Right knee", 20, 42, 260, 38, 28, Ui.Navy, true);
            Ui.Text(selection, "Frame 17", 20, 90, 130, 32, 22, Ui.Navy);
            Ui.Text(selection, "0.28 s", 168, 90, 112, 32, 22, Ui.Slate, false, TextAlignmentOptions.MidlineRight);
            var easing = Ui.Panel(selection, "Easing", 20, 136, 260, 58, Ui.Mist);
            Ui.Text(easing, "Easing: Smooth", 16, 0, 228, 58, 22, Ui.Navy);

            var timeline = Ui.Panel(root, "AdvancedTimeline", 302, 686, 1298, 214, Ui.Navy, false);

            var trackNames = new[] { "Body", "Right hip", "Right knee", "Right ankle" };
            float[] times = { 0f, 0.2f, 0.4f, 0.6f, 0.8f };
            const float startX = 220f;
            const float spacing = 260f;
            Ui.Text(timeline, "TRACK", 18, 4, 180, 30, 20, Ui.Mist, true);
            for (int i = 0; i < times.Length; i++)
            {
                float x = startX + spacing * i;
                Ui.Text(timeline, times[i].ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), x - 30, 4, 60, 30, 20, Ui.Mist, false, TextAlignmentOptions.Center);
                Ui.Line(timeline, new Vector2(x, 38), new Vector2(x, 204), 1, new Color(1, 1, 1, 0.14f));
            }

            for (int row = 0; row < trackNames.Length; row++)
            {
                float y = 44 + row * 40;
                if (row == 2)
                {
                    Ui.Panel(timeline, "SelectedTrack", 0, y - 1, 1298, 40, new Color(Ui.Aqua.r, Ui.Aqua.g, Ui.Aqua.b, 0.28f), false);
                    Ui.Panel(timeline, "TrackMarker", 0, y - 1, 5, 40, Ui.Yellow, false);
                }
                Ui.Text(timeline, trackNames[row], 18, y + 2, 180, 34, 22, row == 2 ? Ui.Yellow : Ui.White, row == 2);
                Ui.Line(timeline, new Vector2(210, y + 20), new Vector2(1276, y + 20), 2, new Color(1, 1, 1, 0.24f));
                for (int key = 0; key < times.Length; key++)
                {
                    AddKey(timeline, startX + spacing * key, y + 20, row == 2 ? Ui.Yellow : Ui.Mist);
                }
            }

            const float playhead = startX + spacing * 1.4f;
            Ui.Line(timeline, new Vector2(playhead, 38), new Vector2(playhead, 206), 3, Ui.Yellow);
            AddKey(timeline, playhead, 144, Ui.Yellow);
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
