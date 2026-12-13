using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NexusEternal.UI
{
    /// <summary>Sol alt köşedeki sanal joystick. Dokunulan yere taşınan "dinamik" tip.</summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private RectTransform _area;
        private RectTransform _base;
        private RectTransform _knob;
        private Vector2 _homePos;
        private float _radius = 110f;
        private int _pointerId = int.MinValue;

        public Vector2 Value { get; private set; }

        public static VirtualJoystick Create(RectTransform parent)
        {
            // Dokunma alanı: ekranın sol alt bölgesinin büyük kısmı.
            var area = UIFactory.Rect("JoystickArea", parent, new Vector2(0f, 0f), new Vector2(0.4f, 0.6f), new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
            var areaImg = area.gameObject.AddComponent<Image>();
            areaImg.color = new Color(0f, 0f, 0f, 0f); // görünmez ama dokunmayı yakalar

            var b = UIFactory.Rect("Base", area, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(230f, 230f), new Vector2(260f, 260f));
            var bi = b.gameObject.AddComponent<Image>();
            bi.sprite = UIFactory.Circle;
            bi.color = new Color(0.1f, 0.2f, 0.4f, 0.45f);
            bi.raycastTarget = false;
            var o = b.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(Palette.NeonCyan.r, Palette.NeonCyan.g, Palette.NeonCyan.b, 0.5f);
            o.effectDistance = new Vector2(3f, -3f);

            var k = UIFactory.Rect("Knob", b, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 110f));
            var ki = k.gameObject.AddComponent<Image>();
            ki.sprite = UIFactory.Circle;
            ki.color = new Color(Palette.NeonCyan.r, Palette.NeonCyan.g, Palette.NeonCyan.b, 0.8f);
            ki.raycastTarget = false;

            var j = area.gameObject.AddComponent<VirtualJoystick>();
            j._area = area;
            j._base = b;
            j._knob = k;
            j._homePos = b.anchoredPosition;
            return j;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (_pointerId != int.MinValue) return;
            _pointerId = e.pointerId;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, e.position, e.pressEventCamera, out var local))
            {
                // Alanın sol-alt köşesi pivot: yerel nokta doğrudan anchoredPosition olur.
                _base.anchoredPosition = local + _area.rect.size * _area.pivot;
            }
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != _pointerId) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_base, e.position, e.pressEventCamera, out var local)) return;
            var v = Vector2.ClampMagnitude(local, _radius);
            _knob.anchoredPosition = v;
            var raw = v / _radius;
            Value = raw.magnitude < 0.12f ? Vector2.zero : raw;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != _pointerId) return;
            Release();
        }

        private void OnDisable() => Release();

        private void Release()
        {
            _pointerId = int.MinValue;
            Value = Vector2.zero;
            if (_knob != null) _knob.anchoredPosition = Vector2.zero;
            if (_base != null) _base.anchoredPosition = _homePos;
        }
    }
}
