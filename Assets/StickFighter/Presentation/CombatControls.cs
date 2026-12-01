using System;
using TMPro;
using UnityEngine;

namespace StickFighter
{
    public sealed class CombatControls : MonoBehaviour
    {
        private readonly UnityEngine.UI.Button[] buttons = new UnityEngine.UI.Button[SkillLoadout.AttackButtons];
        private readonly RectTransform[] skillCooldowns = new RectTransform[SkillLoadout.AttackButtons];
        private readonly RectTransform[] health = new RectTransform[2], stamina = new RectTransform[2];
        private readonly TextMeshProUGUI[] hpLabels = new TextMeshProUGUI[2], stLabels = new TextMeshProUGUI[2], recoveryLabels = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] fighterNames = new TextMeshProUGUI[2], duelKeys = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[,] duelSkills = new TextMeshProUGUI[2, SkillLoadout.AttackButtons];
        private readonly GameObject[] movementButtons = new GameObject[3];
        private Func<int, MoveDefinition> skillMove;
        private Func<int, string> keyLabels;
        private Func<string> guardName;
        private RectTransform knockoutPanel;
        private TextMeshProUGUI guardText, roundClock, speedLabel, knockoutText;
        private HeldControl guardInput;
        private UnityEngine.UI.Button guardButton;
        private UnityEngine.UI.Button draftButton, dashButton;
        private RectTransform dashCooldown, draftCooldown;
        private bool draftUsesAttackCooldown;
        private TextMeshProUGUI draftLabel;
        private UnityEngine.UI.Image trainingExitIcon;
        private Sprite trainingHomeSprite, trainingBackSprite;
        private bool localDuel;
        private const float BarWidth = 440f;
        private static readonly Vector2 MovementSize = new Vector2(124, 58), SkillSize = new Vector2(184, 58);
        private static readonly Color ControlPlate = new Color(.024f, .114f, .286f, .86f);
        private static readonly Color GuardPlate = new Color(1f, .84f, .19f, .91f);

