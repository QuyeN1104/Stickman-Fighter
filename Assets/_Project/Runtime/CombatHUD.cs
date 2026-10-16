using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace StickCombat
{
    public sealed class CombatHUD : MonoBehaviour
    {
        public CombatLab lab;
        private CombatInput input;
        private RectTransform safe;
        private GameObject modal;
        private TMP_Text playerText, dummyText, contactText, metrics, modalInfo;
        private UnityEngine.UI.Image playerHp, playerStamina, dummyHp, dummyStamina;
        private CombatTouchControl[] controls;
        private float smoothedDelta = 1f / 60;
        private bool debug;
        private void Start()
        {
            input = gameObject.AddComponent<CombatInput>();
            input.lab = lab;
            var canvasObject = new GameObject("Combat HUD", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            safe = Rect("Safe Area", canvasObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Color cyan = new Color(0.25f, 0.85f, 0.9f);
            Color orange = new Color(1, 0.53f, 0.29f);
            playerText = Label(safe, "PLAYER", new Vector2(0, 1), new Vector2(210, -35), new Vector2(370, 35), 21, TextAlignmentOptions.Left);
            dummyText = Label(safe, "DUMMY", new Vector2(1, 1), new Vector2(-210, -35), new Vector2(370, 35), 21, TextAlignmentOptions.Right);
            playerHp = Bar(new Vector2(0, 1), new Vector2(210, -70), cyan);
            playerStamina = Bar(new Vector2(0, 1), new Vector2(210, -91), new Color(0.74f, 0.85f, 0.45f));
            dummyHp = Bar(new Vector2(1, 1), new Vector2(-210, -70), orange);
            dummyStamina = Bar(new Vector2(1, 1), new Vector2(-210, -91), new Color(0.74f, 0.85f, 0.45f));
            Label(safe, "PHYSICS / COMBAT LAB", new Vector2(0.5f, 1), new Vector2(0, -31), new Vector2(380, 40), 23);
            Label(safe, "SEMI-PHYSICAL     /     LOCAL TEST", new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(380, 25), 12);
            contactText = Label(safe, "", new Vector2(0.5f, 1), new Vector2(0, -115), new Vector2(680, 36), 16);
            Button(safe, "RESET  [R]", new Vector2(0.5f, 0), new Vector2(-76, 35), new Vector2(140, 44), () => { CancelControls(); lab.ResetLab(); });
            Button(safe, "HELP / PAUSE", new Vector2(0.5f, 0), new Vector2(76, 35), new Vector2(140, 44), () => ShowPause(true));
            MakeTouch("MOVE", -1, new Vector2(0, 0), new Vector2(130, 125), new Vector2(150, 150));
            MakeTouch("JAB / UP", 0, new Vector2(1, 0), new Vector2(-115, 150), new Vector2(130, 105));
            MakeTouch("LOW KICK", 1, new Vector2(1, 0), new Vector2(-235, 75), new Vector2(120, 95));
            MakeTouch("GUARD", 2, new Vector2(1, 0), new Vector2(-250, 200), new Vector2(120, 95));
            controls = GetComponentsInChildren<CombatTouchControl>();
            Label(safe, "A/D MOVE  /  SPACE JUMP  /  S CROUCH     J JAB  /  K HEAVY  /  L KICK  /  I GUARD", new Vector2(0.5f, 0), new Vector2(0, 89), new Vector2(660, 45), 12);
            metrics = Label(safe, "", new Vector2(0.5f, 0), new Vector2(0, 145), new Vector2(650, 70), 13);
            modal = Rect("Pause", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var shade = modal.AddComponent<UnityEngine.UI.Image>(); shade.color = new Color(0.025f, 0.04f, 0.06f, 0.96f);
            Label(modal.transform, "COMBAT LAB", new Vector2(0.5f, 0.5f), new Vector2(0, 180), new Vector2(700, 60), 40);
            modalInfo = Label(modal.transform, "", new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(800, 100), 18);
            Button(modal.transform, "PLAY / RESUME", new Vector2(0.5f, 0.5f), new Vector2(0, -5), new Vector2(280, 52), () => ShowPause(false));
            Button(modal.transform, "CHANGE DUMMY + RESET", new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(280, 48), () => { lab.dummyMode = (DummyMode)(((int)lab.dummyMode + 1) % 4); lab.ResetLab(); ShowPause(true); });
            Button(modal.transform, "TOGGLE CAMERA SHAKE", new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(280, 48), () => lab.shakeEnabled = !lab.shakeEnabled);
            Button(modal.transform, "VOLUME / MUTE", new Vector2(0.5f, 0.5f), new Vector2(0, -190), new Vector2(280, 48), () => lab.volume = lab.volume > 0 ? 0 : 0.45f);
            ShowPause(true);
        }
        public void ShowPause(bool shown)
        {
            CancelControls();
            lab.SetPaused(shown);
            if (modal != null) modal.SetActive(shown);
        }
        private void CancelControls()
        {
            if (controls != null) foreach (var control in controls) control.CancelPointer();
            if (input != null) input.ResetPointers();
        }
        private void Update()
        {
            if (playerText == null) return;
            Rect area = Screen.safeArea;
            safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            if (modal.activeSelf != lab.Paused) { CancelControls(); modal.SetActive(lab.Paused); }
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) debug = !debug;
            smoothedDelta = Mathf.Lerp(smoothedDelta, Time.unscaledDeltaTime, 0.04f);
            playerText.text = "PLAYER  " + lab.player.Health.ToString("0") + " HP / " + lab.player.Stamina.ToString("0") + " S";
            dummyText.text = lab.dummyMode.ToString().ToUpperInvariant() + "  " + lab.dummy.Health.ToString("0") + " HP / " + lab.dummy.Stamina.ToString("0") + " S";
            playerHp.fillAmount = lab.player.Health / 100; playerStamina.fillAmount = lab.player.Stamina / 100;
            dummyHp.fillAmount = lab.dummy.Health / 100; dummyStamina.fillAmount = lab.dummy.Stamina / 100;
            bool ko = lab.player.State == FighterState.KO || lab.dummy.State == FighterState.KO;
            contactText.text = ko ? "KO  /  PRESS RESET TO TRY AGAIN" : lab.LastContact;
            metrics.text = debug ? "PLAYER " + lab.player.State + " / " + (lab.player.Grounded ? "GROUNDED" : "AIRBORNE") + "   |   DUMMY " + lab.dummy.State + "\n" + (1 / Mathf.Max(0.001f, smoothedDelta)).ToString("0") + " FPS  |  " + lab.HitCount + " HITS / " + lab.BlockCount + " BLOCKS  |  EFFORT " + lab.player.TotalEffort.ToString("0.0") : lab.player.State + "  /  " + (lab.player.GuardActive ? "GUARD ON" : "GUARD OFF") + "     [F3 diagnostics]";
            modalInfo.text = "J: Jab   K: Heavy   L: Low kick   I: Guard toggle\nA/D: Move   Space: Jump   S: Crouch   R: Reset   Esc: Pause\nDummy: " + lab.dummyMode + "   |   Shake: " + (lab.shakeEnabled ? "ON" : "OFF") + "   |   Audio: " + (lab.volume > 0 ? "ON" : "OFF");
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = min; r.anchorMax = max; r.anchoredPosition = position; r.sizeDelta = size;
            return r;
        }
        private static TMP_Text Label(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var r = Rect(text.Length > 0 ? text : "Label", parent, anchor, anchor, position, size);
            var label = r.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset; label.text = text; label.fontSize = fontSize;
            label.color = new Color(0.9f, 0.93f, 0.93f); label.alignment = alignment; label.raycastTarget = false;
            return label;
        }
        private static void Button(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var r = Rect(text, parent, anchor, anchor, position, size);
            r.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.13f, 0.20f, 0.25f);
            var button = r.gameObject.AddComponent<UnityEngine.UI.Button>(); button.onClick.AddListener(action);
            Label(r, text, Vector2.one * 0.5f, Vector2.zero, size - Vector2.one * 8, 15);
        }
        private UnityEngine.UI.Image Bar(Vector2 anchor, Vector2 position, Color color)
        {
            var r = Rect("Resource Bar", safe, anchor, anchor, position, new Vector2(360, 14));
            r.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.16f, 0.22f, 0.25f);
            var fill = Rect("Fill", r, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<UnityEngine.UI.Image>();
            fill.sprite = lab.player.parts[1].visual.sprite;
            fill.color = color; fill.type = UnityEngine.UI.Image.Type.Filled; fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; fill.raycastTarget = false;
            return fill;
        }
        private void MakeTouch(string text, int button, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var r = Rect(text, safe, anchor, anchor, position, size);
            r.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.15f, 0.25f, 0.3f, 0.88f);
            var control = r.gameObject.AddComponent<CombatTouchControl>(); control.input = input; control.button = button;
            control.label = Label(r, text, Vector2.one * 0.5f, Vector2.zero, size - Vector2.one * 8, 16);
            if (button == -1)
            {
                control.knob = Rect("Knob", r, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(38, 38));
                var image = control.knob.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = new Color(0.35f, 0.8f, 0.85f, 0.75f); image.raycastTarget = false;
            }
        }
    }
}
