using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StickFighter
{
    public sealed class GuardGestureControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IInitializePotentialDragHandler, ICancelHandler
    {
        private int? pointer;
        private readonly GuardDragState drag = new GuardDragState();
        public event Action<bool, SkillGesture> Changed;
        public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }
        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out var local)
                || !drag.Begin(local.x, local.y)) return;
            pointer = data.pointerId;
            Changed?.Invoke(true, SkillGesture.Tap);
        }
        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out var local)
                && drag.Move(local.x, local.y, out var choice)) Changed?.Invoke(true, choice);
        }
        public void OnPointerUp(PointerEventData data) { if (pointer == data.pointerId) Release(); }
        public void Release()
        {
            if (!pointer.HasValue) return;
            var selected = drag.Selected;
            pointer = null; drag.End();
            Changed?.Invoke(false, selected);
        }
        public void OnCancel(BaseEventData data) { Release(); }
        private void OnDisable() { Release(); }
        private void OnApplicationFocus(bool value) { if (!value) Release(); }
    }
}