        public void Initialize(Transform root, Action<int> attack, Action<bool> guard, Action dash,
            Func<int, MoveDefinition> moveProvider, Func<string> guardNameProvider, Func<int, string> keyboardLabel)
        {
            skillMove = moveProvider; guardName = guardNameProvider; keyLabels = keyboardLabel;
            HidePreviewChrome(root);
            var a = OfflineGameController.Find(root, "Button A  /  JAB").GetComponent<UnityEngine.UI.Button>();
            var b = OfflineGameController.Find(root, "Button B  /  KICK").GetComponent<UnityEngine.UI.Button>();
            var font = a.GetComponentInChildren<TextMeshProUGUI>().font;
            var shape = a.GetComponent<UnityEngine.UI.Image>().sprite;
            buttons[0] = a; buttons[1] = b;
            for (int i = 0; i < buttons.Length; i++)
            {
                int slot = i;
                if (i >= 2) buttons[i] = GameplayUi.Button(root, "Button " + (char)('A' + i), "", 0, 0, 145, 110, font, GameplayUi.Navy, shape);
                var button = buttons[i];
                button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                PlaceControl(button, ControlSlot(i, SkillSize, true), SkillSize, true, ControlPlate);
                skillCooldowns[i] = BuildCooldownShade(button);
                var caption = button.GetComponentInChildren<TextMeshProUGUI>();
                caption.textWrappingMode = TextWrappingModes.Normal;
                button.onClick.AddListener(() => attack(slot));
            }
            for (int i = 0; i < 2; i++)
            {
                var hud = GameplayUi.Panel(root, i == 0 ? "Player HUD" : "Opponent HUD", 0, 0, 520, 128, new Color(.92f, .98f, .99f, .94f), shape);
                hud.anchorMin = hud.anchorMax = hud.pivot = new Vector2(i == 0 ? 0 : 1, 1);
                hud.anchoredPosition = new Vector2(i == 0 ? 40 : -40, -24);
                fighterNames[i] = GameplayUi.Text(hud, "Fighter name", i == 0 ? "YOU" : root.name == "Training" ? "DUMMY" : "OPPONENT",
                    18, 10, 170, 32, font, 26);
                hpLabels[i] = GameplayUi.Text(hud, "HP number", $"HP {FighterVitals.MaxHealth} / {FighterVitals.MaxHealth}", 285, 10, 210, 32, font, 21);
                GameplayUi.Panel(hud, "HP track", 40, 50, BarWidth, 20, new Color(0, 0, 0, .15f));
                health[i] = GameplayUi.Panel(hud, "HP fill", 40, 50, BarWidth, 20, GameplayUi.HealthRed);
                GameplayUi.Text(hud, "ST caption", "ST", 10, 78, 30, 23, font, 17);
                GameplayUi.Panel(hud, "ST track", 40, 82, BarWidth, 11, new Color(0, 0, 0, .15f));
                stamina[i] = GameplayUi.Panel(hud, "ST fill", 40, 82, BarWidth, 11, GameplayUi.Yellow);
                stLabels[i] = GameplayUi.Text(hud, "ST number", GuardRules.MaxStamina.ToString("0"), 447, 98, 40, 26, font, 18);
                recoveryLabels[i] = GameplayUi.Text(hud, "Recovery", "+" + GuardRules.ReleasedRecoveryRate.ToString("0.00") + " ST/s", 40, 98, 350, 26, font, 17);
            }
            var timer = GameplayUi.Panel(root, "Match timer", 0, 0, 128, 60, ControlPlate, shape);
            TopCenter(timer, new Vector2(0, -24), new Vector2(128, 60));
            roundClock = GameplayUi.Text(timer, "Round clock", "00:00", 0, 0, 128, 60, font, 35);
            roundClock.color = Color.white;
            speedLabel = GameplayUi.Text(root, "Impact speed", "", 0, 0, 300, 32, font, 18);
            TopCenter(speedLabel.rectTransform, new Vector2(0, -92), new Vector2(300, 32));
            PlaceNavigation(root, "Button BACK", "BackIcon", -108);
            PlaceNavigation(root, "Button HOME", "HomeIcon", -108);
            PlaceNavigation(root, "Button PAUSE", "PauseIcon", 108);
            PlaceNavigation(root, "Button RESET", "ResetIcon", 178);
            string[] movement = { "LEFT", "RIGHT", "JUMP" };
            for (int i = 0; i < movement.Length; i++)
            {
                var button = OfflineGameController.Find(root, "Button " + movement[i]).GetComponent<UnityEngine.UI.Button>();
                movementButtons[i] = button.gameObject;
                PlaceControl(button, ControlSlot(i, MovementSize, false), MovementSize, false, ControlPlate);
            }
            dashButton = GameplayUi.Button(root, "Button DASH", "DASH\nLEFT CTRL", 0, 0, 132, 74, font, GuardPlate, shape);
            PlaceControl(dashButton, ControlSlot(3, MovementSize, false), MovementSize, false, GuardPlate);
            dashCooldown = BuildCooldownShade(dashButton);
            var dashColors = dashButton.colors;
            dashColors.disabledColor = Color.white;
            dashButton.colors = dashColors;
            dashButton.onClick.AddListener(() => dash());
            guardButton = GameplayUi.Button(root, "Button GUARD", "GUARD", 0, 0, 132, 74, font, GuardPlate, shape);
            PlaceControl(guardButton, ControlSlot(3, SkillSize, true), SkillSize, true, GuardPlate);
            guardInput = guardButton.gameObject.AddComponent<HeldControl>();
            guardInput.Changed += held => guard(held);
            guardText = GameplayUi.Text(root, "Actual guard state", "", 0, 0, 500, 35, font, 20);
            TopCenter(guardText.rectTransform, new Vector2(0, -150), new Vector2(500, 35));

            knockoutPanel = GameplayUi.Rect(root, "KO overlay", 0, 0, 900, 210);
            knockoutPanel.anchorMin = knockoutPanel.anchorMax = knockoutPanel.pivot = new Vector2(.5f, .5f);
            knockoutPanel.anchoredPosition = new Vector2(0, 20);
            knockoutText = GameplayUi.Text(knockoutPanel, "KO", "", 0, 0, 900, 210, font, 110);
            knockoutText.color = GameplayUi.Yellow;
            knockoutPanel.gameObject.SetActive(false);
            if (root.name == "Battle") BuildDuelKeyLabels(root, font, shape);
            Refresh();
        }

        private void BuildDuelKeyLabels(Transform root, TMP_FontAsset font, Sprite shape)
        {
            for (int i = 0; i < duelKeys.Length; i++)
            {
                bool right = i == 1;
                var size = new Vector2(590, 96);
                var plate = GameplayUi.Panel(root, $"Player {i + 1} keys", 0, 0, size.x, size.y, ControlPlate, shape);
                GameplayUi.Bottom(plate, new Vector2(right ? -24 : 24, 24), size, right);
                duelKeys[i] = DuelLabel(plate, "Movement keys", 12, 7, 566, font);
                for (int slot = 0; slot < SkillLoadout.AttackButtons; slot++)
                    duelSkills[i, slot] = DuelLabel(plate, $"Skill {slot + 1}", 12 + slot * 190, 48, 186, font);
                plate.gameObject.SetActive(false);
            }
        }

        private static TextMeshProUGUI DuelLabel(Transform parent, string name, float x, float y, float width, TMP_FontAsset font)
        {
            var label = GameplayUi.Text(parent, name, "", x, y, width, 38, font, 21);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = Color.white;
            return label;
        }

