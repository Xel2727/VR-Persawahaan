using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

namespace LatarBelakang
{
    /// <summary>
    /// Satu pintu input untuk player.
    /// Prioritas: controller XR (kalau ada dan gamepad sedang diam) -> gamepad -> keyboard.
    ///
    /// Mapping gamepad (standar, bisa dipakai di Android):
    /// - Stick kiri  : gerak
    /// - Stick kanan : snap turn
    /// - A / Cross   : lompat
    /// - LB / LT / L3: sprint
    /// - Select/Start ditahan: recenter (dipakai Cardboard)
    ///
    /// Keyboard tetap jalan sebagai fallback saat uji di Editor.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public class PlayerInputReader : MonoBehaviour
    {
        public enum InputSource
        {
            None,
            XR,
            Gamepad,
            Keyboard
        }

        [Header("Gamepad")]
        [Tooltip("Batas mati stick kiri (0 = sensitif, 0.9 = kurang sensitif).")]
        [Range(0f, 0.9f)] public float moveDeadzone = 0.18f;

        [Tooltip("Batas stick kanan untuk memicu snap turn.")]
        [Range(0.1f, 1f)] public float turnThreshold = 0.7f;

        [Tooltip("Jeda minimum antar snap turn (detik).")]
        public float snapTurnCooldown = 0.25f;

        [Tooltip("Balik arah snap turn kalau terasa terbalik.")]
        public bool invertTurn = false;

        [Header("Keyboard (fallback PC)")]
        public bool useKeyboardFallback = true;

        [Header("Menu")]
        [Tooltip("Saat true, pemain tidak bergerak/interaksi. Navigasi menu tetap bisa membaca Move/Jump.")]
        public bool inputBlocked = false;

        // ---------------------------------------------------------------- state publik

        /// <summary>Input gerak (-1..1), sudah dinormalisasi dan diberi deadzone.</summary>
        public Vector2 Move { get; private set; }

        /// <summary>Nilai mentah stick kanan X (-1..1).</summary>
        public float Turn { get; private set; }

        /// <summary>True hanya pada frame tombol lompat mulai ditekan.</summary>
        public bool JumpPressed { get; private set; }

        /// <summary>True selama tombol lompat ditahan.</summary>
        public bool JumpHeld { get; private set; }

        public bool Sprint { get; private set; }

        /// <summary>Select/Start ditahan (dipakai untuk recenter Cardboard).</summary>
        public bool RecenterHeld { get; private set; }

        /// <summary>Tombol interaksi/naik-turun traktor (X/Square, Y/Triangle, atau E).</summary>
        public bool InteractPressed { get; private set; }

        /// <summary>Delta mouse frame ini (pixel), dipakai DesktopPlayerFallback.</summary>
        public Vector2 LookDelta { get; private set; }

        public bool HasMouse => Mouse.current != null;
        public bool HasGamepad => Gamepad.current != null;

        public InputSource Source { get; private set; } = InputSource.None;
        public string SourceName { get; private set; } = "None";

        // ---------------------------------------------------------------- internal

        bool _prevJumpHeld;
        bool _prevXRInteract;
        bool _snapPulse;
        int _snapDirection;
        float _turnCooldown;

        void Update()
        {
            JumpPressed = false;
            _snapPulse = false;
            RecenterHeld = false;
            InteractPressed = false;

            LookDelta = HasMouse ? Mouse.current.delta.ReadValue() : Vector2.zero;

            var xrLeft = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var xrRight = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool xrHandsAvailable = HasXRStick(xrLeft) || HasXRStick(xrRight);
            bool gamepadActive = IsGamepadActive();

            // Gamepad yang sedang dipakai menang atas controller XR yang diam.
            // Ini membuat Cardboard (tanpa controller) tetap bisa dikendalikan gamepad.
            if (xrHandsAvailable && !gamepadActive)
            {
                ReadXR(xrLeft, xrRight);
            }
            else if (Gamepad.current != null)
            {
                ReadGamepad(Gamepad.current);
            }
            else if (xrHandsAvailable)
            {
                ReadXR(xrLeft, xrRight);
            }
            else if (useKeyboardFallback)
            {
                ReadKeyboard();
            }
            else
            {
                Move = Vector2.zero;
                Turn = 0f;
                JumpHeld = false;
                Sprint = false;
                Source = InputSource.None;
                SourceName = "None";
            }

            JumpPressed = JumpHeld && !_prevJumpHeld;
            _prevJumpHeld = JumpHeld;

            ReadInteract(xrRight);
            UpdateSnapTurn();
        }

        /// <summary>
        /// Ambil satu snap turn (kalau ada). Dipanggil oleh locomotion yang sedang aktif.
        /// Mengembalikan arah -1 (kiri) / +1 (kanan).
        /// </summary>
        public bool ConsumeSnapTurn(out int direction)
        {
            direction = _snapDirection;
            if (!_snapPulse) return false;

            _snapPulse = false;
            return true;
        }

        /// <summary>
        /// Dipanggil menu saat gameplay dimulai lagi, supaya tombol yang dipakai
        /// untuk menekan "MULAI" tidak ikut memicu lompat/interaksi.
        /// </summary>
        public void ClearGameplayEdges()
        {
            Move = Vector2.zero;
            Turn = 0f;
            JumpPressed = false;
            JumpHeld = false;
            Sprint = false;
            RecenterHeld = false;
            InteractPressed = false;
            LookDelta = Vector2.zero;
            _snapPulse = false;
            _prevJumpHeld = true;
            _prevXRInteract = true;
        }

        // ---------------------------------------------------------------- pembaca per sumber

        void ReadXR(UnityEngine.XR.InputDevice left, UnityEngine.XR.InputDevice right)
        {
            Vector2 move = ReadXRStick(left);
            Vector2 turnStick = ReadXRStick(right);

            Move = ApplyDeadzone(move);
            Turn = turnStick.x;
            JumpHeld = ReadXRButton(right, XRCommonUsages.primaryButton);
            Sprint = ReadXRButton(left, XRCommonUsages.gripButton)
                     || ReadXRButton(left, XRCommonUsages.triggerButton);
            RecenterHeld = ReadXRButton(right, XRCommonUsages.menuButton)
                           || ReadXRButton(left, XRCommonUsages.menuButton);

            Source = InputSource.XR;
            SourceName = "XR Controller";
        }

        void ReadGamepad(Gamepad pad)
        {
            Move = ApplyDeadzone(pad.leftStick.ReadValue());
            Turn = pad.rightStick.ReadValue().x;

            JumpHeld = pad.buttonSouth.isPressed;

            // Sprint: LB, LT, atau klik stick kiri (L3).
            Sprint = pad.leftShoulder.isPressed
                     || pad.leftStickButton.isPressed
                     || pad.leftTrigger.ReadValue() > 0.25f;

            RecenterHeld = pad.selectButton.isPressed || pad.startButton.isPressed;

            Source = InputSource.Gamepad;
            SourceName = string.IsNullOrEmpty(pad.displayName) ? "Gamepad" : pad.displayName;
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null)
            {
                Move = Vector2.zero;
                Turn = 0f;
                JumpHeld = false;
                Sprint = false;
                Source = InputSource.None;
                SourceName = "Keyboard (tidak ada)";
                return;
            }

            float h = 0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;

            float v = 0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;

            Move = Vector2.ClampMagnitude(new Vector2(h, v), 1f);
            Turn = 0f;

            JumpHeld = kb.spaceKey.isPressed;
            Sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            RecenterHeld = kb.rKey.isPressed;

            Source = InputSource.Keyboard;
            SourceName = "Keyboard";
        }

