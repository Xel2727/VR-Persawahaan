using UnityEngine;
using UnityEngine.XR;

namespace LatarBelakang
{
    /// <summary>
    /// Naik/turun traktor. Saat naik, kontrol jalan dimatikan dan player
    /// menempel di titik operator di belakang handlebar.
    /// Tombol: X/Square (atau Y/Triangle, atau E di keyboard).
    /// </summary>
    [DisallowMultipleComponent]
    public class TractorRideSystem : MonoBehaviour
    {
        [Header("Referensi")]
        public TractorController tractor;
        public PlayerInputReader input;
        public Transform playerRoot;
        public Transform rideAnchor;
        public Transform cameraOffset;
        public Transform cameraTransform;
        public CangkulViewmodel cangkul;

        [Header("Interaksi")]
        public float interactDistance = 4.5f;
        public float rideEyeHeight = 2.4f;
        public float ridePitch = 8f;
        public float rideFieldOfView = 60f;
        public float exitSideOffset = 3.2f;
        public float exitGroundOffset = 0.1f;

        public bool IsRiding { get; private set; }

        CharacterController _playerController;
        VRPlayerLocomotion _vrLocomotion;
        DesktopPlayerFallback _desktopLocomotion;

        Vector3 _savedCameraOffset;
        Vector3 _savedCameraLocalPos;
        Quaternion _savedCameraLocalRot;
        float _savedFieldOfView;
        bool _savedFov;

        void Awake()
        {
            if (tractor == null) tractor = GetComponent<TractorController>();

            if (playerRoot == null)
            {
                var player = GameObject.Find("Player_VR");
                if (player != null) playerRoot = player.transform;
            }

            if (playerRoot != null)
            {
                _playerController = playerRoot.GetComponent<CharacterController>();
                _vrLocomotion = playerRoot.GetComponent<VRPlayerLocomotion>();
                _desktopLocomotion = playerRoot.GetComponent<DesktopPlayerFallback>();

                if (input == null) input = playerRoot.GetComponent<PlayerInputReader>();
                if (cameraTransform == null)
                {
                    var cam = playerRoot.GetComponentInChildren<Camera>(true);
                    if (cam != null) cameraTransform = cam.transform;
                }
                if (cameraOffset == null && cameraTransform != null)
                    cameraOffset = cameraTransform.parent;
                if (cangkul == null)
                    cangkul = playerRoot.GetComponentInChildren<CangkulViewmodel>(true);
            }
        }

        void Update()
        {
            if (input == null || tractor == null || input.inputBlocked) return;

            if (!IsRiding)
            {
                if (playerRoot == null) return;
                if (DistanceXZ(playerRoot.position, transform.position) > interactDistance) return;
                if (input.InteractPressed) Enter();
            }
            else
            {
                if (input.InteractPressed) Exit();
            }
        }

        void LateUpdate()
        {
            if (!IsRiding || playerRoot == null) return;

            Vector3 anchor = rideAnchor != null ? rideAnchor.position : transform.position;
            playerRoot.position = anchor;
            playerRoot.rotation = tractor.transform.rotation;
        }

        public void Enter()
        {
            if (IsRiding || tractor == null || playerRoot == null) return;

            if (cameraOffset != null) _savedCameraOffset = cameraOffset.localPosition;
            if (cameraTransform != null)
            {
                _savedCameraLocalPos = cameraTransform.localPosition;
                _savedCameraLocalRot = cameraTransform.localRotation;

                var cam = cameraTransform.GetComponent<Camera>();
                if (cam != null)
                {
                    _savedFieldOfView = cam.fieldOfView;
                    _savedFov = true;
                }
            }

            if (_playerController != null) _playerController.enabled = false;
            if (_vrLocomotion != null) _vrLocomotion.enabled = false;
            if (_desktopLocomotion != null) _desktopLocomotion.enabled = false;

            IsRiding = true;
            tractor.SetRidden(true);

            Vector3 anchor = rideAnchor != null ? rideAnchor.position : transform.position;
            playerRoot.position = anchor;
            playerRoot.rotation = tractor.transform.rotation;

            if (cameraOffset != null)
            {
                cameraOffset.localPosition = new Vector3(
                    _savedCameraOffset.x,
                    rideEyeHeight - 1.65f,
                    _savedCameraOffset.z);
            }

            bool hasHmd = InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;
            if (!hasHmd && cameraTransform != null)
            {
                cameraTransform.localRotation = Quaternion.Euler(ridePitch, 0f, 0f);

                var cam = cameraTransform.GetComponent<Camera>();
                if (cam != null) cam.fieldOfView = rideFieldOfView;
            }

            if (cangkul != null) cangkul.SetVisible(false);
        }

        public void Exit()
        {
            if (!IsRiding) return;

            IsRiding = false;
            if (tractor != null) tractor.SetRidden(false);

            if (playerRoot != null)
            {
                Vector3 side = tractor != null ? tractor.transform.right : Vector3.right;
                Vector3 position = (tractor != null ? tractor.transform.position : playerRoot.position)
                                   + side * exitSideOffset
                                   + Vector3.up * 2f;

                RaycastHit hit;
                if (Physics.Raycast(position + Vector3.up * 50f, Vector3.down, out hit, 150f,
                        ~0, QueryTriggerInteraction.Ignore))
                {
                    position = hit.point + Vector3.up * exitGroundOffset;
                }

                playerRoot.position = position;
                if (tractor != null)
                    playerRoot.rotation = Quaternion.Euler(0f, tractor.transform.eulerAngles.y, 0f);
            }

            if (cameraOffset != null) cameraOffset.localPosition = _savedCameraOffset;
            if (cameraTransform != null)
            {
                cameraTransform.localPosition = _savedCameraLocalPos;
                cameraTransform.localRotation = _savedCameraLocalRot;
                if (_savedFov)
                {
                    var cam = cameraTransform.GetComponent<Camera>();
                    if (cam != null) cam.fieldOfView = _savedFieldOfView;
                }
            }

            if (_playerController != null) _playerController.enabled = true;
            if (_vrLocomotion != null) _vrLocomotion.enabled = true;
            if (_desktopLocomotion != null) _desktopLocomotion.enabled = true;
            if (cangkul != null) cangkul.SetVisible(true);

            if (_desktopLocomotion != null && !Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        static float DistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
