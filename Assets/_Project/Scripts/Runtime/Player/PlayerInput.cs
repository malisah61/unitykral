using NexusEternal.UI;
using UnityEngine;

namespace NexusEternal.Player
{
    /// <summary>
    /// Dokunmatik kontroller + klavye (editörde test için) tek noktada toplanır.
    /// Klavye: WASD hareket, Space saldır/topla, Shift atıl, F ye, T otomatik mod.
    /// </summary>
    public sealed class PlayerInput
    {
        public VirtualJoystick Joystick;
        public HoldButton ActionButton;

        public bool DashRequested;
        public bool EatRequested;
        public bool AutoToggleRequested;

        public Vector2 Move
        {
            get
            {
                Vector2 v = Joystick != null ? Joystick.Value : Vector2.zero;
                if (v.sqrMagnitude > 0.0001f) return v;
                float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                        - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                        - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            }
        }

        public bool ActionHeld => (ActionButton != null && ActionButton.Held) || Input.GetKey(KeyCode.Space);

        /// <summary>Kare başında tek seferlik istekleri klavyeden de toplar.</summary>
        public void PollKeyboard()
        {
            if (Input.GetKeyDown(KeyCode.LeftShift)) DashRequested = true;
            if (Input.GetKeyDown(KeyCode.F)) EatRequested = true;
            if (Input.GetKeyDown(KeyCode.T)) AutoToggleRequested = true;
        }
    }
}