        internal void SetLocalDuel(LocalDuelMatch duel)
        {
            localDuel = duel != null;
            fighterNames[0].text = localDuel ? "PLAYER 1" : "YOU";
            fighterNames[1].text = localDuel ? "PLAYER 2" : "OPPONENT";
            foreach (var button in movementButtons) button.SetActive(!localDuel);
            foreach (var button in buttons) button.gameObject.SetActive(!localDuel);
            guardButton.gameObject.SetActive(!localDuel);
            dashButton.gameObject.SetActive(!localDuel);
            for (int i = 0; i < duelKeys.Length; i++)
            {
                duelKeys[i].transform.parent.gameObject.SetActive(localDuel);
                if (!localDuel) continue;
                duelKeys[i].text = i == 0 ? "A/D MOVE   W JUMP   Q GUARD   LCTRL DASH"
                    : "←/→ MOVE   ↑ JUMP   RSHIFT GUARD   RCTRL DASH";
                string keys = i == 0 ? "FGH" : "JKL";
                for (int slot = 0; slot < SkillLoadout.AttackButtons; slot++)
                    duelSkills[i, slot].text = $"{keys[slot]} · {duel.Moves[i, slot].name}";
            }
        }

        public void BindTrainingDraft(Action playDraft, Sprite backSprite)
        {
            var template = OfflineGameController.Find(transform, "Button EDIT MOVE");
            draftButton = template.GetComponent<UnityEngine.UI.Button>();
            draftButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            draftButton.onClick.AddListener(() => playDraft());
            PlaceControl(draftButton, new Vector2(-112, 24), new Vector2(224, 74), false, new Color(.66f, .95f, .92f));
            draftCooldown = BuildCooldownShade(draftButton);
            var rect = (RectTransform)template;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            draftLabel = draftButton.GetComponentInChildren<TextMeshProUGUI>();
            draftLabel.color = GameplayUi.Navy;
            draftLabel.textWrappingMode = TextWrappingModes.Normal;
            draftLabel.fontSizeMax = 22;
            trainingExitIcon = OfflineGameController.Find(transform, "HomeIcon")?.GetComponent<UnityEngine.UI.Image>();
            if (trainingExitIcon != null) trainingHomeSprite = trainingExitIcon.sprite;
            trainingBackSprite = backSprite;
            SetTrainingDraft(null);
        }

        public void SetTrainingDraft(MoveDefinition move)
        {
            if (draftButton == null) return;
            bool testing = move != null;
            draftUsesAttackCooldown = testing && move.kind != MoveKind.Guard;
            draftButton.gameObject.SetActive(testing);
            if (testing) draftLabel.text = "U · TEST DRAFT\n" + move.name;
            if (trainingExitIcon != null)
                trainingExitIcon.sprite = testing && trainingBackSprite != null ? trainingBackSprite : trainingHomeSprite;
        }

        private static RectTransform BuildCooldownShade(UnityEngine.UI.Button button)
        {
            var mask = GameplayUi.Rect(button.transform, "Cooldown mask", 0, 0, 0, 0);
            mask.SetAsFirstSibling();
            mask.anchorMin = Vector2.zero;
            mask.anchorMax = Vector2.one;
            mask.offsetMin = mask.offsetMax = Vector2.zero;
            mask.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();

            // Clip a full-height copy of the button shape so the rounded corners stay aligned.
            float height = ((RectTransform)button.transform).sizeDelta.y;
            var shade = GameplayUi.Panel(mask, "Dimmed area", 0, 0, 0, height,
                new Color(0f, 0f, 0f, .42f), button.image.sprite);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.right;
            shade.pivot = Vector2.zero;
            shade.anchoredPosition = Vector2.zero;
            mask.gameObject.SetActive(false);
            return mask;
        }

        private static void SetCooldownReveal(RectTransform mask, float progress)
        {
            mask.anchorMax = new Vector2(1f, 1f - progress);
            mask.gameObject.SetActive(progress < 1f);
        }

        private static void HidePreviewChrome(Transform root)
        {
            foreach (Transform child in root)
            {
                if (child.GetComponent<TextMeshProUGUI>() != null
                    || child.name.StartsWith("Badge ", StringComparison.Ordinal)
                    || child.name.EndsWith("Shadow", StringComparison.Ordinal)
                    || child.name.EndsWith("HealthTrack", StringComparison.Ordinal)
                    || child.name.EndsWith("HealthFill", StringComparison.Ordinal))
                    child.gameObject.SetActive(false);
                else if (child.name == "Player Name Surface" || child.name == "Opponent Name Surface"
                    || child.name == "TimerPlate" || child.name == "Training Title Surface"
                    || child.name == "Floor" || child.name == "FloorLine"
                    || child.name == "Line" || child.name == "Circle")
                    child.gameObject.SetActive(false);
            }
        }

