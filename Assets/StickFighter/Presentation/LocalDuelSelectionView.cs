using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed class LocalDuelSelectionView : MonoBehaviour
    {
        private const int PageSize = 6;
        private static readonly string[] BuiltinIds = { SkillLoadout.Punch, SkillLoadout.Kick, SkillLoadout.Guard };
        private static readonly Color[] PlayerColors = { GameplayUi.Teal, new Color32(178, 55, 71, 255) };
        private LocalDuelSelection selection;
        private readonly List<ShopItemDefinition> skins = new List<ShopItemDefinition>();
        private readonly List<MoveDefinition> moves = new List<MoveDefinition>();
        private readonly Image[] portraits = new Image[2], options = new Image[PageSize];
        private readonly TextMeshProUGUI[] skinTitles = new TextMeshProUGUI[2], statuses = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] optionNames = new TextMeshProUGUI[PageSize];
        private readonly TextMeshProUGUI[,] skills = new TextMeshProUGUI[2, 3], markers = new TextMeshProUGUI[PageSize, 2];
        private TextMeshProUGUI heading, hint;
        private ShopSpriteLibrary art;
        private Action<LocalDuelMatch> startMatch;
        private int page;

        internal void Initialize(RectTransform parent, TMP_FontAsset font, Sprite shape, ShopSpriteLibrary sprites,
            Action back, Action<LocalDuelMatch> start)
        {
            art = sprites;
            startMatch = start;
            var frame = GameplayUi.Rect(parent, "Selection layout", 0, 0, 1600, 900);
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
            frame.anchoredPosition = Vector2.zero;
            GameplayUi.Button(frame, "Back", "‹ BACK", 60, 44, 144, 54, font, Color.white, shape).onClick.AddListener(() => back());
            GameplayUi.Text(frame, "Title", "LOCAL 1V1", 300, 34, 1000, 70, font, 52);
            BuildPlayer(frame, font, shape, 0, 60);
            BuildPlayer(frame, font, shape, 1, 1180);

            var center = GameplayUi.Panel(frame, "Shared roster", 438, 132, 724, 650, Color.white, shape);
            heading = GameplayUi.Text(center, "Selection stage", "", 24, 20, 676, 52, font, 36);
            hint = GameplayUi.Text(center, "Selection instructions", "", 24, 536, 676, 88, font, 24);
            for (int i = 0; i < options.Length; i++)
            {
                var tile = GameplayUi.Panel(center, "Roster option " + (i + 1), 28 + i % 3 * 224, 92 + i / 3 * 212,
                    212, 196, GameplayUi.Mist, shape);
                options[i] = Artwork(tile, "Roster image", 47, 16, 118, 118);
                optionNames[i] = GameplayUi.Text(tile, "Option name", "", 8, 130, 196, 36, font, 23);
                for (int player = 0; player < 2; player++)
                {
                    markers[i, player] = GameplayUi.Text(tile, "Player cursor " + (player + 1),
                        "P" + (player + 1), 34 + player * 90, 168, 54, 25, font, 20);
                    markers[i, player].color = PlayerColors[player];
                }
            }
        }

        private void BuildPlayer(Transform frame, TMP_FontAsset font, Sprite shape, int player, int x)
        {
            var panel = GameplayUi.Panel(frame, "Player " + (player + 1), x, 132, 360, 650, Color.white, shape);
            var title = GameplayUi.Text(panel, "Player title", "PLAYER " + (player + 1), 20, 20, 320, 52, font, 36);
            title.color = PlayerColors[player];
            portraits[player] = Artwork(panel, "Fighter portrait", 52, 74, 256, 248);
            if (player == 1) portraits[player].rectTransform.localScale = new Vector3(-1, 1, 1);
            skinTitles[player] = GameplayUi.Text(panel, "Selected skin", "", 18, 315, 324, 42, font, 28);
            statuses[player] = GameplayUi.Text(panel, "Selection status", "", 18, 358, 324, 38, font, 21);
            statuses[player].color = PlayerColors[player];
            for (int i = 0; i < 3; i++)
            {
                var slot = GameplayUi.Panel(panel, "Skill " + (i + 1), 18, 410 + i * 50, 324, 43, GameplayUi.Mist, shape);
                skills[player, i] = GameplayUi.Text(slot, "Move name", "", 8, 0, 308, 43, font, 23);
            }
            string keys = player == 0 ? "W A S D  Browse    ·    F  Confirm" : "ARROWS  Browse    ·    J  Confirm";
            GameplayUi.Text(panel, "Selection keys", keys, 12, 571, 336, 35, font, 20);
            string fightKeys = player == 0 ? "Fight   A/D · W · F/G/H · Q Guard" : "Fight   ←/→ · ↑ · J/K/L · RShift Guard";
            GameplayUi.Text(panel, "Fight keys", fightKeys, 12, 605, 336, 28, font, 18);
        }

        internal void Open(IReadOnlyList<ShopItemDefinition> catalog, IReadOnlyList<MoveDefinition> library)
        {
            skins.Clear();
            foreach (var item in catalog)
                if (item.category == "Skin") skins.Add(item);
            moves.Clear();
            foreach (string id in BuiltinIds) moves.Add(SkillLoadout.Builtin(id));
            foreach (var move in library)
                if (MoveValidator.Validate(move) == null) moves.Add(MoveFactory.Clone(move));
            selection = new LocalDuelSelection(skins.Count, moves.Count);
            page = 0;
            Refresh();
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || keys.escapeKey.wasPressedThisFrame || selection == null || selection.Ready) return;
            bool changed = ReadPlayer(0, keys.aKey.wasPressedThisFrame, keys.dKey.wasPressedThisFrame,
                keys.wKey.wasPressedThisFrame, keys.sKey.wasPressedThisFrame, keys.fKey.wasPressedThisFrame);
            changed |= ReadPlayer(1, keys.leftArrowKey.wasPressedThisFrame, keys.rightArrowKey.wasPressedThisFrame,
                keys.upArrowKey.wasPressedThisFrame, keys.downArrowKey.wasPressedThisFrame, keys.jKey.wasPressedThisFrame);
            if (changed)
            {
                int previous = selection.Stage;
                selection.Advance();
                if (selection.Ready)
                {
                    StartSelectedMatch();
                    return;
                }
                if (previous != selection.Stage) page = 0;
                Refresh();
            }
        }

        private bool ReadPlayer(int player, bool left, bool right, bool up, bool down, bool confirm)
        {
            bool changed = selection.Browse(player, (right ? 1 : 0) - (left ? 1 : 0), (down ? 1 : 0) - (up ? 1 : 0));
            if (changed || confirm && !selection.Locked(player)) page = selection.Cursor(player) / PageSize;
            return (confirm && selection.Confirm(player)) || changed;
        }

        private void StartSelectedMatch()
        {
            var match = new LocalDuelMatch();
            for (int player = 0; player < 2; player++)
            {
                match.Colors[player] = skins[selection.Skin(player)].color;
                for (int slot = 0; slot < SkillLoadout.AttackButtons; slot++)
                {
                    int index = selection.Move(player, slot);
                    match.Moves[player, slot] = moves[index];
                    match.Authored[player, slot] = index >= BuiltinIds.Length;
                }
            }
            startMatch(match);
        }

        private void Refresh()
        {
            bool pickingSkin = selection.PickingSkin;
            heading.text = pickingSkin ? "1 / 4   SELECT SKIN"
                : $"{selection.Stage + 1} / 4   CHOOSE SKILL {selection.Stage}";
            int pages = (selection.OptionCount + PageSize - 1) / PageSize;
            hint.text = pages > 1 ? $"Page {page + 1}/{pages}  ·  Browse to change pages\nBoth players confirm to continue."
                : "Both players confirm to continue.";
            for (int i = 0; i < options.Length; i++)
            {
                int index = page * PageSize + i;
                bool visible = index < selection.OptionCount;
                var tile = (RectTransform)options[i].transform.parent;
                tile.gameObject.SetActive(visible);
                if (!visible) continue;
                tile.anchoredPosition = new Vector2(28 + i % 3 * 224,
                    selection.OptionCount > 3 ? -92 - i / 3 * 212 : -190);
                options[i].sprite = art?.GetSprite(pickingSkin ? skins[index].id : MoveIcon(moves[index].kind));
                options[i].enabled = options[i].sprite != null;
                optionNames[i].text = pickingSkin ? skins[index].name : moves[index].name;
                for (int player = 0; player < 2; player++)
                {
                    markers[i, player].enabled = selection.Cursor(player) == index;
                    markers[i, player].text = selection.Locked(player) ? $"P{player + 1} ✓" : $"P{player + 1}";
                }
            }
            for (int player = 0; player < 2; player++)
            {
                var skin = skins[pickingSkin ? selection.Cursor(player) : selection.Skin(player)];
                portraits[player].sprite = art?.GetSprite(skin.id);
                portraits[player].enabled = portraits[player].sprite != null;
                skinTitles[player].text = skin.name;
                string status = selection.Locked(player) ? "CONFIRMED"
                    : pickingSkin ? "CHOOSING SKIN" : $"CHOOSING SKILL {selection.Stage}";
                int playerPage = selection.Cursor(player) / PageSize;
                statuses[player].text = playerPage == page ? status : $"{status} · PAGE {playerPage + 1}";
                for (int i = 0; i < 3; i++)
                {
                    int move = selection.Move(player, i);
                    string name = move >= 0 ? moves[move].name : selection.Stage == i + 1 ? moves[selection.Cursor(player)].name : "—";
                    skills[player, i].text = $"Skill {i + 1}  ·  {name}";
                }
            }
        }

        private static string MoveIcon(MoveKind kind) =>
            kind == MoveKind.Kick ? "move_tornado" : kind == MoveKind.Guard ? "move_ironwall" : "move_uppercut";

        private static Image Artwork(Transform parent, string name, float x, float y, float width, float height)
        {
            var image = GameplayUi.Panel(parent, name, x, y, width, height, Color.white).GetComponent<Image>();
            image.preserveAspect = true;
            image.rectTransform.pivot = Vector2.one * .5f;
            image.rectTransform.anchoredPosition = new Vector2(x + width * .5f, -y - height * .5f);
            return image;
        }
    }
}
