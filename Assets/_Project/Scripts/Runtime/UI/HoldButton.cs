using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NexusEternal.UI
{
    /// <summary>Basılı tutulduğu sürece "Held" true olan buton (saldırı/toplama için).</summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Held { get; private set; }
        public event Action Pressed;

        public void OnPointerDown(PointerEventData e)
        {
            Held = true;
            Pressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData e) => Held = false;
        public void OnPointerExit(PointerEventData e) => Held = false;
        private void OnDisable() => Held = false;
    }
}
