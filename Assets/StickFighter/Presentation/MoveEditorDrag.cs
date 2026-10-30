using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace StickFighter
{
    public sealed class MoveEditorDrag : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        public Action<PointerEventData> Pressed;
        public Action<PointerEventData> Dragged;
        public Action Released;
        private static MoveEditorDrag activeDrag;
        private int pointerId = int.MinValue;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activeDrag != null && activeDrag.pointerId != eventData.pointerId)
            {
                activeDrag.End();
                return;
            }
            if (pointerId != int.MinValue) return;
            if (activeDrag != null) activeDrag.End();
            activeDrag = this;
            pointerId = eventData.pointerId;
            Pressed?.Invoke(eventData);
        }

        private void Update()
        {
            if (pointerId == int.MinValue || Touchscreen.current == null) return;
            int fingers = 0;
            foreach (var touch in Touchscreen.current.touches)
                if (touch.press.isPressed && ++fingers > 1) { End(); return; }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (pointerId == eventData.pointerId) Dragged?.Invoke(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (pointerId != eventData.pointerId) return;
            End();
        }

        public void OnCancel(BaseEventData eventData) { End(); }
        private void OnDisable() { End(); }
        private void End()
        {
            if (pointerId == int.MinValue) return;
            pointerId = int.MinValue;
            if (activeDrag == this) activeDrag = null;
            Released?.Invoke();
        }
    }
}
