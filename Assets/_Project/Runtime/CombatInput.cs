using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace StickCombat
{
    public sealed class CombatInput : MonoBehaviour
    {
        public CombatLab lab;
        public Vector2 stick;
        private bool upLatch;
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame) lab.SetPaused(!lab.Paused);
                if (keyboard.rKey.wasPressedThisFrame) lab.ResetLab();
            }
            if (lab.Paused || lab.player.State == FighterState.KO || lab.dummy.State == FighterState.KO) { lab.player.ClearInput(); return; }
            float x = stick.x;
            float y = stick.y;
            if (keyboard != null)
            {
                x += (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y = -1;
                if (keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame) lab.player.RequestJump();
                if (keyboard.jKey.wasPressedThisFrame) lab.player.RequestSkill(SkillKind.Jab);
                if (keyboard.kKey.wasPressedThisFrame) lab.player.RequestSkill(SkillKind.Heavy);
                if (keyboard.lKey.wasPressedThisFrame) lab.player.RequestSkill(SkillKind.LowKick);
                if (keyboard.iKey.wasPressedThisFrame) lab.player.RequestSkill(SkillKind.Guard);
            }
            lab.player.Move = Mathf.Clamp(x, -1, 1);
            lab.player.Crouch = y < -0.6f;
            if (y > 0.7f && !upLatch) { lab.player.RequestJump(); upLatch = true; }
            if (y < 0.3f) upLatch = false;
        }
        public void ResetPointers() { stick = Vector2.zero; upLatch = false; lab.player.ClearInput(); }
        private void OnApplicationFocus(bool focused) { if (!focused) ResetPointers(); }
    }

    public sealed class CombatTouchControl : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public CombatInput input;
        public int button; // -1 joystick; 0 jab/swipe-heavy; 1 kick; 2 guard.
        public RectTransform knob;
        public TMPro.TMP_Text label;
        private int pointer = int.MinValue;
        private Vector2 start;
        private Vector2 delta;
        private UnityEngine.UI.Image background;
        private Color normalColor;
        private void Awake() { background = GetComponent<UnityEngine.UI.Image>(); normalColor = background.color; }
        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue || input.lab.Paused) return;
            pointer = e.pointerId;
            background.color = Color.Lerp(normalColor, Color.white, 0.25f);
            start = e.position;
            UpdateDelta(e);
        }
        public void OnDrag(PointerEventData e) { if (e.pointerId == pointer) UpdateDelta(e); }
        private void UpdateDelta(PointerEventData e)
        {
            var canvas = GetComponentInParent<Canvas>();
            delta = (e.position - start) / canvas.scaleFactor;
            if (button == -1)
            {
                Vector2 raw = Vector2.ClampMagnitude(delta / 65, 1);
                input.stick = raw.magnitude < 0.15f ? Vector2.zero : raw.normalized * Mathf.InverseLerp(0.15f, 1, raw.magnitude);
                knob.anchoredPosition = raw * 50;
            }
            else if (button == 0 && label != null) label.text = CombatRules.Gesture(delta, 18) == 1 ? "HEAVY" : "JAB / UP";
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            UpdateDelta(e);
            if (!input.lab.Paused && button >= 0)
            {
                int gesture = CombatRules.Gesture(delta, 18);
                if (button == 0 && (gesture == 0 || gesture == 1)) input.lab.player.RequestSkill(gesture == 1 ? SkillKind.Heavy : SkillKind.Jab);
                else if (button == 1 && gesture == 0) input.lab.player.RequestSkill(SkillKind.LowKick);
                else if (button == 2 && gesture == 0) input.lab.player.RequestSkill(SkillKind.Guard);
            }
            CancelPointer();
        }
        public void CancelPointer()
        {
            pointer = int.MinValue;
            if (background != null) background.color = normalColor;
            if (button == -1) { input.stick = Vector2.zero; if (knob != null) knob.anchoredPosition = Vector2.zero; }
            if (button == 0 && label != null) label.text = "JAB / UP";
        }
        private void OnDisable() { CancelPointer(); }
        private void OnApplicationFocus(bool focus) { if (!focus) CancelPointer(); }
    }
}
