using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace StickFighter
{
    public enum MoveManagementAction { Assign, Copy, Delete }

    public sealed class MoveManagementPanel : MonoBehaviour
    {
        private RectTransform blocker, grid;
        private TextMeshProUGUI heading, target, metadata, information, error, nameCaption;
        private TMP_InputField nameInput;
        private UnityEngine.UI.Button confirm;
        private readonly UnityEngine.UI.Button[] choices = new UnityEngine.UI.Button[SkillLoadout.TotalCount];
        private readonly bool[] selected = new bool[SkillLoadout.TotalCount];
        private Func<MoveManagementAction, MoveDefinition, string, bool[], bool> apply;
        [NonSerialized] private MoveDefinition snapshot;
        private MoveManagementAction action;
        private bool busy, canConfirm;
        public bool IsOpen => blocker != null && blocker.gameObject.activeSelf;

        public void Initialize(Transform parent, TMP_InputField inputTemplate, Sprite shape,
            Func<MoveManagementAction, MoveDefinition, string, bool[], bool> onApply)
        {
            apply = onApply;
            var font = inputTemplate.textComponent.font;
            blocker = GameplayUi.Panel(parent, "Move management overlay", 0, 0, 1600, 900, new Color(.02f, .08f, .2f, .96f));
            blocker.anchorMin = Vector2.zero; blocker.anchorMax = Vector2.one;
            blocker.offsetMin = blocker.offsetMax = Vector2.zero;
            blocker.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var body = GameplayUi.Panel(blocker, "Move action dialog", 0, 0, 1480, 840, GameplayUi.Mist, shape);
            body.anchorMin = body.anchorMax = body.pivot = new Vector2(.5f, .5f);
            body.anchoredPosition = Vector2.zero;
            heading = GameplayUi.Text(body, "Action heading", "", 40, 20, 1390, 55, font, 32);
            target = GameplayUi.Text(body, "Target move", "", 40, 85, 1390, 55, font, 30);
            metadata = GameplayUi.Text(body, "Move details", "", 40, 145, 1390, 40, font, 22);
            nameCaption = GameplayUi.Text(body, "Copy name caption", "NAME OF COPY", 40, 210, 1390, 35, font, 23);
            nameInput = Instantiate(inputTemplate.gameObject, body, false).GetComponent<TMP_InputField>();
            nameInput.name = "Copy name";
            var nameRect = (RectTransform)nameInput.transform;
            nameRect.anchorMin = nameRect.anchorMax = nameRect.pivot = new Vector2(0, 1);
            nameRect.anchoredPosition = new Vector2(40, -255); nameRect.sizeDelta = new Vector2(1390, 65);
            nameInput.characterLimit = 32;
            nameInput.onEndEdit = new TMP_InputField.SubmitEvent();
            nameInput.onSubmit = new TMP_InputField.SubmitEvent();
            nameInput.onValueChanged = new TMP_InputField.OnChangeEvent();
            grid = GameplayUi.Rect(body, "Move assignment grid", 40, 205, 1390, 440);
            for (int column = 0; column < 4; column++)
            {
                bool guard = column == 3;
                GameplayUi.Text(grid, "Column " + column, guard ? "D / GUARD" : ((char)('A' + column)).ToString(),
                    column * 350, 0, 330, 40, font, 28);
                for (int direction = 0; direction < SkillLoadout.Gestures; direction++)
                {
                    int index = guard ? SkillLoadout.Count + direction : column * SkillLoadout.Gestures + direction;
                    string label = guard ? SkillLoadout.GuardLabel((SkillGesture)direction)
                        : ((SkillGesture)direction).ToString().ToUpperInvariant();
                    choices[index] = GameplayUi.Button(grid, "Assignment " + index, label,
                        column * 350, 55 + direction * 72, 330, 60, font, Color.white, shape);
                    int choice = index;
                    choices[index].onClick.AddListener(() => Toggle(choice));
                }
            }
            information = GameplayUi.Text(body, "Action information", "", 40, 650, 1390, 70, font, 21);
            error = GameplayUi.Text(body, "Action error", "", 40, 720, 1390, 40, font, 19);
            error.color = GameplayUi.HealthRed;
            GameplayUi.Button(body, "Cancel action", "CANCEL", 40, 770, 230, 55, font, Color.white, shape).onClick.AddListener(Close);
            confirm = GameplayUi.Button(body, "Confirm action", "", 1070, 770, 360, 55, font, GameplayUi.Yellow, shape);
            confirm.onClick.AddListener(Confirm);
            Close();
        }

        public void Open(MoveManagementAction value, MoveDefinition move, List<MoveDefinition> library,
            string[] skills, string[] guards)
        {
            action = value;
            snapshot = MoveFactory.Clone(move);
            busy = false; canConfirm = true;
            error.text = "";
            heading.text = value == MoveManagementAction.Assign ? "ASSIGN BUTTONS" : value == MoveManagementAction.Copy ? "COPY MOVE" : "DELETE MOVE";
            target.text = snapshot.name;
            metadata.text = snapshot.kind.ToString().ToUpperInvariant() + " / " + snapshot.duration.ToString("0.00")
                + " s / " + MoveValidator.FrameCount(snapshot) + "/20 FRAMES";
            grid.gameObject.SetActive(value == MoveManagementAction.Assign);
            nameCaption.gameObject.SetActive(value == MoveManagementAction.Copy);
            nameInput.gameObject.SetActive(value == MoveManagementAction.Copy);
            var assigned = SkillLoadout.AssignedLabels(snapshot.id, skills, guards);
            Array.Clear(selected, 0, selected.Length);
            if (value == MoveManagementAction.Assign)
            {
                Array.Copy(SkillLoadout.SelectionFor(snapshot.id, skills, guards), selected, selected.Length);
                information.rectTransform.anchoredPosition = new Vector2(40, -650);
                information.rectTransform.sizeDelta = new Vector2(1390, 70);
                DrawSelection();
            }
            else
            {
                information.rectTransform.anchoredPosition = new Vector2(40, value == MoveManagementAction.Copy ? -355 : -220);
                information.rectTransform.sizeDelta = new Vector2(1390, 350);
                information.text = value == MoveManagementAction.Copy
                    ? "Creates one independent saved move. The original and all assigned controls stay unchanged.\n"
                        + "The copy starts with no controls assigned. Library after copy: " + (library.Count + 1) + "/50."
                    : "DELETE ONLY THIS MOVE AND ITS BACKUP.\n"
                        + (assigned.Length == 0 ? "No active controls use this move." : "These controls will return to their defaults:\n" + string.Join(", ", assigned))
                        + "\nOther moves and independent copies stay unchanged.";
                if (value == MoveManagementAction.Copy)
                {
                    nameInput.text = CopyName(snapshot.name, library);
                    string invalid = MoveValidator.Validate(snapshot);
                    if (library.Count >= MoveValidator.MaxMoves || invalid != null)
                    { canConfirm = false; error.text = invalid ?? "The library is full (50 moves)."; }
                }
            }
            var caption = confirm.GetComponentInChildren<TextMeshProUGUI>(true);
            caption.text = value == MoveManagementAction.Assign ? "APPLY ASSIGNMENTS"
                : value == MoveManagementAction.Copy ? "CREATE COPY" : "DELETE THIS MOVE";
            confirm.GetComponent<UnityEngine.UI.Image>().color = value == MoveManagementAction.Delete ? GameplayUi.HealthRed : GameplayUi.Yellow;
            caption.color = value == MoveManagementAction.Delete ? Color.white : GameplayUi.Navy;
            confirm.interactable = canConfirm;
            blocker.gameObject.SetActive(true); blocker.SetAsLastSibling();
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null) events.SetSelectedGameObject(null);
        }

        public void Close()
        {
            if (blocker != null) blocker.gameObject.SetActive(false);
            snapshot = null;
        }
        public void Error(string message) { error.text = message; }
        private void Toggle(int index)
        {
            if (busy || snapshot == null || index >= SkillLoadout.Count && snapshot.kind != MoveKind.Guard) return;
            selected[index] = !selected[index]; DrawSelection();
        }
        private void DrawSelection()
        {
            int count = 0;
            for (int i = 0; i < choices.Length; i++)
            {
                if (choices[i] == null) continue;
                choices[i].interactable = i < SkillLoadout.Count || snapshot.kind == MoveKind.Guard;
                choices[i].GetComponent<UnityEngine.UI.Image>().color = selected[i] ? GameplayUi.Yellow : Color.white;
                if (selected[i]) count++;
            }
            information.text = count + " controls selected. Unchecking a control using this move returns it to its default.\n"
                + "Other controls stay unchanged. D accepts Guard moves only.";
        }
        private void Confirm()
        {
            if (busy || !canConfirm || snapshot == null) return;
            busy = true; confirm.interactable = false;
            try
            {
                if (apply(action, MoveFactory.Clone(snapshot), nameInput.text.Trim(), (bool[])selected.Clone())) Close();
            }
            finally { busy = false; confirm.interactable = canConfirm; }
        }
        private static string CopyName(string original, List<MoveDefinition> library)
        {
            for (int number = 1; ; number++)
            {
                string suffix = number == 1 ? " copy" : " copy " + number;
                string name = original.Substring(0, Math.Min(original.Length, 32 - suffix.Length)) + suffix;
                if (!library.Exists(move => string.Equals(move.name, name, StringComparison.OrdinalIgnoreCase))) return name;
            }
        }
    }
}
