// 화면 조작: 누르고 떼기, 조이스틱
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Haedamho
{
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action down, up;
        bool held;
        public void OnPointerDown(PointerEventData e) { held = true; if (down != null) down(); }
        public void OnPointerUp(PointerEventData e) { Let(); }
        void OnDisable() { Let(); }
        void Let() { if (!held) return; held = false; if (up != null) up(); }
    }

    public class Stick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float value;
        const float Range = 36f;
        public void OnPointerDown(PointerEventData e) { OnDrag(e); }
        public void OnDrag(PointerEventData e)
        {
            Vector2 p; var r = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out p)) return;
            p = Vector2.ClampMagnitude(p - r.rect.center, Range); knob.anchoredPosition = p;
            value = Mathf.Abs(p.x) < Range * .18f ? 0 : p.x / Range;
        }
        public void OnPointerUp(PointerEventData e) { Zero(); }
        void OnDisable() { Zero(); }
        void Zero() { value = 0; if (knob != null) knob.anchoredPosition = Vector2.zero; }
    }
}
