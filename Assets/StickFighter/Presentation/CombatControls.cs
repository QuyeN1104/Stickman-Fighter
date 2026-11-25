using System;
using TMPro;
using UnityEngine;

namespace StickFighter
{
    public sealed class CombatControls : MonoBehaviour
    {
        private readonly UnityEngine.UI.Button[] buttons = new UnityEngine.UI.Button[SkillLoadout.AttackButtons];
        private readonly TextMeshProUGUI[] choices = new TextMeshProUGUI[5], guardChoices = new TextMeshProUGUI[5];
        private readonly RectTransform[] health = new RectTransform[2], stamina = new RectTransform[2];
        private readonly TextMeshProUGUI[] hpLabels = new TextMeshProUGUI[2], stLabels = new TextMeshProUGUI[2], recoveryLabels = new TextMeshProUGUI[2];
        private Func<int, SkillGesture, string> names;
        private Func<SkillGesture, string> guardNames;
        private RectTransform popup, guardPopup, knockoutPanel;
        private TextMeshProUGUI guardText, popupTitle, roundClock, speedLabel, knockoutText;
        private GuardGestureControl guardInput;
        private UnityEngine.UI.Button guardButton;
        private UnityEngine.UI.Button draftButton;
        private TextMeshProUGUI draftLabel;
        private UnityEngine.UI.Image trainingExitIcon;
        private Sprite trainingHomeSprite, trainingBackSprite;
        private const float BarWidth = 440f;
        private static readonly Color ControlPlate = new Color(.024f, .114f, .286f, .86f);
        private static readonly Color GuardPlate = new Color(1f, .84f, .19f, .91f);

        public void Initialize(Transform root, Action<int, SkillGesture> attack, Action<bool, SkillGesture> guard,
            Func<int, SkillGesture, string> nameProvider, Func<SkillGesture, string> guardNameProvider)
        {
            names = nameProvider; guardNames = guardNameProvider;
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
                PlaceControl(button, new Vector2(-24 - (3 - i) * 144, 24), new Vector2(132, 74), true, ControlPlate);
                var caption = button.GetComponentInChildren<TextMeshProUGUI>();
                caption.textWrappingMode = TextWrappingModes.Normal;
                var input = button.gameObject.AddComponent<SkillGestureControl>();
                input.Selected += gesture => attack(slot, gesture);
                input.Preview += gesture => Preview(slot, gesture);
                input.Closed += () => { if (popup != null) popup.gameObject.SetActive(false); };
            }
            for (int i = 0; i < 2; i++)
            {
                var hud = GameplayUi.Panel(root, i == 0 ? "Player HUD" : "Opponent HUD", 0, 0, 520, 128, new Color(.92f, .98f, .99f, .94f), shape);
                hud.anchorMin = hud.anchorMax = hud.pivot = new Vector2(i == 0 ? 0 : 1, 1);
                hud.anchoredPosition = new Vector2(i == 0 ? 40 : -40, -24);
                GameplayUi.Text(hud, "Fighter name", i == 0 ? "YOU" : root.name == "Training" ? "DUMMY" : "OPPONENT", 18, 10, 170, 32, font, 26);
                hpLabels[i] = GameplayUi.Text(hud, "HP number", "HP 100 / 100", 285, 10, 210, 32, font, 21);
                GameplayUi.Panel(hud, "HP track", 40, 50, BarWidth, 20, new Color(0, 0, 0, .15f));
                health[i] = GameplayUi.Panel(hud, "HP fill", 40, 50, BarWidth, 20, GameplayUi.HealthRed);
                GameplayUi.Text(hud, "ST caption", "ST", 10, 78, 30, 23, font, 17);
                GameplayUi.Panel(hud, "ST track", 40, 82, BarWidth, 11, new Color(0, 0, 0, .15f));
                stamina[i] = GameplayUi.Panel(hud, "ST fill", 40, 82, BarWidth, 11, GameplayUi.Yellow);
                stLabels[i] = GameplayUi.Text(hud, "ST number", "100", 447, 98, 40, 26, font, 18);
                recoveryLabels[i] = GameplayUi.Text(hud, "Recovery", "+12 ST/s", 40, 98, 350, 26, font, 17);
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
                PlaceControl(button, new Vector2(24 + 108 * i, 24), new Vector2(i == 2 ? 114 : 96, 74), false, ControlPlate);
            }
            guardButton = GameplayUi.Button(root, "Button GUARD", "D · GUARD", 0, 0, 132, 74, font, GuardPlate, shape);
            PlaceControl(guardButton, new Vector2(-24, 24), new Vector2(132, 74), true, GuardPlate);
            guardInput = guardButton.gameObject.AddComponent<GuardGestureControl>();
            guardPopup = GameplayUi.Panel(root, "Guard five directions", 0, 0, 330, 290, GameplayUi.Navy, shape);
            GameplayUi.Bottom(guardPopup, new Vector2(-24, 112), new Vector2(330, 290));
            Vector2[] guardPositions = { new Vector2(100, 105), new Vector2(110, 8), new Vector2(220, 105), new Vector2(110, 205), new Vector2(0, 105) };
            for (int i = 0; i < guardChoices.Length; i++)
            {
                guardChoices[i] = GameplayUi.Text(guardPopup, "Guard " + i, "", guardPositions[i].x, guardPositions[i].y, 110, 70, font, 17);
                guardChoices[i].color = Color.white;
            }
            guardPopup.gameObject.SetActive(false);
            guardText = GameplayUi.Text(root, "Actual guard state", "", 0, 0, 500, 35, font, 20);
            TopCenter(guardText.rectTransform, new Vector2(0, -150), new Vector2(500, 35));
            guardInput.Changed += (held, choice) =>
            {
                guardPopup.gameObject.SetActive(held);
                if (held)
                {
                    guardPopup.SetAsLastSibling();
                    if (popup != null) popup.gameObject.SetActive(false);
                }
                for (int i = 0; i < guardChoices.Length; i++)
                    guardChoices[i].color = held && (int)choice == i ? GameplayUi.Yellow : Color.white;
                guard(held, choice);
            };

