using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed class MoveLibraryController : MonoBehaviour
    {
        private readonly List<MoveDefinition> moves = new List<MoveDefinition>();
        private readonly List<MoveDefinition> filtered = new List<MoveDefinition>();
        private readonly Button[] cards = new Button[4], filters = new Button[4];
        private readonly Image[] cardIcons = new Image[4], slotIcons = new Image[4], slotActionIcons = new Image[4];
        private readonly TextMeshProUGUI[] cardNames = new TextMeshProUGUI[4], cardDetails = new TextMeshProUGUI[4], slotLabels = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] slotPluses = new TextMeshProUGUI[4];
        private Button previous, next, create;
        private TextMeshProUGUI summary, emptyState;
        private RectTransform workspace, movesRoot;
        private ShopSpriteLibrary sprites;
        private SkillBindingsPanel dialogs;
        private string[] skillIds, guardIds;
        private int page, filter;

        public event Action<MoveDefinition> EditRequested, DeleteRequested;
        public RectTransform Workspace => workspace;
        public TMP_FontAsset Font { get; private set; }
        public Sprite Shape { get; private set; }

        public void Initialize(Transform screen, ShopSpriteLibrary artwork, SkillBindingsPanel bindingDialog, Action<string> navigate)
        {
            sprites = artwork;
            dialogs = bindingDialog;
            var template = screen.Find("Button TAB_MOVES").GetComponent<Button>();
            Font = template.GetComponentInChildren<TextMeshProUGUI>().font;
            Shape = template.GetComponent<Image>().sprite;
            foreach (Transform child in screen)
                if (child.name != "Button < Back" && child.name != "Text CUSTOMIZE FIGHTER"
                    && child.name != " Shadow" && child.name != "Title Surface")
                    child.gameObject.SetActive(false);

            workspace = GameplayUi.Rect(screen, "Customize workspace", 0, 0, 1472, 754);
            workspace.anchorMin = workspace.anchorMax = workspace.pivot = new Vector2(.5f, 1);
            workspace.anchoredPosition = new Vector2(0, -116);
            movesRoot = GameplayUi.Rect(workspace, "Moves and loadout", 0, 82, 1472, 666);
            var library = GameplayUi.Panel(movesRoot, "Move library", 0, 0, 854, 666, Color.white, Shape);
            var loadout = GameplayUi.Panel(movesRoot, "Skill slots", 874, 0, 598, 666, Color.white, Shape);
            Label(library, "Move library title", "MOVE LIBRARY", 24, 20, 470, 52, 33);
            Label(loadout, "Skill slots title", "SKILL SLOTS", 24, 20, 240, 52, 32);
            create = AddButton(library, "Create move", "+ CREATE MOVE", 610, 22, 220, 54, GameplayUi.Yellow, () => navigate("Templates"));
            AddButton(loadout, "Keyboard controls", "KEYBOARD CONTROLS", 300, 22, 274, 54, GameplayUi.Mist, dialogs.OpenKeyboard);
            string[] names = { "ALL", "PUNCHES", "KICKS", "GUARDS" };
            for (int i = 0; i < filters.Length; i++)
            {
                int selected = i;
                filters[i] = AddButton(library, "Filter " + names[i], names[i], 24 + i * 148, 96, 136, 52, GameplayUi.Mist,
                    () => { filter = selected; page = 0; Draw(); });
            }
            var trash = Resources.Load<Sprite>("SlotTrash");
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i] = AddButton(library, "Saved move " + i, "", 24 + i % 2 * 408, 172 + i / 2 * 194, 394, 176, GameplayUi.Mist,
                    () => SelectMove(page * cards.Length + index));
                cardIcons[i] = Icon(cards[i].transform, 14, 40, 90);
                cardNames[i] = Label(cards[i].transform, "Name", "", 124, 39, 246, 44, 29);
                cardDetails[i] = Label(cards[i].transform, "Details", "", 124, 89, 246, 39, 22);

                var slot = GameplayUi.Panel(loadout, "Skill slot " + i, 24, 96 + i * 113, 550, 98, GameplayUi.Mist, Shape);
                slotIcons[i] = Icon(slot, 11, 12, 74);
                slotLabels[i] = Label(slot, "Slot label", "", 99, 7, 354, 85, 25);
                slotLabels[i].textWrappingMode = TextWrappingModes.Normal;
                var action = AddButton(slot, "Slot action", "+", 475, 19, 60, 60, Color.white, () => OpenSlot(index));
                slotPluses[i] = action.GetComponentInChildren<TextMeshProUGUI>();
                slotPluses[i].fontSizeMax = 36;
                slotActionIcons[i] = Icon(action.transform, 11, 11, 38);
                slotActionIcons[i].sprite = trash;
            }
            emptyState = GameplayUi.Text(library, "Empty library", "No saved moves in this category.", 24, 302, 806, 58, Font, 25);
            summary = Label(library, "Move library count", "", 24, 579, 420, 54, 21);
            previous = AddButton(library, "Previous page", "PREVIOUS", 518, 580, 146, 52, GameplayUi.Mist, () => { page--; Draw(); });
            next = AddButton(library, "Next page", "NEXT", 680, 580, 150, 52, GameplayUi.Mist, () => { page++; Draw(); });
            AddButton(loadout, "Test loadout", "TEST LOADOUT", 318, 580, 256, 52, GameplayUi.Yellow, () => navigate("Training"));
            Draw();
        }

        public void SetVisible(bool visible) => movesRoot.gameObject.SetActive(visible);

        public void Refresh(List<MoveDefinition> definitions, string[] skills, string[] guards, string focusId = null)
        {
            skillIds = skills;
            guardIds = guards;
            moves.Clear();
            if (definitions != null)
                foreach (var move in definitions)
                    if (MoveValidator.Validate(move, allowLegacyFrames: true) == null) moves.Add(move);
            if (focusId != null)
            {
                filter = 0;
                page = Mathf.Max(0, moves.FindIndex(move => move.id == focusId)) / cards.Length;
            }
            Draw();
        }

        public void RefreshKeys()
        {
            if (summary != null) Draw();
        }

        private void Draw()
        {
            filtered.Clear();
            foreach (var move in moves)
                if (filter == 0 || filter == (int)move.kind + 1) filtered.Add(move);
            int pages = Mathf.Max(1, (filtered.Count + cards.Length - 1) / cards.Length);
            page = Mathf.Clamp(page, 0, pages - 1);
            emptyState.gameObject.SetActive(filtered.Count == 0);
            summary.text = $"{moves.Count}/{MoveValidator.MaxMoves} MOVES  ·  PAGE {page + 1}/{pages}";
            create.interactable = moves.Count < MoveValidator.MaxMoves;
            previous.interactable = page > 0;
            next.interactable = page + 1 < pages;
            for (int i = 0; i < filters.Length; i++)
                filters[i].GetComponent<Image>().color = i == filter ? GameplayUi.Yellow : GameplayUi.Mist;
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i + page * cards.Length;
                cards[i].gameObject.SetActive(index < filtered.Count);
                if (index < filtered.Count)
                {
                    var move = filtered[index];
                    cardNames[i].text = move.name;
                    cardDetails[i].text = $"{move.kind} · {move.duration:0.00} s · {MoveValidator.FrameCount(move)} frames";
                    SetIcon(cardIcons[i], move.kind);
                }
                var assigned = Assigned(i);
                SetIcon(slotIcons[i], assigned?.kind ?? (i == 3 ? MoveKind.Guard : i == 1 ? MoveKind.Kick : MoveKind.Punch));
                slotIcons[i].color = assigned == null ? new Color(1, 1, 1, .5f) : Color.white;
                slotLabels[i].text = $"{SkillBindingsPanel.Label(i)}  ·  {dialogs.KeyLabel(i)}\n{(assigned?.name ?? "Empty")}";
                slotActionIcons[i].enabled = assigned != null && slotActionIcons[i].sprite != null;
                slotPluses[i].text = assigned == null ? "+" : slotActionIcons[i].enabled ? "" : "×";
            }
        }

        private MoveDefinition Assigned(int skill)
        {
            string id = skill == 3 ? guardIds?[0] : skillIds?[SkillBindingsPanel.StorageSlot(skill)];
            return string.IsNullOrEmpty(id) ? null : moves.Find(move => move.id == id);
        }

        private void SelectMove(int index)
        {
            if (index >= filtered.Count) return;
            var move = MoveFactory.Clone(filtered[index]);
            dialogs.OpenMove(move, () => EditRequested?.Invoke(move), () => DeleteRequested?.Invoke(move));
        }

        private void OpenSlot(int skill) => dialogs.OpenSlot(skill, Assigned(skill), moves);

        private Button AddButton(Transform parent, string name, string title, float x, float y, float w, float h, Color color, Action click)
        {
            var button = GameplayUi.Button(parent, name, title, x, y, w, h, Font, color, Shape);
            button.onClick.AddListener(() => click());
            return button;
        }

        private TextMeshProUGUI Label(Transform parent, string name, string value, float x, float y, float w, float h, float size)
        {
            var label = GameplayUi.Text(parent, name, value, x, y, w, h, Font, size);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        private static Image Icon(Transform parent, float x, float y, float size)
        {
            var image = GameplayUi.Panel(parent, "Move icon", x, y, size, size, Color.white).GetComponent<Image>();
            image.preserveAspect = true;
            return image;
        }

        private void SetIcon(Image image, MoveKind kind)
        {
            string id = kind == MoveKind.Kick ? "move_tornado" : kind == MoveKind.Guard ? "move_ironwall" : "move_uppercut";
            image.sprite = sprites?.GetSprite(id);
            image.enabled = image.sprite != null;
        }
    }
}
