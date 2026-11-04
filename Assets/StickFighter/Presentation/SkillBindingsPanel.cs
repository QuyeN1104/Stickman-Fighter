using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace StickFighter
{
    public sealed class SkillBindingsPanel : MonoBehaviour
    {
        private sealed class Choice { public string id; public MoveDefinition move; }
        private readonly List<Choice> choices = new List<Choice>(), filtered = new List<Choice>();
        private readonly UnityEngine.UI.Button[] bindings = new UnityEngine.UI.Button[SkillLoadout.AttackCount], pickers = new UnityEngine.UI.Button[8];
        private RectTransform blocker, grid, picker;
        private readonly UnityEngine.UI.Button[] guardButtons = new UnityEngine.UI.Button[SkillLoadout.GuardCount];
        private UnityEngine.UI.Button previous, next;
        private TextMeshProUGUI heading, pageLabel;
        private Func<int, string> bindingName;
        private Func<int, string> guardName;
        private Func<int, string, bool> save;
        private int selected, page;
        public bool IsOpen => blocker != null && blocker.gameObject.activeSelf;

        public void Initialize(Transform parent, TMP_FontAsset font, Sprite shape,
            Func<int, string> getBindingName, Func<int, string> getGuardName, Func<int, string, bool> saveBinding)
        {
            bindingName = getBindingName; guardName = getGuardName; save = saveBinding;
            blocker = GameplayUi.Panel(parent, "Skill bindings overlay", 0, 0, 1600, 900, new Color(.02f, .08f, .2f, .96f));
            blocker.anchorMin = Vector2.zero; blocker.anchorMax = Vector2.one; blocker.offsetMin = blocker.offsetMax = Vector2.zero;
            blocker.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var body = GameplayUi.Panel(blocker, "Skill bindings", 0, 0, 1480, 800, GameplayUi.Mist, shape);
            body.anchorMin = body.anchorMax = new Vector2(.5f, .5f); body.pivot = new Vector2(.5f, .5f); body.anchoredPosition = Vector2.zero;
            heading = GameplayUi.Text(body, "Heading", "A-C / 15 SKILLS + D / 5 HELD GUARDS", 40, 20, 1110, 60, font, 32);
            var close = GameplayUi.Button(body, "Close", "CLOSE", 1260, 25, 180, 55, font, GameplayUi.Yellow, shape);
            close.onClick.AddListener(Close);
            grid = GameplayUi.Rect(body, "Bindings grid", 25, 110, 1430, 660);
            for (int button = 0; button < SkillLoadout.AttackButtons; button++)
            {
                GameplayUi.Text(grid, "Button " + button, ((char)('A' + button)).ToString(), button * 355, 0, 335, 48, font, 34);
                for (int gesture = 0; gesture < 5; gesture++)
                {
                    int index = button * 5 + gesture;
                    bindings[index] = GameplayUi.Button(grid, "Binding " + index, "", button * 355, 65 + gesture * 82, 335, 70, font, Color.white, shape);
                    bindings[index].onClick.AddListener(() => Select(index));
                }
            }
            GameplayUi.Text(grid, "Button D Guard", "D / GUARD", 1065, 0, 335, 48, font, 34);
            for (int i = 0; i < guardButtons.Length; i++)
            {
                int direction = i;
                guardButtons[i] = GameplayUi.Button(grid, "Guard choice " + i, "", 1065, 65 + i * 82, 335, 70, font, GameplayUi.Yellow, shape);
                guardButtons[i].onClick.AddListener(() => Select(SkillLoadout.Count + direction));
            }
            picker = GameplayUi.Rect(body, "Move picker", 35, 110, 1410, 650);
            for (int i = 0; i < 8; i++)
            {
                int slot = i;
                pickers[i] = GameplayUi.Button(picker, "Move " + i, "", i % 2 * 700, i / 2 * 118, 675, 100, font, Color.white, shape);
                pickers[i].onClick.AddListener(() => Choose(page * 8 + slot));
            }
            previous = GameplayUi.Button(picker, "Previous", "< PREVIOUS", 0, 520, 240, 60, font, Color.white, shape);
            next = GameplayUi.Button(picker, "Next", "NEXT >", 1160, 520, 240, 60, font, Color.white, shape);
            previous.onClick.AddListener(() => { page--; DrawPicker(); });
            next.onClick.AddListener(() => { page++; DrawPicker(); });
            pageLabel = GameplayUi.Text(picker, "Page", "", 380, 520, 600, 60, font, 24);
            var back = GameplayUi.Button(picker, "Back", "BACK TO BINDINGS", 490, 600, 430, 50, font, GameplayUi.Yellow, shape);
            back.onClick.AddListener(ShowGrid);
            Close();
        }

        public void Open(List<MoveDefinition> library)
        {
            choices.Clear();
            foreach (string id in new[] { SkillLoadout.Punch, SkillLoadout.Kick, SkillLoadout.Guard, SkillLoadout.GuardUp, SkillLoadout.GuardRight, SkillLoadout.GuardDown, SkillLoadout.GuardLeft })
                choices.Add(new Choice { id = id, move = SkillLoadout.Builtin(id) });
            foreach (var move in library)
                if (MoveValidator.Validate(move) == null) choices.Add(new Choice { id = move.id, move = move });
            blocker.gameObject.SetActive(true); blocker.SetAsLastSibling(); ShowGrid();
        }
        public void Close() { if (blocker != null) blocker.gameObject.SetActive(false); }
        private void ShowGrid()
        {
            grid.gameObject.SetActive(true); picker.gameObject.SetActive(false);
            heading.text = "A-C ATTACKS / D HELD GUARD";
            for (int i = 0; i < bindings.Length; i++)
                bindings[i].GetComponentInChildren<TextMeshProUGUI>().text = ((SkillGesture)(i % 5)).ToString().ToUpperInvariant() + "\n" + bindingName(i);
            for (int i = 0; i < guardButtons.Length; i++)
                guardButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = "GUARD / " + SkillLoadout.GuardLabel((SkillGesture)i) + "\n" + guardName(i);
        }
        private void Select(int index)
        {
            selected = index; page = 0; filtered.Clear();
            foreach (var choice in choices) if (index < SkillLoadout.Count || choice.move.kind == MoveKind.Guard) filtered.Add(choice);
            grid.gameObject.SetActive(false); picker.gameObject.SetActive(true);
            heading.text = index >= SkillLoadout.Count ? "CHOOSE GUARD / " + SkillLoadout.GuardLabel((SkillGesture)(index - SkillLoadout.Count))
                : "ASSIGN " + (char)('A' + index / 5) + " / " + ((SkillGesture)(index % 5)).ToString().ToUpperInvariant();
            DrawPicker();
        }
        private void DrawPicker()
        {
            int count = Mathf.Max(1, (filtered.Count + 7) / 8);
            page = Mathf.Clamp(page, 0, count - 1);
            for (int i = 0; i < pickers.Length; i++)
            {
                int index = page * 8 + i; pickers[i].gameObject.SetActive(index < filtered.Count);
                if (index < filtered.Count)
                {
                    var move = filtered[index].move;
                    pickers[i].GetComponentInChildren<TextMeshProUGUI>().text = move.name + "\n" + move.kind.ToString().ToUpperInvariant() + " / " + move.duration.ToString("0.00") + " s";
                }
            }
            previous.interactable = page > 0; next.interactable = page < count - 1;
            pageLabel.text = (page + 1) + " / " + count;
        }
        private void Choose(int index)
        {
            if (index >= 0 && index < filtered.Count && save(selected, filtered[index].id)) ShowGrid();
        }
    }
}
