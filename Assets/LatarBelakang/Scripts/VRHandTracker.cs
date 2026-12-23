using UnityEngine;
using UnityEngine.XR;

namespace LatarBelakang
{
    /// <summary>Menempelkan pose controller VR (kiri/kanan) ke transform.</summary>
    [DisallowMultipleComponent]
    public class VRHandTracker : MonoBehaviour
    {
        public XRNode node = XRNode.LeftHand;
        public bool applyPosition = true;
        public bool applyRotation = true;

        InputDevice _device;

        void Start()
        {
            _device = InputDevices.GetDeviceAtXRNode(node);
            if (!_device.isValid)
            {
                // tanpa controller (mis. Cardboard), objek tangan disembunyikan
                gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (!_device.isValid) return;

            if (applyPosition && _device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position))
                transform.localPosition = position;

            if (applyRotation && _device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
                transform.localRotation = rotation;
        }
    }
}