        // ---------------------------------------------------------------- util

        void ReadInteract(UnityEngine.XR.InputDevice xrRight)
        {
            bool pressed = false;

            var pad = Gamepad.current;
            if (pad != null)
                pressed |= pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame;

            var kb = Keyboard.current;
            if (kb != null)
                pressed |= kb.eKey.wasPressedThisFrame;

            bool xrHeld = ReadXRButton(xrRight, XRCommonUsages.secondaryButton);
            if (xrHeld && !_prevXRInteract) pressed = true;
            _prevXRInteract = xrHeld;

            InteractPressed = pressed;
        }

        void UpdateSnapTurn()
        {            if (_turnCooldown > 0f)
                _turnCooldown -= Time.unscaledDeltaTime;

            if (_turnCooldown > 0f) return;

            float value = invertTurn ? -Turn : Turn;
            if (Mathf.Abs(value) < turnThreshold) return;

            _snapDirection = value > 0f ? 1 : -1;
            _snapPulse = true;
            _turnCooldown = snapTurnCooldown;
        }

        Vector2 ApplyDeadzone(Vector2 value)
        {
            float magnitude = value.magnitude;
            if (magnitude <= moveDeadzone) return Vector2.zero;

            float scale = Mathf.InverseLerp(moveDeadzone, 1f, magnitude);
            return value.normalized * scale;
        }

        static bool IsGamepadActive()
        {
            var pad = Gamepad.current;
            if (pad == null) return false;

            return pad.leftStick.ReadValue().sqrMagnitude > 0.04f
                   || Mathf.Abs(pad.rightStick.ReadValue().x) > 0.3f
                   || pad.buttonSouth.isPressed
                   || pad.leftShoulder.isPressed
                   || pad.leftTrigger.ReadValue() > 0.25f;
        }

        static Vector2 ReadXRStick(UnityEngine.XR.InputDevice device)
        {
            if (device.isValid && device.TryGetFeatureValue(XRCommonUsages.primary2DAxis, out Vector2 value))
                return value;
            return Vector2.zero;
        }

        static bool HasXRStick(UnityEngine.XR.InputDevice device)
        {
            return device.isValid && device.TryGetFeatureValue(XRCommonUsages.primary2DAxis, out Vector2 _);
        }

        static bool ReadXRButton(UnityEngine.XR.InputDevice device, UnityEngine.XR.InputFeatureUsage<bool> usage)
        {
            return device.isValid && device.TryGetFeatureValue(usage, out bool pressed) && pressed;
        }
    }
}
