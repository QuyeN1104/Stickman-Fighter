using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter.UIReview
{
    public sealed partial class Round3UiReview
    {
        public void Build()
        {
            float[] values = { thighLength, shinLength, torsoLength, upperArmLength, forearmLength, headDiameter, limbWidth, stanceWidth };
            Array.Copy(values, proportions, values.Length);
            if (transform.Find("Canvas") != null) return;
            if (font == null || rounded == null || circle == null)
                throw new InvalidOperationException("Round 3 review requires the project's existing UI assets.");
            var canvasRoot = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasRoot.transform.SetParent(transform, false);
            canvasRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasRoot.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            var backdrop = Panel(canvasRoot.transform, "Backdrop", 0, 0, 1600, 900, Aqua);
            backdrop.GetComponent<UnityEngine.UI.Image>().sprite = null;
            backdrop.anchorMin = Vector2.zero; backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            frame = Rect(canvasRoot.transform, "Frame", 0, 0, 1600, 900);
            frame.anchorMin = frame.anchorMax = new Vector2(.5f, .5f);
            frame.pivot = new Vector2(.5f, .5f); frame.anchoredPosition = Vector2.zero;
            Label(frame, "Brand", "STICK FIGHTER  /  CONTROL LAB", 40, 20, 1000, 46, 32, Navy, true);
            Label(frame, "ReviewBadge", "UI REVIEW", 1370, 26, 190, 34, 22, Teal, true);
            string[] titles = { "Battle", "Body / Inspector", "Move editor", "Library" };
            string[] ids = { "Battle", "Body", "Editor", "Library" };
            for (int i = 0; i < ids.Length; i++) Button(frame, "Tab" + ids[i], titles[i], 40 + i * 270, 82, 250, 52, Color.white);
            pages = Rect(frame, "Pages", 0, 145, 1600, 710);
            BuildBattle(); BuildBody(); BuildEditor(); BuildLibrary(); BuildBindings();
            Label(frame, "Status", "Tap, or hold and drag. Sample UI only.", 40, 858, 1520, 34, 22, Navy);
            var input = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            input.transform.SetParent(transform, false);
            input.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
            Redraw(); Show("Battle");
        }

        private void BuildBattle()
        {
            var root = Rect(pages, "Battle", 0, 0, 1600, 710);
            Panel(root, "PlayerPlate", 40, 10, 520, 115, Color.white);
            Label(root, "Player", "YOU", 60, 16, 440, 32, 26, Navy, true);
            Panel(root, "HealthTrack", 60, 58, 470, 18, Mist);
            Panel(root, "Health", 60, 58, 470, 18, Navy);
            Panel(root, "StaminaTrack", 60, 92, 470, 12, Mist);
            Panel(root, "Stamina", 60, 92, 470, 12, Teal);
            Label(root, "StaminaLabel", "ST  100 / 100", 320, 17, 210, 30, 20, Teal);
            Panel(root, "OpponentPlate", 1040, 10, 520, 115, Color.white);
            Label(root, "Opponent", "PRACTICE DUMMY", 1060, 18, 470, 32, 25, Coral, true);
            Panel(root, "OpponentHealth", 1060, 58, 470, 18, Coral);
            Label(root, "Timer", "00:48", 680, 15, 250, 60, 44, Navy, true);
            Label(root, "TimerHint", "TRAINING PREVIEW", 650, 78, 300, 35, 20, Teal);
            Panel(root, "Floor", 0, 430, 1600, 280, Teal);
            Panel(root, "FloorEdge", 0, 426, 1600, 4, Navy);
            Rect(root, "PlayerFigure", 320, 30, 500, 400);
            Rect(root, "OpponentFigure", 780, 30, 500, 400);
            Button(root, "Left", "LEFT", 40, 585, 140, 100, Color.white);
            Button(root, "Right", "RIGHT", 200, 585, 140, 100, Color.white);
            Button(root, "Jump", "JUMP", 365, 585, 180, 100, Yellow);
            Button(root, "Bindings", "SET CONTROLS", 630, 585, 270, 100, Color.white);
            var guard = Button(root, "Guard", "HOLD GUARD", 940, 585, 245, 100, Yellow);
            guard.gameObject.AddComponent<Round3GesturePreview>().Configure("GUARD", true);
            for (int i = 0; i < 4; i++)
            {
                string slot = ((char)('A' + i)).ToString();
                var button = Button(root, slot, slot, 1230 + i % 2 * 165, 445 + i / 2 * 125, 145, 110, Navy);
                button.GetComponentInChildren<TextMeshProUGUI>().color = Color.white;
                button.gameObject.AddComponent<Round3GesturePreview>().Configure(slot);
            }
            Label(root, "GestureHint", "TAP  /  HOLD + UP, RIGHT, DOWN, LEFT", 600, 465, 570, 60, 23, Color.white, true);
        }

        private void BuildBody()
        {
            var root = Rect(pages, "Body", 0, 0, 1600, 710);
            Panel(root, "Controls", 40, 10, 580, 690, Color.white);
            Label(root, "Heading", "BODY PROPORTIONS", 65, 20, 530, 45, 32, Navy, true);
            float[] minimum = { .35f, .35f, .55f, .25f, .25f, .35f, .10f, .25f };
            float[] maximum = { .95f, .95f, 1.20f, .70f, .70f, .75f, .28f, .75f };
            for (int i = 0; i < parameters.Length; i++)
                Slider(root, "Proportion" + i, parameters[i], 70, 77 + i * 75, 515, minimum[i], maximum[i], proportions[i]);
            Panel(root, "PreviewSurface", 650, 10, 910, 690, Mist);
            Rect(root, "BodyFigure", 670, 20, 570, 650);
            Label(root, "LongLegs", "LONGER LEGS\n0.64 + 0.64", 1240, 110, 270, 100, 30, Navy, true);
            Label(root, "Balance", "No foot shapes.\nTwo support points.\nKnees stay bent.", 1240, 270, 270, 150, 25, Slate);
            Button(root, "Guides", "CONTACT GUIDES", 1220, 500, 300, 58, Color.white);
            Button(root, "ResetBody", "RESET PREVIEW", 1220, 575, 300, 58, Yellow);
        }

        private void BuildEditor()
        {
            var root = Rect(pages, "Editor", 0, 0, 1600, 710);
            Panel(root, "PoseSurface", 40, 10, 670, 510, Mist);
            Rect(root, "EditorFigure", 70, 20, 600, 480);
            Label(root, "Heading", "CREATE A MOVE", 750, 15, 750, 45, 34, Navy, true);
            string[] kinds = { "Punch", "Kick", "Guard" };
            for (int i = 0; i < kinds.Length; i++) Button(root, "Kind" + kinds[i], kinds[i].ToUpperInvariant(), 750 + i * 265, 75, 245, 60, Color.white);
            Label(root, "GuardInfo", "GUARD\nHead: normal damage\nBody 30%  /  arms 15%  /  legs 40%", 750, 163, 790, 130, 28, Navy, true);
            Label(root, "Cost", "Movement into pose: 0.84 units\nEntry cost: 17 ST\nHolding a still pose adds no movement cost.", 750, 310, 790, 110, 25, Slate);
            Button(root, "HeadHit", "PREVIEW HEAD HIT", 750, 440, 370, 65, Color.white);
            Button(root, "BodyHit", "PREVIEW BODY HIT", 1140, 440, 390, 65, Yellow);
            Label(root, "FrameCount", "FRAMES  8 / 20", 50, 545, 700, 46, 30, Navy, true);
            Button(root, "RemoveFrame", "- FRAME", 1080, 540, 210, 52, Color.white);
            Button(root, "AddFrame", "+ FRAME", 1310, 540, 220, 52, Yellow);
            for (int i = 0; i < 20; i++) Button(root, "Frame" + i, (i + 1).ToString(), 50 + i * 75, 610, 65, 60, Color.white);
        }

        private void BuildLibrary()
        {
            var root = Rect(pages, "Library", 0, 0, 1600, 710);
            Label(root, "Heading", "MY MOVES", 40, 10, 900, 50, 36, Navy, true);
            Label(root, "Count", "12 / 50 MOVES", 1140, 15, 400, 42, 30, Teal, true);
            for (int i = 0; i < 6; i++)
            {
                float x = 40 + i % 3 * 515, y = 95 + i / 3 * 210;
                var card = Panel(root, "Card" + i, x, y, 490, 185, Color.white);
                Label(card, "Kind", i >= 4 ? "GUARD" : i >= 2 ? "KICK" : "PUNCH", 24, 18, 430, 35, 22, Teal, true);
                Label(card, "Name", moves[new[] { 0, 2, 4, 5, 10, 11 }[i]], 24, 62, 430, 52, 30, Navy, true);
                Label(card, "Frames", "8 / 20 FRAMES", 24, 125, 430, 34, 23, Slate);
            }
            Button(root, "NewMove", "SAVE AS NEW", 40, 560, 410, 75, Yellow);
            Button(root, "FullLibrary", "PREVIEW 50 / 50", 480, 560, 410, 75, Color.white);
            Label(root, "LimitHint", "Up to 50 moves. Up to 20 frames per move.", 40, 655, 1500, 40, 26, Navy);
        }

        private void BuildBindings()
        {
            var root = Rect(pages, "Bindings", 0, 0, 1600, 710);
            Label(root, "Heading", "4 BUTTONS / 20 GESTURE SLOTS", 40, 10, 1500, 50, 34, Navy, true);
            for (int slot = 0; slot < 4; slot++)
            {
                Label(root, "Slot" + slot, ((char)('A' + slot)).ToString(), 60 + slot * 390, 85, 330, 55, 38, Navy, true);
                for (int gesture = 0; gesture < 5; gesture++)
                {
                    int index = slot * 5 + gesture;
                    Button(root, "Binding" + index, choices[gesture] + ": " + moves[bindings[index]],
                        40 + slot * 390, 155 + gesture * 88, 370, 72, Color.white);
                }
            }
            Label(root, "Hint", "Click a binding to cycle sample moves. Release a gesture to select it.", 40, 630, 1500, 40, 25, Navy);
        }
    }
}
