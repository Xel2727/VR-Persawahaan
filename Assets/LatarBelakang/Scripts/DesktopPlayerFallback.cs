using UnityEngine;
using UnityEngine.XR;

namespace LatarBelakang
{
    /// <summary>
    /// Kontrol first-person untuk mode tanpa headset (PC / HP Android sebelum Cardboard aktif).
    /// Sumber input diambil dari <see cref="PlayerInputReader"/>:
    /// gamepad Bluetooth, atau keyboard + mouse saat uji di Editor.
    /// Otomatis nonaktif kalau HMD terdeteksi.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public class DesktopPlayerFallback : MonoBehaviour
    {
        [Header("Referensi")]
        [Tooltip("Transform kamera/mata. Kalau kosong pakai Camera.main.")]
        public Transform head;

        public float eyeHeight = 3.3f;
        public float walkSpeed = 8f;
        public float runSpeed = 15f;

        [Header("Mouse Look (PC)")]
        public bool allowMouseLook = true;
        [Tooltip("Sensitivitas mouse. 2.2 kira-kira sama dengan setting lama.")]
        public float mouseSensitivity = 2.2f;
        public float pitchLimit = 85f;

        [Header("Snap Turn (gamepad)")]
        public float snapTurnAngle = 30f;
        [Tooltip("Balik kalau arah putar terasa terbalik.")]
        public bool invertTurn = false;

        [Header("Lompat")]
        [Tooltip("Tinggi lompatan (m).")]
        public float jumpHeight = 1.8f;
        [Tooltip("Masa tenggang masih dianggap menyentuh tanah setelah lepas (detik).")]
        public float coyoteTime = 0.08f;
        public float gravity = -24f;

        [Header("Guncangan Kamera")]
        public bool enableRunShake = true;
        [Tooltip("Amplitudo guncangan saat lari (meter).")]
        public float runShakePosition = 0.035f;
        public float runShakeFrequency = 11f;
        public float runShakeBlend = 8f;

        CharacterController _cc;
        PlayerInputReader _input;
        float _pitch;
        float _verticalVelocity;
        float _coyoteTimer;
        bool _jumpQueued;
        bool _active;

        Transform _cameraOffset;
        Vector3 _cameraBaseLocalPos;
        float _shakeWeight;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputReader>();
            if (_input == null) _input = gameObject.AddComponent<PlayerInputReader>();

            if (head == null && Camera.main != null) head = Camera.main.transform;
        }

        void Start()
        {
            var hmd = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            _active = !hmd.isValid;

            if (_active && head != null)
            {
                // CameraOffset bisa punya tinggi sendiri (dipakai mode VR), jadi hitung selisihnya
                float rigOffset = head.parent != null ? head.parent.localPosition.y : 0f;
                head.localPosition = new Vector3(0f, eyeHeight - rigOffset, 0f);
                head.localRotation = Quaternion.identity;

                _cameraOffset = head.parent;
                if (_cameraOffset != null) _cameraBaseLocalPos = _cameraOffset.localPosition;
            }

            // Di HP tidak ada mouse: jangan kunci cursor.
            bool lockCursor = _active && !Application.isMobilePlatform && _input != null && _input.HasMouse;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }

        void Update()
        {
            if (!_active || _input == null || _input.inputBlocked) return;

            // Mouse look hanya untuk PC. Di Android, arah badan diatur snap turn gamepad.
            if (allowMouseLook && !Application.isMobilePlatform && _input.HasMouse)
            {
                Vector2 look = _input.LookDelta * (0.1f * mouseSensitivity);
                transform.Rotate(0f, look.x, 0f, Space.World);

                _pitch = Mathf.Clamp(_pitch - look.y, -pitchLimit, pitchLimit);
                if (head != null) head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            // Arah gerak mengikuti pandangan kamera, bukan sumbu rig.
            Vector3 forward = head != null
                ? Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized
                : transform.forward;
            if (forward.sqrMagnitude < 0.01f) forward = transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            Vector2 move = _input.Move;
            Vector3 wish = forward * move.y + right * move.x;
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            // vertikal: gravitasi + lompat
            if (_cc.isGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }

            if (_coyoteTimer > 0f && (_input.JumpPressed || _jumpQueued))
            {
                _jumpQueued = false;
                _verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
                _coyoteTimer = 0f;
            }

            _verticalVelocity += gravity * Time.deltaTime;

            float speed = _input.Sprint ? runSpeed : walkSpeed;
            Vector3 motion = wish * speed;
            motion.y = _verticalVelocity;
            _cc.Move(motion * Time.deltaTime);

            bool running = enableRunShake && _active && _cc.isGrounded
                           && _input.Sprint && wish.sqrMagnitude > 0.01f;
            UpdateRunShake(running, Time.deltaTime);
        }

        void UpdateRunShake(bool running, float dt)
        {
            if (_cameraOffset == null) return;

            float target = running ? 1f : 0f;
            _shakeWeight = Mathf.MoveTowards(_shakeWeight, target, Mathf.Max(0.01f, runShakeBlend) * dt);

            float t = Time.time * Mathf.Max(0.01f, runShakeFrequency);
            float x = (Mathf.PerlinNoise(t, 0.37f) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(0.73f, t) - 0.5f) * 2f;

            Vector3 offset = new Vector3(x, y, 0f) * (runShakePosition * _shakeWeight);
            _cameraOffset.localPosition = _cameraBaseLocalPos + offset;
        }

        /// <summary>Minta lompat dari luar Update (mis. tombol UI / event eksternal).</summary>
        public void Jump()
        {
            if (_active) _jumpQueued = true;
        }

        void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_cameraOffset != null)
                _cameraOffset.localPosition = _cameraBaseLocalPos;
        }
    }
}
