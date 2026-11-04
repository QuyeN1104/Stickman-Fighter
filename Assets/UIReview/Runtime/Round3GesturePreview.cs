using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StickFighter.UIReview
{
    // Isolated presentation prototype. It never sends fighter or gameplay commands.
    public sealed class Round3GesturePreview : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IInitializePotentialDragHandler, ICancelHandler
    {
        [SerializeField] private string slot = "A";
        [SerializeField] private bool holdOnly;
        [SerializeField] private float holdSeconds = 0.18f;
        [SerializeField] private float deadZone = 32f;
        private int? pointer;
        private Vector2 origin, delta;
        private float pressedAt;
        public event Action<string, string> Selected;
        public event Action<bool> Held;
        public event Action<string> Hovered;

        public void Configure(string label, bool guard = false) { slot = label; holdOnly = guard; }
        public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }
        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue) return;
            pointer = data.pointerId;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                data.position, data.pressEventCamera, out origin);
            delta = Vector2.zero;
            pressedAt = Time.unscaledTime;
            if (holdOnly) Held?.Invoke(true);
        }
        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId || holdOnly) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                data.position, data.pressEventCamera, out var local);
            delta = local - origin;
            Hovered?.Invoke(slot + " / " + Choice());
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            bool ready = Time.unscaledTime - pressedAt >= holdSeconds;
            string choice = Choice();
            pointer = null;
            if (holdOnly) { Held?.Invoke(false); return; }
            if (delta.magnitude > deadZone && !ready) { Hovered?.Invoke("Hold before dragging"); return; }
            Selected?.Invoke(slot, choice);
        }
        private string Choice()
        {
            if (delta.magnitude <= deadZone || Time.unscaledTime - pressedAt < holdSeconds) return "Tap";
            return Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? delta.x > 0 ? "Right" : "Left"
                : delta.y > 0 ? "Up" : "Down";
        }
        public void OnCancel(BaseEventData data) { Cancel(); }
        private void OnDisable() { Cancel(); }
        private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
        private void Cancel()
        {
            bool wasHeld = pointer.HasValue && holdOnly;
            pointer = null;
            delta = Vector2.zero;
            if (wasHeld) Held?.Invoke(false);
        }
    }
}
