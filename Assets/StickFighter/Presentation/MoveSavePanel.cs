using System;
using TMPro;
using UnityEngine;

namespace StickFighter
{
    public sealed class MoveSavePanel : MonoBehaviour
    {
        private readonly bool[] selected = new bool[SkillLoadout.TotalCount];
        private readonly UnityEngine.UI.Button[] choices = new UnityEngine.UI.Button[SkillLoadout.TotalCount];
        private RectTransform blocker;
        private TMP_InputField nameInput;
        private TextMeshProUGUI kindLabel, summary;
        private MoveKind kind;
        private UnityEngine.UI.Button confirmButton;
        public bool IsOpen => blocker != null && blocker.gameObject.activeSelf;
        public string MoveName => nameInput.text.Trim();
        public bool[] Selection => (bool[])selected.Clone();
        public void Initialize(Transform parent, TMP_InputField inputTemplate, Sprite shape, Action confirm)
        {
            var font = inputTemplate.textComponent.font;
            blocker = GameplayUi.Panel(parent, "Save and assign overlay", 0, 0, 1600, 900, new Color(.02f, .08f, .2f, .96f));
            blocker.anchorMin = Vector2.zero; blocker.anchorMax = Vector2.one; blocker.offsetMin = blocker.offsetMax = Vector2.zero;
            blocker.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var body = GameplayUi.Panel(blocker, "Save move and combinations", 0, 0, 1480, 840, GameplayUi.Mist, shape);
            body.anchorMin = body.anchorMax = body.pivot = new Vector2(.5f, .5f); body.anchoredPosition = Vector2.zero;
            GameplayUi.Text(body, "Heading", "SAVE MOVE / ALL COMBINATIONS", 35, 20, 1110, 55, font, 32);
            GameplayUi.Button(body, "Close save", "CLOSE", 1260, 20, 180, 55, font, GameplayUi.Yellow, shape).onClick.AddListener(Close);
            nameInput = Instantiate(inputTemplate.gameObject, body, false).GetComponent<TMP_InputField>();
            nameInput.name = "Move name";
            var nameRect = (RectTransform)nameInput.transform;
            nameRect.anchorMin = nameRect.anchorMax = nameRect.pivot = new Vector2(0, 1);
            nameRect.anchoredPosition = new Vector2(40, -100); nameRect.sizeDelta = new Vector2(1030, 60);
            nameInput.characterLimit = 32;
            kindLabel = GameplayUi.Text(body, "Move kind", "", 1100, 100, 335, 60, font, 24);
            GameplayUi.Text(body, "Selection hint", "Choose any slots to equip after saving. Leave all clear to save only.", 35, 168, 1400, 38, font, 20);
            for (int button = 0; button < SkillLoadout.AttackButtons; button++)
            {
                GameplayUi.Text(body, "Button " + button, ((char)('A' + button)).ToString(), 40 + button * 350, 215, 335, 40, font, 30);
                for (int direction = 0; direction < SkillLoadout.Gestures; direction++)
                {
                    int index = button * SkillLoadout.Gestures + direction;
                    choices[index] = GameplayUi.Button(body, "Save assignment " + index, "", 40 + button * 350, 265 + direction * 65, 330, 55, font, Color.white, shape);
                    choices[index].onClick.AddListener(() => Toggle(index));
                }
            }
            GameplayUi.Text(body, "Guard heading", "D / GUARD", 1090, 215, 335, 40, font, 30);
            for (int i = 0; i < SkillLoadout.GuardCount; i++)
            {
                int index = SkillLoadout.Count + i;
                choices[index] = GameplayUi.Button(body, "Save guard assignment " + i, "", 1090, 265 + i * 65, 330, 55, font, Color.white, shape);
                choices[index].onClick.AddListener(() => Toggle(index));
            }
            GameplayUi.Text(body, "Guard hint", "D / hold center or drag a direction. Only guard moves can use these five slots.", 40, 630, 1390, 45, font, 20);
            summary = GameplayUi.Text(body, "Save summary", "", 40, 740, 1010, 60, font, 19);
            confirmButton = GameplayUi.Button(body, "Confirm save", "SAVE MOVE", 1100, 740, 335, 60, font, GameplayUi.Yellow, shape);
            confirmButton.onClick.AddListener(() => confirm());
            Close();
        }
        public void Open(MoveDefinition move, bool updating = false)
        {
            confirmButton.GetComponentInChildren<TextMeshProUGUI>(true).text = updating ? "SAVE CHANGES" : "SAVE NEW MOVE";
            kind = move.kind; nameInput.text = move.name;
            kindLabel.text = move.kind.ToString().ToUpperInvariant() + " / " + MoveValidator.FrameCount(move) + "/20 FRAMES";
            Array.Clear(selected, 0, selected.Length);
            blocker.gameObject.SetActive(true); blocker.SetAsLastSibling();
            Draw(); nameInput.ActivateInputField();
        }
        public void Close() { if (blocker != null) blocker.gameObject.SetActive(false); }
        public void Error(string message) { summary.text = message; summary.color = GameplayUi.HealthRed; }
        private void Toggle(int index)
        {
            if (index >= SkillLoadout.Count && kind != MoveKind.Guard) return;
            selected[index] = !selected[index]; Draw();
        }
        private void Draw()
        {
            int count = 0;
            for (int i = 0; i < choices.Length; i++)
            {
                if (choices[i] == null) continue;
                if (selected[i]) count++;
                choices[i].interactable = i < SkillLoadout.Count || kind == MoveKind.Guard;
                choices[i].GetComponent<UnityEngine.UI.Image>().color = selected[i] ? GameplayUi.Yellow : Color.white;
                string label = i < SkillLoadout.Count ? (i % 5 == 0 ? "TAP" : ((SkillGesture)(i % 5)).ToString().ToUpperInvariant())
                    : "GUARD / " + SkillLoadout.GuardLabel((SkillGesture)(i - SkillLoadout.Count));
                choices[i].GetComponentInChildren<TextMeshProUGUI>().text = label + (selected[i] ? "  [X]" : "  [ ]");
            }
            summary.color = GameplayUi.Navy;
            summary.text = count == 0 ? "Save to library only / no controls will change." : count + " combinations selected / other slots stay unchanged.";
        }
    }
}
