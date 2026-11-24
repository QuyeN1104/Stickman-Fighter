using UnityEngine;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static class SettingsScreen
    {
        public static RectTransform Build()
        {
            var root = Ui.Root("Settings", Ui.Mist);
            Ui.Header(root, "SETTINGS", "Back");
            Ui.Panel(root, "AudioPanel", 48, 150, 860, 600, Ui.White);
            Ui.Text(root, "AUDIO", 86, 180, 640, 60, 36, Ui.Navy, true);
            Ui.Slider(root, "Master volume", 86, 280, 760, 0.8f);
            Ui.Slider(root, "Music", 86, 395, 760, 0.55f);
            Ui.Slider(root, "Sound effects", 86, 510, 760, 0.75f);
            Ui.Toggle(root, "Mute all audio", 86, 635, 760, false);

            Ui.Panel(root, "ComfortPanel", 932, 150, 620, 600, Ui.White);
            Ui.Text(root, "GAMEPLAY & COMFORT", 970, 180, 540, 60, 36, Ui.Navy, true);
            Ui.Toggle(root, "Camera shake", 970, 290, 530, true);
            Ui.Toggle(root, "Reduced motion", 970, 400, 530, false);

            Ui.Button(root, "DONE", 1200, 788, 350, 76, Ui.Yellow, "Back");
            return root;
        }
    }
}
