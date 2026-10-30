using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StickFighter
{
    public sealed class HeldControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, ICancelHandler
    {
        private readonly HashSet<int> pointers = new HashSet<int>();
        public event Action<bool> Changed;
        public void OnPointerDown(PointerEventData data)
        {
            if (pointers.Add(data.pointerId)) Changed?.Invoke(true);
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (pointers.Remove(data.pointerId) && pointers.Count == 0) Changed?.Invoke(false);
        }
        public void Release()
        {
            pointers.Clear();
            Changed?.Invoke(false);
        }
        public void OnCancel(BaseEventData data) { Release(); }
        private void OnDisable() { Release(); }
    }
}
