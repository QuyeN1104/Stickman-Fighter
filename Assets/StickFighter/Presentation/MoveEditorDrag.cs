using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StickFighter
{
    public sealed class MoveEditorDrag : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        public Action<PointerEventData> Pressed;
        public Action<PointerEventData> Dragged;
        public Action Released;
        private int pointerId = int.MinValue;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (pointerId != int.MinValue) return;
            pointerId = eventData.pointerId;
            Pressed?.Invoke(eventData);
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
            Released?.Invoke();
        }
    }
}
