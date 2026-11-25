using System;
using TMPro;
using UnityEngine;

namespace StickFighter.UIReview
{
    // A separate UI review scene with sample data, never a game entry point.
    public sealed partial class Round3UiReview : MonoBehaviour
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

        private static UnityEngine.UI.Button FindButton(Transform root, string path) => root.Find(path).GetComponent<UnityEngine.UI.Button>();
        private static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var result); return result; }
    }
}