            popup = GameplayUi.Panel(root, "Skill Direction Selector", 0, 0, 330, 290, GameplayUi.Navy, shape);
            GameplayUi.Bottom(popup, new Vector2(-24, 112), new Vector2(330, 290));
            popupTitle = GameplayUi.Text(popup, "Selected button", "A", 125, 100, 80, 70, font, 35); popupTitle.color = Color.white;
            Vector2[] positions = { new Vector2(55, 250), new Vector2(95, 8), new Vector2(215, 105), new Vector2(95, 180), new Vector2(0, 105) };
            for (int i = 1; i < 5; i++)
            {
                choices[i] = GameplayUi.Text(popup, "Direction " + i, "", positions[i].x, positions[i].y, 115, 70, font, 18);
                choices[i].color = Color.white;
            }
            choices[0] = GameplayUi.Text(popup, "Tap instruction", "Release to select", 55, 250, 220, 30, font, 16);
            choices[0].color = Color.white;
            popup.gameObject.SetActive(false);
            knockoutPanel = GameplayUi.Rect(root, "KO overlay", 0, 0, 900, 210);
            knockoutPanel.anchorMin = knockoutPanel.anchorMax = knockoutPanel.pivot = new Vector2(.5f, .5f);
            knockoutPanel.anchoredPosition = new Vector2(0, 20);
            knockoutText = GameplayUi.Text(knockoutPanel, "KO", "", 0, 0, 900, 210, font, 110);
            knockoutText.color = GameplayUi.Yellow;
            knockoutPanel.gameObject.SetActive(false);
            Refresh();
        }

        public void BindTrainingDraft(Action playDraft, Sprite backSprite)
        {
            var template = OfflineGameController.Find(transform, "Button EDIT MOVE");
            draftButton = template.GetComponent<UnityEngine.UI.Button>();
            draftButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            draftButton.onClick.AddListener(() => playDraft());
            PlaceControl(draftButton, new Vector2(-112, 24), new Vector2(224, 74), false, new Color(.66f, .95f, .92f));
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

        public void SetTrainingDraft(string moveName)
        {
            if (draftButton == null) return;
            bool testing = !string.IsNullOrEmpty(moveName);
            draftButton.gameObject.SetActive(testing);
            if (testing) draftLabel.text = "U · TEST DRAFT\n" + moveName;
            if (trainingExitIcon != null)
                trainingExitIcon.sprite = testing && trainingBackSprite != null ? trainingBackSprite : trainingHomeSprite;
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
            if (!right)
            {
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
            }
            button.GetComponent<UnityEngine.UI.Image>().color = plate;
            var caption = button.GetComponentInChildren<TextMeshProUGUI>();
            caption.color = plate == GuardPlate ? GameplayUi.Navy : Color.white;
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = new Vector2(8, 5);
            caption.rectTransform.offsetMax = new Vector2(-8, -5);
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 16;
            caption.fontSizeMax = 25;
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
        private void Preview(int button, SkillGesture selected)
        {
            if (guardPopup.gameObject.activeSelf) return;
            popup.gameObject.SetActive(true); popup.SetAsLastSibling();
            popupTitle.text = ((char)('A' + button)).ToString();
            for (int i = 1; i < 5; i++)
            {
                choices[i].text = ((SkillGesture)i).ToString().ToUpperInvariant() + "\n" + names(button, (SkillGesture)i);
                choices[i].color = (int)selected == i ? GameplayUi.Yellow : Color.white;
            }
        }
        public void Refresh()
        {
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].GetComponentInChildren<TextMeshProUGUI>().text = (char)('A' + i) + " · " + names(i, SkillGesture.Tap);
            for (int i = 0; i < guardChoices.Length; i++)
                guardChoices[i].text = (i == 0 ? "D / CENTER" : ((SkillGesture)i).ToString().ToUpperInvariant()) + "\n" + guardNames((SkillGesture)i);
        }
        public void SetState(PrototypeFighter player, PrototypeFighter opponent, float speed, string ko, float time, bool canFight)
        {
            for (int i = 0; i < 2; i++)
            {
                var fighter = i == 0 ? player : opponent;
                health[i].sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(fighter.Health / 100f), 20);
                stamina[i].sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(fighter.Stamina / GuardRules.MaxStamina), 11);
                hpLabels[i].text = "HP " + fighter.Health + " / 100";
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
            guardText.gameObject.SetActive(string.IsNullOrEmpty(ko));
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].interactable = canFight;
                buttons[i].GetComponent<SkillGestureControl>().enabled = canFight;
            }
            guardButton.interactable = canFight; guardInput.enabled = canFight;
            if (draftButton != null) draftButton.interactable = canFight;
            if (!canFight) guardPopup.gameObject.SetActive(false);
        }
        public void Release()
        {
            foreach (var input in GetComponentsInChildren<SkillGestureControl>(true)) input.Cancel();
            if (guardInput != null) guardInput.Release();
            if (guardPopup != null) guardPopup.gameObject.SetActive(false);
            if (popup != null) popup.gameObject.SetActive(false);
        }
    }
}
