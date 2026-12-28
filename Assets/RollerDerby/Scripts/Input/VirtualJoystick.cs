using UnityEngine;
using UnityEngine.EventSystems;
using System;

namespace RollerDerby
{
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform joystickArea;
        [SerializeField] private RectTransform knob;
        [SerializeField] private float radius = 78f;
        private Vector2 value;
        private Action<float> depthCallback;

        public Vector2 Value => value;

        public void Configure(RectTransform area, RectTransform knobTransform, float newRadius, Action<float> onDepthChanged)
        {
            joystickArea = area;
            knob = knobTransform;
            radius = newRadius;
            depthCallback = onDepthChanged;
        }

        public void OnPointerDown(PointerEventData eventData) { UpdateJoystick(eventData); }
        public void OnDrag(PointerEventData eventData) { UpdateJoystick(eventData); }

        public void OnPointerUp(PointerEventData eventData)
        {
            value = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            depthCallback?.Invoke(0f);
        }

        private void UpdateJoystick(PointerEventData eventData)
        {
            if (joystickArea == null || knob == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickArea, eventData.position,
                    eventData.pressEventCamera, out Vector2 local)) return;

            value = Vector2.ClampMagnitude(local / Mathf.Max(1f, radius), 1f);
            // This joystick only steers track depth (Y). X is controlled by accelerate/brake buttons.
            value.x = 0f;
            knob.anchoredPosition = new Vector2(0f, value.y * radius);
            depthCallback?.Invoke(value.y);
        }
    }
}
