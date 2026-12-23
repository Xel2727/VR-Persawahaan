using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LatarBelakang
{
    /// <summary>
    /// Overlay kecil untuk mendiagnosis input di HP/Editor:
    /// sumber input, nama gamepad, nilai stick, tombol, dan FPS.
    /// Tekan F1 atau R3 (klik stick kanan) untuk sembunyikan/tampilkan.
    /// </summary>
    [DisallowMultipleComponent]
    public class InputDebugHUD : MonoBehaviour
    {
        public bool visibleOnStart = true;
        [Tooltip("Sembunyikan otomatis setelah sekian detik (0 = jangan).")]
        public float autoHideAfter = 20f;
        public KeyCode toggleKey = KeyCode.F1;

        PlayerInputReader _input;
        bool _visible;
        float _fps;
        float _timer;
        float _visibleTimer;
        string _text = "Input: -";
        GUIStyle _style;
        readonly StringBuilder _builder = new StringBuilder(256);

        void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _visible = visibleOnStart;
        }

        void Update()
        {
            bool toggle = Input.GetKeyDown(toggleKey);
            if (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame)
                toggle = true;

            if (toggle)
            {
                _visible = !_visible;
                _visibleTimer = 0f;
            }

            if (_visible && autoHideAfter > 0f)
            {
                _visibleTimer += Time.unscaledDeltaTime;
                if (_visibleTimer >= autoHideAfter) _visible = false;
            }

            if (!_visible) return;

            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.1f);

            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f) return;
            _timer = 0.15f;

            if (_input == null)
            {
                _text = "PlayerInputReader tidak ditemukan";
                return;
            }

            _builder.Length = 0;
            _builder.Append("Sumber : ").Append(_input.SourceName)
                    .Append("  (").Append(_input.Source).Append(")\n");
            _builder.Append("Gamepad: ").Append(_input.HasGamepad ? "terhubung" : "tidak ada").Append('\n');
            _builder.Append("Move   : ").Append(_input.Move.ToString("F2")).Append('\n');
            _builder.Append("Turn   : ").Append(_input.Turn.ToString("F2")).Append('\n');
            _builder.Append("Jump   : ").Append(_input.JumpPressed ? "TEKAN" : (_input.JumpHeld ? "tahan" : "-")).Append('\n');
            _builder.Append("Sprint : ").Append(_input.Sprint ? "ya" : "-").Append('\n');
            _builder.Append("Recenter: ").Append(_input.RecenterHeld ? "ya" : "-").Append('\n');
            _builder.Append("Mouse  : ").Append(_input.HasMouse ? "ada" : "tidak").Append('\n');
            _builder.Append("FPS    : ").Append(_fps.ToString("F0")).Append('\n');
            _builder.Append("Screen : ").Append(Screen.width).Append('x').Append(Screen.height)
                    .Append("  ").Append(Application.platform);

            _text = _builder.ToString();
        }

        void OnGUI()
        {
            if (!_visible) return;

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Max(12, Screen.height / 48),
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = false
                };
                _style.normal.textColor = Color.white;
            }

            float width = Screen.width * 0.62f;
            float height = _style.fontSize * 10.5f;
            var rect = new Rect(12f, 12f, width, height);

            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, rect.height - 16f), _text, _style);
        }
    }
}
