using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed partial class SkillBindingsPanel : MonoBehaviour
    {
        private const string Preference = "stickfighter.skill-key.";
        private static readonly Key[] Defaults = { Key.J, Key.K, Key.L, Key.LeftShift };
        private readonly Key[] keys = (Key[])Defaults.Clone();
        private readonly Button[] rows = new Button[8];
        private readonly List<MoveDefinition> available = new List<MoveDefinition>();
        private RectTransform blocker, body;
        private const int RowTop = 111, RowStep = 49;
        private TextMeshProUGUI title, message;
        private Button cancel, confirm, previous, next;
        private Func<int, string, bool> saveMove;
        private Action keyChanged;
        private int slot, page, capturing = -1;
        private Key candidate;

        public bool IsOpen => blocker != null && blocker.gameObject.activeSelf;
        public Key KeyFor(int skill) => keys[skill];
        public static string Label(int skill) => skill == 3 ? "Guard" : $"Skill {skill + 1}";
        public string KeyLabel(int skill) => FormatKey(keys[skill]);
        private static string FormatKey(Key key) => key == Key.LeftShift ? "Left Shift"
            : key >= Key.Digit1 && key <= Key.Digit0 ? key.ToString().Substring(5) : key.ToString();
        public static int StorageSlot(int skill) => skill == 3 ? SkillLoadout.Count : SkillLoadout.Index(skill, SkillGesture.Tap);
        public static string DefaultMove(int skill) => skill == 3 ? SkillLoadout.Guard : SkillLoadout.DefaultId(StorageSlot(skill));

        public void Initialize(Transform parent, TMP_FontAsset font, Sprite shape, Func<int, string, bool> assign,
            Action bindingsChanged, GuardSettings guardProfile, float targetMass)
        {
            saveMove = assign;
            keyChanged = bindingsChanged;
            for (int i = 0; i < keys.Length; i++) keys[i] = (Key)PlayerPrefs.GetInt(Preference + i, (int)Defaults[i]);
            for (int i = 0; i < keys.Length; i++)
            {
                if (CanUseKey(keys[i], i, keys)) continue;
                Array.Copy(Defaults, keys, keys.Length);
                break;
            }

            blocker = GameplayUi.Panel(parent, "Customize modal overlay", 0, 0, 1600, 900, new Color(.02f, .08f, .2f, .78f));
            blocker.anchorMin = Vector2.zero;
            blocker.anchorMax = Vector2.one;
            blocker.offsetMin = blocker.offsetMax = Vector2.zero;
            blocker.GetComponent<Image>().raycastTarget = true;
            body = GameplayUi.Panel(blocker, "Customize modal", 0, 0, 588, 198, GameplayUi.Mist, shape);
            body.anchorMin = body.anchorMax = body.pivot = Vector2.one * .5f;
            body.anchoredPosition = Vector2.zero;
            title = GameplayUi.Text(body, "Heading", "", 24, 16, 540, 44, font, 32);
            message = GameplayUi.Text(body, "Message", "", 24, 62, 540, 42, font, 21);
            for (int i = 0; i < rows.Length; i++)
                rows[i] = GameplayUi.Button(body, "Option " + i, "", 24, RowTop + i * RowStep, 540, 43, font, Color.white, shape);
            previous = GameplayUi.Button(body, "Previous", "PREVIOUS", 24, 0, 145, 42, font, Color.white, shape);
            next = GameplayUi.Button(body, "Next", "NEXT", 419, 0, 145, 42, font, Color.white, shape);
            previous.onClick.AddListener(() => { page--; DrawPicker(); });
            next.onClick.AddListener(() => { page++; DrawPicker(); });
            cancel = GameplayUi.Button(body, "Close", "CANCEL", 260, 0, 140, 46, font, Color.white, shape);
            cancel.onClick.AddListener(Close);
            confirm = GameplayUi.Button(body, "Confirm", "", 414, 0, 150, 46, font, GameplayUi.Yellow, shape);
            InitializeMoveDetails(font, shape, guardProfile, targetMass);
            GameplayUi.EnableMenuButtons(blocker.gameObject);
            Close();
        }

        public void OpenKeyboard()
        {
            Begin("KEYBOARD CONTROLS", "Choose Change beside the skill you want to bind.");
            Caption(cancel, "DONE");
            DrawKeys();
            GameplayUi.EnsureMenuFocus(blocker.gameObject, rows[0]);
        }

        private void DrawKeys()
        {
            for (int i = 0; i < keys.Length; i++)
            {
                int index = i;
                Row(i, $"{Label(i)}     ·     {KeyLabel(i)}     ·     CHANGE", () =>
                {
                    capturing = index;
                    candidate = Key.None;
                    DrawKeys();
                    Caption(rows[index], $"{Label(index)}     ·     PRESS A KEY");
                    message.text = "Press a letter, number, or Left Shift.";
                });
            }
            ActionButton("SET KEY", () =>
            {
                if (capturing < 0 || !CanUseKey(candidate, capturing, keys)) return;
                keys[capturing] = candidate;
                PlayerPrefs.SetInt(Preference + capturing, (int)candidate);
                PlayerPrefs.Save();
                capturing = -1;
                candidate = Key.None;
                message.text = "Key saved.";
                DrawKeys();
                keyChanged?.Invoke();
            });
            confirm.interactable = capturing >= 0 && candidate != Key.None;
            Fit(keys.Length);
        }

        public void ReadKey(Keyboard keyboard)
        {
            if (capturing < 0 || keyboard == null) return;
            foreach (var control in keyboard.allKeys)
            {
                if (!control.wasPressedThisFrame) continue;
                Key key = control.keyCode;
                candidate = CanUseKey(key, capturing, keys) ? key : Key.None;
                confirm.interactable = candidate != Key.None;
                message.text = candidate == Key.None ? "Choose an unused key. Movement, Guard and draft keys are reserved." : "Choose Set Key to confirm.";
                Caption(rows[capturing], $"{Label(capturing)}     ·     {(candidate == Key.None ? "PRESS A KEY" : FormatKey(candidate))}");
                break;
            }
        }

        public static bool CanUseKey(Key key, int slot, Key[] bindings)
        {
            bool supported = key >= Key.A && key <= Key.Z || key >= Key.Digit1 && key <= Key.Digit0 || key == Key.LeftShift;
            if (!supported || key == Key.A || key == Key.D || key == Key.W || key == Key.S || key == Key.I || key == Key.U)
                return false;
            for (int i = 0; i < bindings.Length; i++)
                if (i != slot && bindings[i] == key) return false;
            return true;
        }

        public void OpenSlot(int skill, MoveDefinition current, IReadOnlyList<MoveDefinition> library)
        {
            slot = skill;
            if (current != null)
            {
                Begin(Label(skill).ToUpperInvariant(), $"Remove {current.name} from this slot? It stays in your library.");
                ActionButton("REMOVE", () => Apply(DefaultMove(slot)));
                Fit(0);
                return;
            }

            Begin("EQUIP " + Label(skill).ToUpperInvariant(), "");
            available.Clear();
            foreach (var move in library)
                if ((skill < 3 || move.kind == MoveKind.Guard) && MoveValidator.Validate(move) == null)
                    available.Add(move);
            page = 0;
            DrawPicker();
        }

        private void DrawPicker()
        {
            int pages = Mathf.Max(1, (available.Count + rows.Length - 1) / rows.Length);
            page = Mathf.Clamp(page, 0, pages - 1);
            message.text = available.Count == 0 ? "No compatible saved moves."
                : $"Choose a saved move · Page {page + 1} of {pages}";
            for (int i = 0; i < rows.Length; i++)
            {
                int index = page * rows.Length + i;
                rows[i].gameObject.SetActive(index < available.Count);
                if (index < available.Count)
                {
                    var move = available[index];
                    Row(i, $"{move.name}  ·  {move.kind}", () => Apply(move.id));
                }
            }
            previous.gameObject.SetActive(pages > 1);
            next.gameObject.SetActive(pages > 1);
            previous.interactable = page > 0;
            next.interactable = page + 1 < pages;
            Fit(Mathf.Min(rows.Length, available.Count - page * rows.Length), pages > 1);
        }

        private float Fit(int rowCount, bool paginated = false)
        {
            float footer = RowTop + rowCount * RowStep + 9;
            if (paginated)
            {
                SetPosition(previous, 24, footer);
                SetPosition(next, 419, footer);
                footer += 52;
            }
            SetPosition(cancel, confirm.gameObject.activeSelf ? 260 : 424, footer);
            SetPosition(confirm, 414, footer);
            body.sizeDelta = new Vector2(588, footer + 66);
            return footer;
        }

        private static void SetPosition(Button button, float x, float y)
            => ((RectTransform)button.transform).anchoredPosition = new Vector2(x, -y);

        private void Apply(string id)
        {
            if (saveMove(StorageSlot(slot), id)) Close();
            else message.text = "Could not update this slot. Try again.";
        }

        private void Begin(string heading, string hint)
        {
            capturing = -1;
            candidate = Key.None;
            title.text = heading;
            message.text = hint;
            foreach (var row in rows) row.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);
            previous.gameObject.SetActive(false);
            next.gameObject.SetActive(false);
            moveDetails.gameObject.SetActive(false);
            Caption(cancel, "CANCEL");
            blocker.gameObject.SetActive(true);
            blocker.SetAsLastSibling();
        }

        private void Row(int index, string text, Action click)
        {
            var row = rows[index];
            row.gameObject.SetActive(true);
            Caption(row, text);
            row.onClick = new Button.ButtonClickedEvent();
            row.onClick.AddListener(() => click());
        }

        private void ActionButton(string text, Action click)
        {
            confirm.gameObject.SetActive(true);
            confirm.interactable = true;
            Caption(confirm, text);
            confirm.onClick = new Button.ButtonClickedEvent();
            confirm.onClick.AddListener(() => click());
        }

        private static void Caption(Button button, string text) => button.GetComponentInChildren<TextMeshProUGUI>(true).text = text;

        public void Close()
        {
            capturing = -1;
            if (blocker != null) blocker.gameObject.SetActive(false);
        }
    }
}
