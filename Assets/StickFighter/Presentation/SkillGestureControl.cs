using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StickFighter
{
    public sealed class SkillGestureControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IInitializePotentialDragHandler, ICancelHandler
    {
        private int? pointer;
        private Vector2 origin, delta;
        private float pressedAt;
        private bool opened;
        public event Action<SkillGesture> Selected;
        public event Action<SkillGesture> Preview;
        public event Action Closed;
        public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }
        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue) return;
            pointer = data.pointerId; delta = Vector2.zero; opened = false; pressedAt = Time.unscaledTime;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out origin);
        }
        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out var local);
            delta = local - origin; ShowPreview();
        }
        private void Update()
        {
            if (pointer.HasValue && !opened && Time.unscaledTime - pressedAt >= GestureClassifier.HoldSeconds) ShowPreview();
        }
        private void ShowPreview()
        {
            if (Time.unscaledTime - pressedAt < GestureClassifier.HoldSeconds) return;
            opened = true;
            if (GestureClassifier.Resolve(delta.x, delta.y, Time.unscaledTime - pressedAt, out var result)) Preview?.Invoke(result);
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out var local);
            delta = local - origin;
            bool valid = GestureClassifier.Resolve(delta.x, delta.y, Time.unscaledTime - pressedAt, out var result);
            pointer = null; Closed?.Invoke();
            if (valid) Selected?.Invoke(result);
        }
        public void Cancel() { pointer = null; delta = Vector2.zero; opened = false; Closed?.Invoke(); }
        public void OnCancel(BaseEventData data) { Cancel(); }
        private void OnDisable() { Cancel(); }
        private void OnApplicationFocus(bool value) { if (!value) Cancel(); }
    }
}
