using UnityEngine;
using UnityEngine.XR;

namespace LatarBelakang
{
    /// <summary>
    /// Lokomosi VR: smooth move (stick kiri) + snap turn (stick kanan) + gravitasi + lompat.
    /// Sumber input lewat <see cref="PlayerInputReader"/>, jadi tetap jalan dengan:
    /// - controller XR (OpenXR),
    /// - gamepad Bluetooth (Android/Cardboard),
    /// - keyboard saat uji di Editor.
    /// Tanpa paket XR Interaction Toolkit, jadi tidak menambah beban di Built-in RP.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public class VRPlayerLocomotion : MonoBehaviour
    {
        [Header("Referensi")]
        [Tooltip("Transform kamera/headset. Kalau kosong pakai Camera.main.")]
        public Transform head;

        [Header("Gerak")]
        public float walkSpeed = 4.8f;
        public float sprintSpeed = 8.4f;
        public float gravity = -24f;
        public float snapTurnAngle = 30f;

        [Tooltip("Saat gyro aktif, gerak maju mengikuti arah kepala.")]
        public bool useHeadDirection = false;

        [Tooltip("Balik kalau kontrol terasa terbalik.")]
        public bool invertTurn = false;

        [Header("Lompat")]
        [Tooltip("Tinggi lompatan (m). Tombol: A (primaryButton) controller kanan.")]
        public float jumpHeight = 1.8f;
        [Tooltip("Masa tenggang masih dianggap menyentuh tanah setelah lepas (detik).")]
        public float coyoteTime = 0.08f;

        [Header("Guncangan Kamera")]
        public bool enableRunShake = true;
        [Tooltip("Amplitudo guncangan saat sprint (meter). VR dibuat sangat halus.")]
        public float runShakePosition = 0.014f;
        public float runShakeFrequency = 10f;
        public float runShakeBlend = 6f;

        CharacterController _cc;
        PlayerInputReader _input;
        float _verticalVelocity;
        float _coyoteTimer;
        bool _jumpQueued;
        bool _xrActive;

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
            _xrActive = InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;

            _cameraOffset = head != null ? head.parent : null;
            if (_cameraOffset != null) _cameraBaseLocalPos = _cameraOffset.localPosition;
        }

        void Update()
        {
            // Kalau runtime XR baru aktif setelah Start (mis. Cardboard), cek ulang.
            if (!_xrActive)
            {
                _xrActive = InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;
                if (!_xrActive) return;

                // Jangan biarkan DesktopPlayerFallback ikut menggerakkan player.
                var desktop = GetComponent<DesktopPlayerFallback>();
                if (desktop != null) desktop.enabled = false;
            }

            if (_input == null || _input.inputBlocked) return;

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

            Vector2 stick = _input.Move;
            bool sprint = _input.Sprint;

            // Saat gyro aktif, gerak mengikuti arah kepala.
            // Tanpa gyro, gerak mengikuti badan (CameraOffset) agar kepala bebas melihat.
            Transform moveBase = useHeadDirection && head != null
                ? head
                : (_cameraOffset != null
                    ? _cameraOffset
                    : (head != null ? head : transform));

            Vector3 forward = Vector3.ProjectOnPlane(moveBase.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f) forward = transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            Vector3 wish = forward * stick.y + right * stick.x;
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            float speed = sprint ? sprintSpeed : walkSpeed;
            Vector3 motion = wish * speed;
            motion.y = _verticalVelocity;

            _cc.Move(motion * Time.deltaTime);

            bool running = enableRunShake && _xrActive && _cc.isGrounded
                           && sprint && wish.sqrMagnitude > 0.01f;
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

        void OnDisable()
        {
            if (_cameraOffset != null)
                _cameraOffset.localPosition = _cameraBaseLocalPos;
        }

        /// <summary>Minta lompat dari luar Update (mis. tombol UI / event eksternal).</summary>
        public void Jump()
        {
            if (_xrActive) _jumpQueued = true;
        }
    }
}