        private static void PlaceControl(UnityEngine.UI.Button button, Vector2 offset, Vector2 size, bool right, Color plate)
        {
            GameplayUi.Bottom((RectTransform)button.transform, offset, size, right);
            button.GetComponent<UnityEngine.UI.Image>().color = plate;
            var caption = button.GetComponentInChildren<TextMeshProUGUI>();
            caption.color = plate == GuardPlate ? GameplayUi.Navy : Color.white;
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = new Vector2(8, 5);
            caption.rectTransform.offsetMax = new Vector2(-8, -5);
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 14;
            caption.fontSizeMax = 25;
            caption.overflowMode = TextOverflowModes.Ellipsis;
        }

        private static Vector2 ControlSlot(int slot, Vector2 size, bool right)
        {
            int column = slot % 2;
            float x = right ? -24 - (1 - column) * (size.x + 8) : 24 + column * (size.x + 8);
            return new Vector2(x, 24 + (1 - slot / 2) * (size.y + 8));
        }

        private static void PlaceNavigation(Transform root, string buttonName, string iconName, float x)
        {
            var control = OfflineGameController.Find(root, buttonName);
            if (control == null) return;
            TopCenter((RectTransform)control, new Vector2(x, -24), new Vector2(60, 60));
            control.GetComponent<UnityEngine.UI.Image>().color = new Color(.92f, .98f, .99f, .90f);
            var icon = control.Find(iconName) as RectTransform;
            if (icon != null)
            {
                icon.anchorMin = icon.anchorMax = icon.pivot = Vector2.one * .5f;
                icon.anchoredPosition = Vector2.zero;
                icon.sizeDelta = new Vector2(36, 36);
            }
        }

        private static void TopCenter(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }
        public void Refresh()
        {
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].GetComponentInChildren<TextMeshProUGUI>().text = $"Skill {i + 1} · {keyLabels(i)}\n{skillMove(i).name}";
            guardButton.GetComponentInChildren<TextMeshProUGUI>().text = $"Guard · {keyLabels(3)}\n{guardName()}";
        }
        public void SetState(PrototypeFighter player, PrototypeFighter opponent, float speed, string ko, float time, bool canFight)
        {
            for (int i = 0; i < 2; i++)
            {
                var fighter = i == 0 ? player : opponent;
                health[i].sizeDelta = new Vector2(BarWidth * FighterVitals.HealthFraction(fighter.Health), 20);
                stamina[i].sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(fighter.Stamina / GuardRules.MaxStamina), 11);
                hpLabels[i].text = $"HP {fighter.Health} / {FighterVitals.MaxHealth}";
                stLabels[i].text = Mathf.FloorToInt(fighter.Stamina).ToString();
                recoveryLabels[i].text = !fighter.Alive ? "KO" : "+" + fighter.RecoveryRate.ToString("0.00") + " ST/s / " + (fighter.IsGuarding ? "GUARD" : "RELEASED");
            }
            int seconds = Mathf.Max(0, (int)time);
            roundClock.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            speedLabel.text = speed > 0f && speed < .99f ? "SLOW MOTION / " + speed.ToString("0.00") + "x" : "";
            guardText.text = player.GuardStaminaBlocked ? "GUARD SWITCH / NOT ENOUGH STAMINA"
                : player.IsGuarding ? player.ActiveGuardName + " / " + player.LastGuardCost.ToString("0.00") + " ST entry" : "";
            guardButton.GetComponent<UnityEngine.UI.Image>().color = player.IsGuarding ? ControlPlate : GuardPlate;
            guardButton.GetComponentInChildren<TextMeshProUGUI>().color = player.IsGuarding ? GameplayUi.Yellow : GameplayUi.Navy;
            knockoutText.text = ko ?? "";
            knockoutPanel.gameObject.SetActive(!string.IsNullOrEmpty(ko));
            // Inactive screens have not run TMP Awake, so defer renderer-dependent styling.
            if (knockoutText.isActiveAndEnabled)
            {
                knockoutText.outlineWidth = .18f;
                knockoutText.outlineColor = GameplayUi.Navy;
            }
            guardText.gameObject.SetActive(!localDuel && string.IsNullOrEmpty(ko));
            float attackProgress = player.AttackCooldownProgress;
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].interactable = canFight;
                SetCooldownReveal(skillCooldowns[i], skillMove(i).kind == MoveKind.Guard ? 1f : attackProgress);
            }
            guardButton.interactable = canFight;
            dashButton.interactable = canFight && player.CanDash;
            SetCooldownReveal(dashCooldown, player.DashCooldownProgress);
            guardInput.enabled = canFight;
            if (draftButton != null)
            {
                draftButton.interactable = canFight;
                SetCooldownReveal(draftCooldown, draftUsesAttackCooldown ? attackProgress : 1f);
            }
        }

    }
}
