using System;
using TMPro;
using UnityEngine;

namespace StickFighter.UIReview
{
    // A separate UI review scene with sample data, never a game entry point.
    public sealed class Round3UiReview : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite rounded, circle;
        [Header("Body Proportions")]
        [SerializeField, Range(.35f, .95f)] private float thighLength = .64f;
        [SerializeField, Range(.35f, .95f)] private float shinLength = .64f;
        [SerializeField, Range(.55f, 1.20f)] private float torsoLength = .83f;
        [SerializeField, Range(.25f, .70f)] private float upperArmLength = .40f;
        [SerializeField, Range(.25f, .70f)] private float forearmLength = .37f;
        [SerializeField, Range(.35f, .75f)] private float headDiameter = .52f;
        [SerializeField, Range(.10f, .28f)] private float limbWidth = .18f;
        [SerializeField, Range(.25f, .75f)] private float stanceWidth = .46f;
        private readonly float[] proportions = new float[8];
        private readonly string[] parameters = { "Thigh length", "Shin length", "Torso length", "Upper arm",
            "Forearm", "Head diameter", "Limb width", "Stance width" };
        private readonly string[] choices = { "Tap", "Up", "Right", "Down", "Left" };
        private readonly string[] moves = { "Quick jab", "Straight punch", "High jab", "Low jab", "High kick",
            "Front kick", "Sweep", "Back kick", "Combo", "Retreat strike", "Compact guard", "High guard" };
        private readonly int[] bindings = { 0, 2, 1, 3, 9, 4, 4, 5, 6, 7, 8, 2, 1, 6, 9, 10, 11, 10, 10, 11 };
        private static readonly Color Navy = Hex("061D49"), Aqua = Hex("1BD4E3"), Teal = Hex("087F9B"),
            Yellow = Hex("FFE83B"), Coral = Hex("FF6B57"), Mist = Hex("EAFBFC"), Slate = Hex("365872");
        private RectTransform frame, pages;
        private string page = "Battle", kind = "Guard";
        private int frames = 8, libraryCount = 12;
        private bool guarding, guides, guardSampleUsed;
        private bool wired;

        public void Configure(TMP_FontAsset textFont, Sprite panelSprite, Sprite circleSprite)
        {
            font = textFont; rounded = panelSprite; circle = circleSprite;
        }

        private void Awake() { Build(); Wire(); Redraw(); }
        private void Update()
        {
            if (frame == null) return;
            float[] values = { thighLength, shinLength, torsoLength, upperArmLength, forearmLength, headDiameter, limbWidth, stanceWidth };
            bool changed = false;
            for (int i = 0; i < values.Length; i++)
            {
                if (Mathf.Approximately(values[i], proportions[i])) continue;
                proportions[i] = values[i];
                pages.Find("Body/Proportion" + i).GetComponent<UnityEngine.UI.Slider>().SetValueWithoutNotify(values[i]);
                pages.Find("Body/Proportion" + i + "/Value").GetComponent<TextMeshProUGUI>().text = values[i].ToString("0.00");
                changed = true;
            }
            if (changed) Redraw();
        }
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

        private void Wire()
        {
            if (wired) return;
            wired = true;
            frame = transform.Find("Canvas/Frame") as RectTransform;
            pages = frame.Find("Pages") as RectTransform;
            foreach (string id in new[] { "Battle", "Body", "Editor", "Library" })
            {
                string target = id;
                FindButton(frame, "Tab" + id).onClick.AddListener(() => Show(target));
            }
            FindButton(pages, "Battle/Bindings").onClick.AddListener(() => Show("Bindings"));
            foreach (var gesture in GetComponentsInChildren<Round3GesturePreview>(true))
            {
                gesture.Selected += SelectGesture;
                gesture.Hovered += Status;
                gesture.Held += held => { guarding = held; guardSampleUsed |= held; RefreshStamina(); Redraw(); };
            }
            for (int i = 0; i < parameters.Length; i++)
            {
                int index = i;
                pages.Find("Body/Proportion" + i).GetComponent<UnityEngine.UI.Slider>().onValueChanged.AddListener(value =>
                {
                    SetBodyParameter(index, value);
                    proportions[index] = value;
                    pages.Find("Body/Proportion" + index + "/Value").GetComponent<TextMeshProUGUI>().text = value.ToString("0.00");
                    Redraw();
                });
            }
            FindButton(pages, "Body/Guides").onClick.AddListener(() => { guides = !guides; Redraw(); });
            FindButton(pages, "Body/ResetBody").onClick.AddListener(() =>
            {
                float[] defaults = { .64f, .64f, .83f, .40f, .37f, .52f, .18f, .46f };
                for (int i = 0; i < defaults.Length; i++)
                    pages.Find("Body/Proportion" + i).GetComponent<UnityEngine.UI.Slider>().value = defaults[i];
            });
            foreach (string value in new[] { "Punch", "Kick", "Guard" })
            {
                string type = value;
                FindButton(pages, "Editor/Kind" + value).onClick.AddListener(() => { kind = type; Redraw(); Status(type + " move selected"); });
            }
            FindButton(pages, "Editor/AddFrame").onClick.AddListener(() => { frames = Mathf.Min(20, frames + 1); RefreshLimits(); });
            FindButton(pages, "Editor/RemoveFrame").onClick.AddListener(() => { frames = Mathf.Max(2, frames - 1); RefreshLimits(); });
            FindButton(pages, "Editor/HeadHit").onClick.AddListener(() => Status("HEAD: 20 damage -> 20 damage. Guard never reduces head damage."));
            FindButton(pages, "Editor/BodyHit").onClick.AddListener(() => Status(kind == "Guard" ? "BODY: 20 damage -> 6 damage. Sample values." : "BODY: 20 damage. No guard."));
            FindButton(pages, "Library/NewMove").onClick.AddListener(() => { libraryCount = Mathf.Min(50, libraryCount + 1); RefreshLimits(); });
            FindButton(pages, "Library/FullLibrary").onClick.AddListener(() => { libraryCount = libraryCount == 50 ? 12 : 50; RefreshLimits(); });
            for (int i = 0; i < bindings.Length; i++)
            {
                int index = i;
                FindButton(pages, "Bindings/Binding" + i).onClick.AddListener(() =>
                {
                    bindings[index] = (bindings[index] + 1) % moves.Length;
                    FindButton(pages, "Bindings/Binding" + index).GetComponentInChildren<TextMeshProUGUI>().text =
                        choices[index % 5] + ": " + moves[bindings[index]];
                });
            }
            RefreshLimits(); RefreshStamina();
        }

