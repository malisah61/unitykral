using System.Collections;
using NexusEternal.World;
using UnityEngine;

namespace NexusEternal.Player
{
    /// <summary>Üçüncü şahıs hareket: kameraya göre yön, yerçekimi, atılma (dash).</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public const float DashSpeed = 17f;
        public const float DashDuration = 0.22f;
        public const float DashCooldown = 1.4f;
        private const float Gravity = -25f;
        private const float TurnSpeed = 720f;

        private CharacterController _cc;
        private Transform _cam;
        private float _vy;
        private float _dashUntil;
        private float _nextDash;
        private Vector3 _dashDir;
        private Transform _sword;
        private Coroutine _swing;

        public PlayerInput Input { get; } = new PlayerInput();
        public float MoveSpeed { get; set; } = 5.5f;
        public bool Frozen { get; set; }
        public bool IsDashing => Time.time < _dashUntil;
        public float DashCooldown01 => Mathf.Clamp01((_nextDash - Time.time) / DashCooldown);
        /// <summary>Otomatik mod veya hedefe yürüme için dünya yönü (joystick boşken kullanılır).</summary>
        public Vector3? AutoMoveDirection { get; set; }
        /// <summary>Bakılacak hedef (saldırı sırasında).</summary>
        public Vector3? FaceTarget { get; set; }

        public static PlayerController Create(Vector3 position)
        {
            var go = new GameObject("Player");
            go.transform.position = position;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.45f;
            var pc = go.AddComponent<PlayerController>();
            pc.BuildVisual();
            return pc;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
        }

        public void SetCamera(Transform cam) => _cam = cam;

        private void BuildVisual()
        {
            var t = transform;
            var armor = new Color(0.85f, 0.9f, 0.98f);
            var dark = new Color(0.15f, 0.18f, 0.3f);
            MaterialFactory.Part(PrimitiveType.Capsule, t, new Vector3(0f, 0.95f, 0f), new Vector3(0.75f, 0.62f, 0.6f), armor, 0.65f, 0.4f);
            MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.35f, 0f), new Vector3(0.55f, 0.5f, 0.4f), dark);
            MaterialFactory.Part(PrimitiveType.Sphere, t, new Vector3(0f, 1.65f, 0f), new Vector3(0.48f, 0.48f, 0.48f), armor, 0.7f, 0.3f);
            MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0f, 1.67f, 0.17f), new Vector3(0.36f, 0.14f, 0.2f), Palette.NeonCyan, 0.95f);
            MaterialFactory.Part(PrimitiveType.Cube, t, new Vector3(0f, 1.05f, -0.36f), new Vector3(0.5f, 0.6f, 0.25f), dark, 0.4f, 0.6f);
            MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(-0.14f, 1.1f, -0.5f), new Vector3(0.12f, 0.25f, 0.12f), Palette.NeonCyan, 0.9f);
            MaterialFactory.Part(PrimitiveType.Cylinder, t, new Vector3(0.14f, 1.1f, -0.5f), new Vector3(0.12f, 0.25f, 0.12f), Palette.NeonCyan, 0.9f);

            // Enerji kılıcı: sağ elde, saldırıda savrulur.
            var pivot = new GameObject("SwordPivot").transform;
            pivot.SetParent(t, false);
            pivot.localPosition = new Vector3(0.45f, 1.05f, 0.1f);
            MaterialFactory.Part(PrimitiveType.Cube, pivot, new Vector3(0f, 0f, 0.55f), new Vector3(0.07f, 0.07f, 1.1f), Palette.NeonCyan, 0.95f);
            MaterialFactory.Part(PrimitiveType.Cube, pivot, new Vector3(0f, 0f, -0.05f), new Vector3(0.12f, 0.12f, 0.22f), dark);
            pivot.localRotation = Quaternion.Euler(-35f, 25f, 0f);
            _sword = pivot;
        }

        public void PlaySwing()
        {
            if (_sword == null) return;
            if (_swing != null) StopCoroutine(_swing);
            _swing = StartCoroutine(Swing());
        }

        private IEnumerator Swing()
        {
            const float duration = 0.2f;
            var from = Quaternion.Euler(-35f, -70f, 0f);
            var to = Quaternion.Euler(10f, 80f, 0f);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                _sword.localRotation = Quaternion.Slerp(from, to, t / duration);
                yield return null;
            }
            _sword.localRotation = Quaternion.Euler(-35f, 25f, 0f);
            _swing = null;
        }

        public bool TryDash()
        {
            if (Frozen || Time.time < _nextDash) return false;
            Vector3 dir = WorldMoveDirection(Input.Move);
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            _dashDir = dir.normalized;
            _dashUntil = Time.time + DashDuration;
            _nextDash = Time.time + DashCooldown;
            return true;
        }

        public void Teleport(Vector3 pos)
        {
            _cc.enabled = false;
            transform.position = pos;
            _vy = 0f;
            _cc.enabled = true;
        }

        private Vector3 WorldMoveDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector3.zero;
            float yaw = _cam != null ? _cam.eulerAngles.y : 0f;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            return rot * new Vector3(input.x, 0f, input.y);
        }

        private void Update()
        {
            Input.PollKeyboard();
            if (Input.DashRequested)
            {
                Input.DashRequested = false;
                TryDash();
            }

            float dt = Time.deltaTime;
            Vector3 move = Vector3.zero;
            if (!Frozen)
            {
                Vector2 stick = Input.Move;
                if (stick.sqrMagnitude > 0.0001f) move = WorldMoveDirection(stick) * MoveSpeed;
                else if (AutoMoveDirection.HasValue) move = AutoMoveDirection.Value.normalized * MoveSpeed * 0.9f;
                if (IsDashing) move = _dashDir * DashSpeed;
            }

            _vy = _cc.isGrounded && _vy < 0f ? -2f : _vy + Gravity * dt;
            _cc.Move(new Vector3(move.x, _vy, move.z) * dt);

            // Yön: hedef varsa ona, yoksa hareket yönüne dön.
            Vector3 look = Vector3.zero;
            if (FaceTarget.HasValue) look = FaceTarget.Value - transform.position;
            else if (move.sqrMagnitude > 0.01f) look = move;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f)
            {
                var target = Quaternion.LookRotation(look);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, TurnSpeed * dt);
            }

            // Güvenlik: arazi parçası geç yüklenir de düşerse zemine geri koy.
            float ground = WorldGen.HeightAt(transform.position.x, transform.position.z);
            if (transform.position.y < ground - 3f) Teleport(new Vector3(transform.position.x, ground + 1f, transform.position.z));
        }
    }
}
