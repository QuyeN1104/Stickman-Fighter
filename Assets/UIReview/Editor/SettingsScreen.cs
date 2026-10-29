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
            Ui.Badge(root, "PREVIEW SETTINGS", 1170, 43, 380, Ui.Yellow);
            Ui.Panel(root, "AudioPanel", 48, 150, 860, 610, Ui.White);
            Ui.Text(root, "AUDIO", 86, 180, 640, 60, 36, Ui.Navy, true);
            Ui.Text(root, "Set the balance that feels right.", 86, 246, 760, 36, 24, Ui.Slate);
            Ui.Slider(root, "Master volume", 86, 320, 760, 0.8f);
            Ui.Slider(root, "Music", 86, 430, 760, 0.55f);
            Ui.Slider(root, "Sound effects", 86, 540, 760, 0.75f);
            Ui.Toggle(root, "Mute all audio", 86, 666, 760, false);

            Ui.Panel(root, "ComfortPanel", 932, 150, 620, 610, Ui.White);
            Ui.Text(root, "COMFORT", 970, 180, 540, 60, 36, Ui.Navy, true);
            Ui.Text(root, "Keep the action comfortable.", 970, 246, 520, 36, 24, Ui.Slate);
            Ui.Toggle(root, "Camera shake", 970, 330, 530, false);
            Ui.Text(root, "Off by default", 970, 398, 500, 34, 22, Ui.Slate);
            Ui.Toggle(root, "Reduced motion", 970, 478, 530, true);
            Ui.Text(root, "A calmer interface", 970, 546, 500, 34, 22, Ui.Slate);
            Ui.Panel(root, "PreviewNotice", 970, 618, 540, 100, Ui.Mist);
            Ui.Text(root, "UI only · no audio is playing\nValues are not saved.", 992, 635, 495, 68, 23, Ui.Slate);

            Ui.Text(root, "Sliders and toggles preview visual states only.", 50, 805, 1030, 48, 24, Ui.Slate);
            Ui.Button(root, "DONE", 1200, 798, 350, 74, Ui.Yellow, "Back");
            return root;
        }
    }
}
