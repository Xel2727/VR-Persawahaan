using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Stick kanan untuk melihat sekitar dengan yaw halus (tanpa snap 30°).
    /// Memutar CameraOffset, jadi tetap bekerja saat jalan kaki maupun naik traktor.
    /// Pitch tetap dari head tracking (VR) atau mouse (PC).
    /// </summary>
    [DisallowMultipleComponent]
    public class SmoothLookController : MonoBehaviour
    {
        public PlayerInputReader input;

        [Tooltip("Pivot yang diputar. Kosong = parent dari Camera.main (CameraOffset).")]
        public Transform viewPivot;

        [Header("Putaran")]
        [Tooltip("Kecepatan putar maksimum (derajat/detik).")]
        public float turnSpeed = 95f;

        [Tooltip("Waktu respons smoothing. Makin besar makin halus/lambat.")]
        [Range(0.01f, 0.5f)] public float smoothTime = 0.09f;

        [Tooltip("Batas mati stick kanan.")]
        [Range(0f, 0.5f)] public float deadzone = 0.12f;

        public bool invert = false;

        float _yawOffset;
        float _yawVelocity;
        Quaternion _baseRotation = Quaternion.identity;

        void Awake()
        {
            if (input == null) input = GetComponent<PlayerInputReader>();

            if (viewPivot == null)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    viewPivot = cam.transform.parent;
                    if (viewPivot == null) viewPivot = cam.transform;
                }
            }

            if (viewPivot != null)
                _baseRotation = viewPivot.localRotation;
        }

        void Update()
        {
            if (viewPivot == null || input == null || input.inputBlocked) return;

            float axis = input.Turn;
            if (Mathf.Abs(axis) < deadzone) axis = 0f;
            if (invert) axis = -axis;

            float target = axis * turnSpeed;
            float blend = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, smoothTime));
            _yawVelocity = Mathf.Lerp(_yawVelocity, target, blend);

            if (Mathf.Abs(_yawVelocity) < 0.01f && Mathf.Abs(target) < 0.01f)
                _yawVelocity = 0f;

            _yawOffset += _yawVelocity * Time.deltaTime;
            _yawOffset = Mathf.Repeat(_yawOffset + 180f, 360f) - 180f;

            viewPivot.localRotation = _baseRotation * Quaternion.Euler(0f, _yawOffset, 0f);
        }

        public void ResetYaw()
        {
            _yawOffset = 0f;
            _yawVelocity = 0f;
            if (viewPivot != null)
                viewPivot.localRotation = _baseRotation;
        }

        public float YawOffset
        {
            get { return _yawOffset; }
        }
    }
}
