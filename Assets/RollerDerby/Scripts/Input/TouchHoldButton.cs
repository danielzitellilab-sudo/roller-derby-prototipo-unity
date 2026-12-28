using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RollerDerby
{
    public class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Action<bool> callback;
        private bool isDown;

        public void Configure(Action<bool> onStateChanged)
        {
            callback = onStateChanged;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isDown) return;
            isDown = true;
            callback?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData eventData) { Release(); }
        public void OnPointerExit(PointerEventData eventData) { Release(); }

        private void OnDisable() { Release(); }

        private void Release()
        {
            if (!isDown) return;
            isDown = false;
            callback?.Invoke(false);
        }
    }
}
