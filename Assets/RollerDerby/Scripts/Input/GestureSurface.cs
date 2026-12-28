using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RollerDerby
{
    public class GestureSurface : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float minimumSwipePixels = 58f;
        private Action<Vector2> callback;
        private Vector2 startPosition;
        private bool tracking;

        public void Configure(Action<Vector2> onGesture, float minPixels = 58f)
        {
            callback = onGesture;
            minimumSwipePixels = minPixels;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            startPosition = eventData.position;
            tracking = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!tracking) return;
            tracking = false;
            Vector2 delta = eventData.position - startPosition;
            if (delta.magnitude < minimumSwipePixels) return;
            Vector2 normalized = delta.normalized;
            if (Mathf.Abs(normalized.x) > Mathf.Abs(normalized.y) * 1.15f)
                callback?.Invoke(normalized.x >= 0f ? Vector2.right : Vector2.left);
            else
                callback?.Invoke(normalized.y >= 0f ? Vector2.up : Vector2.down);
        }

        private void OnDisable() { tracking = false; }
    }
}
