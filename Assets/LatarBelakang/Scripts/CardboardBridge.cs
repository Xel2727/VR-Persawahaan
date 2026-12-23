using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_ANDROID && !UNITY_EDITOR
using Google.XR.Cardboard;
#endif

namespace LatarBelakang
{
    /// <summary>
    /// Jembatan ke Google Cardboard XR Plugin (build Android).
    /// Mengurus:
    /// - layar tidak tidur + target 60 fps,
    /// - update parameter layar tiap frame,
    /// - scan QR lensa box (opsional),
    /// - recenter lewat tombol gamepad (Select ditahan) atau tombol viewer.
    ///
    /// Di Editor/PC semua panggilan native di-skip, jadi aman untuk uji desktop.
    /// </summary>
    [DisallowMultipleComponent]
    public class CardboardBridge : MonoBehaviour
    {
        [Header("Cardboard")]
        [Tooltip("Scan QR box saat pertama kali jalan (butuh izin kamera).")]
        public bool scanDeviceParamsOnStart = false;

        [Tooltip("Recenter otomatis setelah aplikasi mulai.")]
        public bool recenterOnStart = true;

        [Tooltip("Jeda sebelum recenter otomatis (detik).")]
        public float recenterDelay = 1f;

        [Tooltip("Lama menahan Select/Start untuk recenter (detik).")]
        public float recenterHoldTime = 0.8f;

        [Tooltip("Lama menahan Select+Start untuk scan QR (detik).")]
        public float scanHoldTime = 1.5f;

        [Header("Performa")]
        public int targetFrameRate = 60;
        public bool keepScreenAwake = true;
        [Tooltip("Jarak pandang kamera di HP (meter). 0 = biarkan setting kamera.")]
        public float mobileFarClip = 1200f;

        /// <summary>True pada frame tombol trigger viewer Cardboard ditekan (Android).</summary>
        public bool TriggerPressedThisFrame { get; private set; }

        bool _ready;
        float _recenterTimer;
        float _scanTimer;
        bool _recenterLatch;
        bool _scanLatch;

        void Start()
        {
            if (keepScreenAwake) Screen.sleepTimeout = SleepTimeout.NeverSleep;

#if UNITY_ANDROID && !UNITY_EDITOR
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 2;

            Screen.orientation = ScreenOrientation.LandscapeLeft;
            try
            {
                Screen.brightness = 1f;
                _ready = true;

                if (mobileFarClip > 0f && Camera.main != null)
                    Camera.main.farClipPlane = mobileFarClip;

                if (scanDeviceParamsOnStart && !Api.HasDeviceParams())
                    Api.ScanDeviceParams();
            }
            catch (Exception e)
            {
                _ready = false;
                Debug.LogWarning("[LatarBelakang] Cardboard tidak bisa diinisialisasi: " + e.Message);
            }
#endif

            if (recenterOnStart) StartCoroutine(AutoRecenter());
        }

        IEnumerator AutoRecenter()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, recenterDelay));
            Recenter();
        }

        void Update()
        {
            TriggerPressedThisFrame = false;

#if UNITY_ANDROID && !UNITY_EDITOR
            if (_ready)
            {
                try
                {
                    // Tombol viewer Cardboard.
                    TriggerPressedThisFrame = Api.IsTriggerHeldPressed;
                    if (Api.IsGearButtonPressed) Api.ScanDeviceParams();
                    if (Api.IsCloseButtonPressed) Application.Quit();
                    if (Api.IsTriggerHeldPressed) Api.Recenter();
                    if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();

                    Api.UpdateScreenParams();
                }
                catch (Exception e)
                {
                    _ready = false;
                    Debug.LogWarning("[LatarBelakang] Cardboard berhenti: " + e.Message);
                }
            }
#endif

            ReadGamepadShortcuts();
        }

        void ReadGamepadShortcuts()
        {
            var pad = Gamepad.current;
            bool select = pad != null && pad.selectButton.isPressed;
            bool start = pad != null && pad.startButton.isPressed;

            // Select ditahan -> recenter.
            if (select && !start)
            {
                if (!_recenterLatch)
                {
                    _recenterTimer += Time.unscaledDeltaTime;
                    if (_recenterTimer >= recenterHoldTime)
                    {
                        _recenterTimer = 0f;
                        _recenterLatch = true;
                        Recenter();
                    }
                }
            }
            else
            {
                _recenterTimer = 0f;
                _recenterLatch = false;
            }

            // Select + Start ditahan -> scan QR lensa.
            if (select && start)
            {
                if (!_scanLatch)
                {
                    _scanTimer += Time.unscaledDeltaTime;
                    if (_scanTimer >= scanHoldTime)
                    {
                        _scanTimer = 0f;
                        _scanLatch = true;
                        ScanDeviceParams();
                    }
                }
            }
            else
            {
                _scanTimer = 0f;
                _scanLatch = false;
            }
        }

        public void Recenter()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!_ready) return;
            try { Api.Recenter(); }
            catch (Exception e) { Debug.LogWarning("[LatarBelakang] Recenter gagal: " + e.Message); }
#endif
            var gyro = Camera.main != null ? Camera.main.GetComponent<GyroLook>() : null;
            if (gyro != null) gyro.Recenter();

            Debug.Log("[LatarBelakang] Cardboard recenter.");
        }

        public void ScanDeviceParams()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!_ready) return;
            try { Api.ScanDeviceParams(); }
            catch (Exception e) { Debug.LogWarning("[LatarBelakang] Scan QR gagal: " + e.Message); }
#endif
            Debug.Log("[LatarBelakang] Cardboard scan QR diminta (tahan Select+Start).");
        }
    }
}