        private void SetBodyParameter(int index, float value)
        {
            switch (index)
            {
                case 0: thighLength = value; break;
                case 1: shinLength = value; break;
                case 2: torsoLength = value; break;
                case 3: upperArmLength = value; break;
                case 4: forearmLength = value; break;
                case 5: headDiameter = value; break;
                case 6: limbWidth = value; break;
                case 7: stanceWidth = value; break;
            }
        }

        private void SelectGesture(string slot, string choice)
        {
            int index = (slot[0] - 'A') * 5 + Array.IndexOf(choices, choice);
            Status(slot + " / " + choice.ToUpperInvariant() + " : " + moves[bindings[index]]);
        }
        private void Status(string message) { frame.Find("Status").GetComponent<TextMeshProUGUI>().text = message; }
        private void Show(string target)
        {
            page = target;
            foreach (Transform child in pages) child.gameObject.SetActive(child.name == target);
            Redraw();
        }
        private void RefreshStamina()
        {
            var fill = (RectTransform)pages.Find("Battle/Stamina");
            fill.sizeDelta = new Vector2(guardSampleUsed ? 390 : 470, 12);
            pages.Find("Battle/StaminaLabel").GetComponent<TextMeshProUGUI>().text = guardSampleUsed ? "ST  83 / 100" : "ST  100 / 100";
            Status(guarding ? "Guard posture / entry cost 17 ST (sample)" : "Guard released");
        }
        private void RefreshLimits()
        {
            pages.Find("Editor/FrameCount").GetComponent<TextMeshProUGUI>().text = "FRAMES  " + frames + " / 20";
            FindButton(pages, "Editor/AddFrame").interactable = frames < 20;
            for (int i = 0; i < 20; i++) FindButton(pages, "Editor/Frame" + i).interactable = i < frames;
            pages.Find("Library/Count").GetComponent<TextMeshProUGUI>().text = libraryCount + " / 50 MOVES";
            FindButton(pages, "Library/NewMove").interactable = libraryCount < 50;
            pages.Find("Library/LimitHint").GetComponent<TextMeshProUGUI>().text = libraryCount == 50
                ? "Library full. Update an existing move or remove one before saving a new move."
                : "Up to 50 moves. Up to 20 frames per move.";
        }
        private void Redraw()
        {
            if (pages == null) return;
            DrawFigure(pages.Find("Battle/PlayerFigure") as RectTransform, Navy, guarding);
            DrawFigure(pages.Find("Battle/OpponentFigure") as RectTransform, Coral, true);
            DrawFigure(pages.Find("Body/BodyFigure") as RectTransform, Navy, true);
            DrawFigure(pages.Find("Editor/EditorFigure") as RectTransform, Navy, kind == "Guard");
            pages.Find("Body/LongLegs").GetComponent<TextMeshProUGUI>().text = "LEG LENGTH\n" + proportions[0].ToString("0.00") + " + " + proportions[1].ToString("0.00");
        }

