using UnityEngine;
using UnityEngine.EventSystems;

namespace NexusEternal.Player
{
    /// <summary>
    /// Üçüncü şahıs takip kamerası. Ekranın sağ yarısında (UI dışında) parmak kaydırmak
    /// kamerayı döndürür; editörde sağ fare tuşu veya Q/E.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        private const float Distance = 8f;
        private const float Height = 1.6f;
        private const float MinPitch = 12f;
        private const float MaxPitch = 55f;
        private const float TouchSensitivity = 0.18f;

        private Transform _target;
        private Camera _cam;
        private float _yaw;
        private float _pitch = 26f;
        private float _currentDistance = Distance;
        private int _dragFinger = -1;
        private Vector3 _lastMouse;

        public Camera Camera => _cam;

        public static CameraRig Create(Transform target)
        {
            var go = new GameObject("MainCamera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Fog;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 140f;
            cam.fieldOfView = 55f;
            go.AddComponent<AudioListener>();
            var rig = go.AddComponent<CameraRig>();
            rig._cam = cam;
            rig._target = target;
            rig._yaw = target.eulerAngles.y;
            rig.Snap();
            return rig;
        }

        private void Snap()
        {
            if (_target == null) return;
            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            var focus = _target.position + Vector3.up * Height;
            transform.SetPositionAndRotation(focus - rot * Vector3.forward * Distance, rot);
        }

        private void Update()
        {
            HandleTouchDrag();
            HandleEditorInput();
        }

        private void HandleTouchDrag()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && _dragFinger < 0 && t.position.x > Screen.width * 0.45f)
                {
                    bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
                    if (!overUi) _dragFinger = t.fingerId;
                }
                if (t.fingerId != _dragFinger) continue;
                if (t.phase == TouchPhase.Moved)
                {
                    float scale = 1080f / Mathf.Max(1f, Screen.height); // farklı ekran yoğunluklarında aynı his
                    _yaw += t.deltaPosition.x * TouchSensitivity * scale;
                    _pitch = Mathf.Clamp(_pitch - t.deltaPosition.y * TouchSensitivity * 0.6f * scale, MinPitch, MaxPitch);
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    _dragFinger = -1;
                }
            }
        }

        private void HandleEditorInput()
        {
            if (Input.touchCount > 0) return;
            if (Input.GetKey(KeyCode.Q)) _yaw -= 120f * Time.deltaTime;
            if (Input.GetKey(KeyCode.E)) _yaw += 120f * Time.deltaTime;
            if (Input.GetMouseButtonDown(1)) _lastMouse = Input.mousePosition;
            if (Input.GetMouseButton(1))
            {
                var d = Input.mousePosition - _lastMouse;
                _lastMouse = Input.mousePosition;
                _yaw += d.x * 0.25f;
                _pitch = Mathf.Clamp(_pitch - d.y * 0.15f, MinPitch, MaxPitch);
            }
        }

        private void LateUpdate()
        {
            if (_target == null) return;
            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            var focus = _target.position + Vector3.up * Height;
            var dir = -(rot * Vector3.forward);

            // Arazi/gemi kamerayı kapatıyorsa yaklaş.
            float wanted = Distance;
            if (Physics.SphereCast(focus, 0.3f, dir, out var hit, Distance, ~0, QueryTriggerInteraction.Ignore))
                wanted = Mathf.Max(1.5f, hit.distance - 0.2f);
            _currentDistance = wanted < _currentDistance ? wanted : Mathf.Lerp(_currentDistance, wanted, 4f * Time.deltaTime);

            var desired = focus + dir * _currentDistance;
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-14f * Time.deltaTime)), rot);
        }
    }
}
