using UnityEngine;
using UnityEngine.XR;

namespace LatarBelakang
{
    /// <summary>
    /// Menempelkan pose headset (HMD) ke transform kamera.
    /// Hanya aktif kalau XR device terdeteksi, jadi aman dipakai di Editor tanpa headset.
    /// Dipakai oleh OpenXR dan Cardboard.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    [DisallowMultipleComponent]
    public class VRHeadTracker : MonoBehaviour
    {
        [Tooltip("Cardboard 3DOF tidak punya posisi kepala; biarkan false agar tinggi mata tetap benar.")]
        public bool applyPosition = false;
        public bool applyRotation = true;

        InputDevice _head;
        bool warned;

        void Start()
        {
            _head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        }

        void Update()
        {
            if (!_head.isValid)
            {
                _head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                if (!_head.isValid)
                {
                    if (!warned)
                    {
                        warned = true;
                        Debug.Log("[LatarBelakang] VRHeadTracker: HMD belum terdeteksi.");
                    }
                    return;
                }
            }

            if (applyPosition)
            {
                if (_head.TryGetFeatureValue(CommonUsages.centerEyePosition, out Vector3 centerPosition))
                    transform.localPosition = centerPosition;
                else if (_head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 devicePosition))
                    transform.localPosition = devicePosition;
            }

            if (applyRotation)
            {
                if (_head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out Quaternion centerRotation))
                    transform.localRotation = centerRotation;
                else if (_head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion deviceRotation))
                    transform.localRotation = deviceRotation;
            }
        }
    }
}