        private void DrawFigure(RectTransform root, Color color, bool alert)
        {
            float total = proportions[0] + proportions[1] + proportions[2] + proportions[5] + .18f;
            float scale = Mathf.Min(155f, (root.rect.height - 55f) / total);
            float ground = root.sizeDelta.y - 10f, center = root.sizeDelta.x * .5f;
            float upper = proportions[0] * scale, lower = proportions[1] * scale, spread = proportions[7] * scale;
            float reach = (upper + lower) * .96f;
            Vector2 hip = new Vector2(center, ground - Mathf.Sqrt(reach * reach - spread * spread * .25f));
            Vector2 shoulder = hip + new Vector2(alert ? 6 : 0, -proportions[2] * scale);
            Vector2 head = shoulder + new Vector2(0, -(.13f + proportions[5] * .5f) * scale);
            float width = proportions[6] * scale;
            SetLine(root, "Torso", hip, shoulder, width * 1.2f, color);
            SetLine(root, "Neck", shoulder, head, width * .8f, color);
            SetCircle(root, "Head", head, proportions[5] * scale, color);
            SetCircle(root, "Eye", head + new Vector2(proportions[5] * scale * .2f, -3), 6, Color.white);
            for (int side = -1; side <= 1; side += 2)
            {
                string suffix = side < 0 ? "L" : "R";
                Vector2 start = hip + Vector2.right * side * 5;
                Vector2 contact = new Vector2(center + side * spread * .5f, ground);
                Vector2 delta = contact - start;
                float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
                Vector2 direction = delta.normalized;
                float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
                Vector2 knee = start + direction * along + new Vector2(direction.y, -direction.x)
                    * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
                SetLine(root, "Thigh" + suffix, start, knee, width, color);
                SetLine(root, "Shin" + suffix, knee, contact, width, color);
                SetCircle(root, "Guide" + suffix, contact, guides ? 10 : 0, Yellow);
                Vector2 elbow = shoulder + new Vector2(side * .19f * scale, proportions[3] * scale * .82f);
                Vector2 hand = alert ? shoulder + new Vector2((side < 0 ? -.13f : .27f) * scale, -.18f * scale)
                    : elbow + new Vector2(.10f * scale, proportions[4] * scale * .85f);
                SetLine(root, "UpperArm" + suffix, shoulder, elbow, width, color);
                SetLine(root, "Forearm" + suffix, elbow, hand, width, color);
            }
        }

        private RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 5; rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); return rect;
        }
        private RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rect = Rect(parent, name, x, y, w, h);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = rounded; image.type = UnityEngine.UI.Image.Type.Sliced; image.color = color; image.raycastTarget = false; return rect;
        }
        private TextMeshProUGUI Label(Transform parent, string name, string text, float x, float y, float w, float h, float size, Color color, bool bold = false)
        {
            var label = Rect(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; label.raycastTarget = false; return label;
        }
        private UnityEngine.UI.Button Button(Transform parent, string name, string text, float x, float y, float w, float h, Color color)
        {
            var root = Panel(parent, name, x, y, w, h, color);
            var image = root.GetComponent<UnityEngine.UI.Image>(); image.raycastTarget = true;
            var button = root.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            var label = Label(root, "Label", text, 8, 0, w - 16, h, w < 90 ? 23 : 25, Navy, true);
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }
        private void Slider(Transform parent, string name, string text, float x, float y, float w, float min, float max, float value)
        {
            var root = Panel(parent, name, x, y, w, 66, Mist);
            root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
            Label(root, "Title", text, 5, 0, w - 120, 32, 22, Navy);
            Label(root, "Value", value.ToString("0.00"), w - 100, 0, 100, 32, 22, Navy, true);
            Panel(root, "Track", 15, 44, w - 30, 8, Aqua);
            var area = Rect(root, "HandleArea", 15, 30, w - 30, 34);
            var handle = Panel(area, "Handle", 0, 0, 28, 34, Navy);
            handle.pivot = new Vector2(.5f, .5f);
            handle.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            slider.minValue = min; slider.maxValue = max; slider.value = value;
        }
        private void SetLine(RectTransform root, string name, Vector2 a, Vector2 b, float width, Color color)
        {
            var rect = root.Find(name) as RectTransform ?? Panel(root, name, 0, 0, 1, 1, color);
            Vector2 delta = b - a;
            rect.pivot = new Vector2(0, .5f); rect.anchoredPosition = new Vector2(a.x, -a.y);
            rect.sizeDelta = new Vector2(delta.magnitude, width);
            rect.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }
        private void SetCircle(RectTransform root, string name, Vector2 center, float diameter, Color color)
        {
            var rect = root.Find(name) as RectTransform ?? Panel(root, name, 0, 0, 1, 1, color);
            rect.GetComponent<UnityEngine.UI.Image>().sprite = circle;
            rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = new Vector2(center.x, -center.y);
            rect.sizeDelta = Vector2.one * diameter; rect.gameObject.SetActive(diameter > 0);
        }
        private static UnityEngine.UI.Button FindButton(Transform root, string path) => root.Find(path).GetComponent<UnityEngine.UI.Button>();
        private static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var result); return result; }
    }
}
