using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Head look berbasis gyro HP untuk VR Box/Cardboard.
    /// Cardboard tetap menangani stereo, sedangkan komponen ini memutar kamera
    /// sesuai gerakan kepala. Saat aktif, VRHeadTracker XR dimatikan agar
    /// rotasi tidak ditimpa pose kosong dan SmoothLook dimatikan karena
    /// arah pandang sudah mengikuti kepala.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    [DisallowMultipleComponent]
    public class GyroLook : MonoBehaviour
    {
        [Header("Mode")]
        [Tooltip("Paksa pakai gyro walaupun head tracking XR tersedia.")]
        public bool forceGyro = true;

        [Tooltip("Izinkan gyro aktif saat di Editor (biasanya tidak perlu).")]
        public bool allowInEditor = false;

        [Tooltip("Matikan VRHeadTracker agar tidak menimpa rotasi kamera.")]
        public bool disableXrHeadTracker = true;

        [Tooltip("Matikan putaran badan dengan stick kanan saat gyro aktif.")]
        public bool disableSmoothLook = true;

        [Tooltip("Gerak player mengikuti arah kepala saat gyro aktif.")]
        public bool moveRelativeToHead = true;

        [Header("Kalibrasi")]
        [Tooltip("Koreksi jika arah pandang miring, mis. Y=90 atau Z=180.")]
        public Vector3 calibrationEuler = Vector3.zero;

        [Tooltip("Recenter otomatis pada frame pertama.")]
        public bool recenterOnStart = true;

        [Tooltip("Kehalusan rotasi. 0 = langsung, 0.05 = sedikit halus.")]
        [Range(0f, 0.2f)] public float smoothing = 0.03f;

        public bool IsActive { get; private set; }
        public bool IsSupported { get; private set; }

        float _referenceYaw;
        bool _hasReference;
        VRPlayerLocomotion _locomotion;

        void Start()
        {
            IsSupported = SystemInfo.supportsGyroscope;
            if (!IsSupported)
            {
                Debug.LogWarning("[GyroLook] HP tidak mendukung gyroscope; memakai head tracking XR/desktop.");
                enabled = false;
                return;
            }

            if (!Application.isMobilePlatform && !allowInEditor)
            {
                Debug.Log("[GyroLook] Mode gyro hanya aktif di HP.");
                enabled = false;
                return;
            }

            Input.gyro.enabled = true;
            Input.compensateSensors = true;
            IsActive = true;

            if (disableXrHeadTracker)
            {
                var xrHead = GetComponent<VRHeadTracker>();
                if (xrHead != null) xrHead.enabled = false;
            }

            if (disableSmoothLook)
            {
                var look = FindObjectOfType<SmoothLookController>();
                if (look != null)
                {
                    look.ResetYaw();
                    look.enabled = false;
                }
            }

            _locomotion = FindObjectOfType<VRPlayerLocomotion>();
            if (_locomotion != null && moveRelativeToHead)
                _locomotion.useHeadDirection = true;

            if (recenterOnStart) Recenter();

            Debug.Log(string.Format(
                "[GyroLook] Aktif. Gyro={0}, smoothing={1}, kamera={2}.",
                IsSupported, smoothing, name));
        }

        void Update()
        {
            if (!IsActive) return;

            if (!Input.gyro.enabled)
                Input.gyro.enabled = true;

            Quaternion raw = Quaternion.Euler(90f, 0f, 0f)
                             * Input.gyro.attitude
                             * Quaternion.Euler(0f, 0f, 180f);

            raw = Quaternion.Euler(calibrationEuler) * raw;

            if (!_hasReference)
            {
                _referenceYaw = raw.eulerAngles.y;
                _hasReference = true;
            }

            Quaternion yawReference = Quaternion.Euler(0f, _referenceYaw, 0f);
            Quaternion target = Quaternion.Inverse(yawReference) * raw;

            if (smoothing > 0.0001f)
            {
                float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime / smoothing);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, target, blend);
            }
            else
            {
                transform.localRotation = target;
            }
        }

        /// <summary>Jadikan arah pandang saat ini sebagai arah depan.</summary>
        public void Recenter()
        {
            if (!IsActive) return;

            Quaternion raw = Quaternion.Euler(90f, 0f, 0f)
                             * Input.gyro.attitude
                             * Quaternion.Euler(0f, 0f, 180f);
            raw = Quaternion.Euler(calibrationEuler) * raw;
            _referenceYaw = raw.eulerAngles.y;
            _hasReference = true;
        }
    }
}
