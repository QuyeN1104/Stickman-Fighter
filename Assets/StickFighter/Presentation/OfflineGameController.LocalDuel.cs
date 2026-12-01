using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed partial class OfflineGameController
    {
        private const string LocalDuelScreen = "LocalDuel";
        private const string LocalDuelResult = "LocalDuelResult";
        private static readonly Key[] LocalPlayerOneSkills = { Key.F, Key.G, Key.H };
        private static readonly Key[] LocalPlayerTwoSkills = { Key.J, Key.K, Key.L };
        private readonly MoveDefinition localGuard = MoveFactory.Guard();
        private readonly bool[] localGuardHeld = new bool[2];
        private LocalDuelSelectionView localDuelSelection;
        private LocalDuelMatch localDuel;
        private TextMeshProUGUI localResultTitle;
        private int localStartFrame;

        private void InitializeLocalDuel()
        {
            var modes = views["FightModes"];
            var card = Find(modes.transform, "LOCAL 1V1");
            if (card == null) return;
            var button = card.GetComponentInChildren<Button>(true);
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            label.text = "SELECT FIGHTERS";
            button.GetComponent<Image>().color = GameplayUi.Yellow;
            label.color = GameplayUi.Navy;
            foreach (var text in card.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (text.text == "COMING SOON") text.text = "SHARED KEYBOARD";

            var view = GameplayUi.Panel(modes.transform.parent, LocalDuelScreen, 0, 0, 1600, 900, GameplayUi.Mist);
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = view.offsetMax = Vector2.zero;
            localDuelSelection = view.gameObject.AddComponent<LocalDuelSelectionView>();
            localDuelSelection.Initialize(view, label.font, button.GetComponent<Image>().sprite,
                views["Shop"].GetComponent<ShopSpriteLibrary>(), () => Navigate("Back"), StartLocalDuel);
            views.Add(LocalDuelScreen, view.gameObject);
            InitializeLocalDuelResult(modes.transform.parent, label.font, button.GetComponent<Image>().sprite);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                feedback.Cue("select");
                EventSystem.current?.SetSelectedGameObject(null);
                ReloadLibrary();
                localDuelSelection.Open(shopManager.GetCatalog(), library);
                Show(LocalDuelScreen);
            });
        }

        private void InitializeLocalDuelResult(Transform parent, TMP_FontAsset font, Sprite shape)
        {
            var overlay = GameplayUi.Panel(parent, LocalDuelResult, 0, 0, 1600, 900, new Color(.02f, .08f, .2f, .78f));
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().raycastTarget = true;
            var card = GameplayUi.Panel(overlay, "Local match result", 0, 0, 620, 235, GameplayUi.Mist, shape);
            card.anchorMin = card.anchorMax = card.pivot = Vector2.one * .5f;
            card.anchoredPosition = Vector2.zero;
            localResultTitle = GameplayUi.Text(card, "Winner", "", 24, 27, 572, 86, font, 51);
            GameplayUi.Button(card, "Modes", "FIGHT MODES", 32, 144, 260, 56, font, Color.white, shape)
                .onClick.AddListener(() => Navigate("FightModes"));
            var rematch = GameplayUi.Button(card, "Rematch", "REMATCH", 328, 144, 260, 56, font, GameplayUi.Yellow, shape);
            rematch.onClick.AddListener(() => StartLocalDuel(localDuel));
            GameplayUi.EnableMenuButtons(overlay.gameObject);
            views.Add(LocalDuelResult, overlay.gameObject);
        }

        private void StartLocalDuel(LocalDuelMatch match)
        {
            localStartFrame = Time.frameCount;
            StartConfiguredMatch(false, match);
        }

        private void FinishLocalDuel(RoundOutcome outcome)
        {
            localResultTitle.text = outcome == RoundOutcome.Draw ? "DOUBLE KO / DRAW"
                : outcome == RoundOutcome.PlayerWon ? "PLAYER 1 WINS" : "PLAYER 2 WINS";
            feedback.Cue(outcome == RoundOutcome.Draw ? "ko" : "victory");
            Show(LocalDuelResult);
            GameplayUi.EnsureMenuFocus(views[LocalDuelResult]);
        }

        private void ReadLocalDuelInput(Keyboard keyboard)
        {
            if (Time.frameCount == localStartFrame) return;
            DriveLocalFighter(0, player, keyboard, Key.A, Key.D, Key.W, Key.Q, Key.LeftCtrl, LocalPlayerOneSkills);
            DriveLocalFighter(1, opponent, keyboard, Key.LeftArrow, Key.RightArrow, Key.UpArrow, Key.RightShift, Key.RightCtrl, LocalPlayerTwoSkills);
        }

        private void DriveLocalFighter(int index, PrototypeFighter fighter, Keyboard keyboard,
            Key left, Key right, Key jump, Key guard, Key dash, Key[] skills)
        {
            bool hasKeyboard = keyboard != null;
            fighter.Move(hasKeyboard ? (keyboard[right].isPressed ? 1 : 0) - (keyboard[left].isPressed ? 1 : 0) : 0);
            if (hasKeyboard && keyboard[dash].wasPressedThisFrame) fighter.Dash();
            fighter.SetJumpHeld(hasKeyboard && keyboard[jump].isPressed);
            if (hasKeyboard && keyboard[jump].wasPressedThisFrame) fighter.Jump();
            bool guardHeld = hasKeyboard && keyboard[guard].isPressed;
            if (guardHeld != localGuardHeld[index])
            {
                localGuardHeld[index] = guardHeld;
                fighter.SetGuardHeld(guardHeld, guardHeld ? localGuard : null);
            }
            if (!hasKeyboard) return;
            for (int slot = 0; slot < skills.Length; slot++)
            {
                if (!keyboard[skills[slot]].wasPressedThisFrame) continue;
                var move = localDuel.Moves[index, slot];
                if (localDuel.Authored[index, slot]) fighter.AttackAuthored(move);
                else fighter.Attack(move);
            }
        }
    }

    internal sealed class LocalDuelMatch
    {
        internal readonly Color[] Colors = new Color[2];
        internal readonly MoveDefinition[,] Moves = new MoveDefinition[2, SkillLoadout.AttackButtons];
        internal readonly bool[,] Authored = new bool[2, SkillLoadout.AttackButtons];
    }
}
