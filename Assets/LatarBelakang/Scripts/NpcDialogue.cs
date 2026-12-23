using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LatarBelakang
{
    /// <summary>
    /// NPC petani yang bisa diajak bicara. Dialog dibaca dari TextAsset,
    /// ditampilkan lewat balon world-space, dan bisa diberi audio dub per halaman.
    /// </summary>
    [DisallowMultipleComponent]
    public class NpcDialogue : MonoBehaviour
    {
        [Header("Dialog")]
        public TextAsset dialogueFile;
        public string speakerName = "Pak Tani";
        public AudioClip[] voiceClips;
        [Tooltip("Majukan halaman otomatis setelah klip suara selesai.")]
        public bool autoAdvanceWithVoice = false;

        [Header("Interaksi")]
        public PlayerInputReader input;
        public TractorRideSystem rideSystem;
        public Transform player;
        public float interactDistance = 3.6f;
        public string promptText = "X / Square : Bicara";

        [Tooltip("Matikan sementara saat NPC tidak boleh diajak bicara (mis. quest berjalan).")]
        public bool interactionEnabled = true;

        /// <summary>Dipanggil sekali setiap dialog selesai (sebelum state lain direset).</summary>
        public System.Action onDialogueFinished;

        [Header("Tampilan")]
        public Sprite bubbleSprite;
        public Sprite outlineSprite;
        public Color promptColor = new Color(0.78f, 0.95f, 0.42f, 1f);

        public static int TalkingCount { get; private set; }
        public static bool AnyTalking { get { return TalkingCount > 0; } }

        readonly List<string> _pages = new List<string>();

        NpcSpeechBubble _bubble;
        TextMesh _prompt;
        TextMesh _promptShadow;
        Renderer _promptRenderer;
        Renderer _promptShadowRenderer;
        Animation _animation;
        AudioSource _voice;
        Transform _promptRoot;
        bool _talking;
        int _page;
        float _originalYaw;
        float _promptHeight;
        bool _voiceStarted;

        void Start()
        {
            ResolveReferences();
            LoadPages();

            // Jangan biarkan NPC berjalan pergi.
            foreach (var wander in GetComponentsInChildren<ActorWander>(true))
                wander.enabled = false;

            _animation = GetComponentInChildren<Animation>(true);
            PlayIdle();

            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0.35f;
            _voice.minDistance = 2f;
            _voice.maxDistance = 14f;

            BuildPrompt();
            BuildBubble();

            _originalYaw = transform.eulerAngles.y;
            if (_bubble != null) _bubble.Hide();
            SetPromptVisible(false);
        }

        void ResolveReferences()
        {
            if (input == null) input = FindObjectOfType<PlayerInputReader>();
            if (rideSystem == null) rideSystem = FindObjectOfType<TractorRideSystem>();
            if (player == null)
            {
                var playerGo = GameObject.Find("Player_VR");
                if (playerGo != null) player = playerGo.transform;
            }
        }

        public void SetDialogueFile(TextAsset file)
        {
            dialogueFile = file;
            LoadPages();
        }

        void LoadPages()
        {
            _pages.Clear();
            if (dialogueFile == null)
            {
                Debug.LogWarning("[LatarBelakang] File dialog NPC belum dipasang.");
                return;
            }

            string[] blocks = dialogueFile.text.Split(new[] { "---" }, System.StringSplitOptions.None);
            var builder = new StringBuilder();

            foreach (var block in blocks)
            {
                builder.Length = 0;
                string[] lines = block.Replace("\r", string.Empty).Split('\n');
                foreach (var line in lines)
                {
                    string trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed.StartsWith("#")) continue;
                    if (builder.Length > 0) builder.Append(' ');
                    builder.Append(trimmed);
                }

                string page = builder.ToString().Trim();
                if (page.Length > 0) _pages.Add(page);
            }

            if (_pages.Count == 0)
                Debug.LogWarning("[LatarBelakang] Dialog NPC kosong: " + dialogueFile.name);
        }

        void BuildPrompt()
        {
            _promptRoot = new GameObject("InteractPrompt").transform;

            float top = Mathf.Clamp(GetVisualTop(), 2.2f, 4.5f);
            _promptHeight = top + 0.15f;
            _promptRoot.position = transform.position + Vector3.up * _promptHeight;

            _promptShadow = CreatePromptText("PromptShadow", new Color(0f, 0f, 0f, 0.65f));
            _promptShadow.transform.localPosition = new Vector3(0.012f, -0.012f, 0.01f);

            _prompt = CreatePromptText("Prompt", promptColor);
            _prompt.text = promptText;

            _promptRenderer = _prompt.GetComponent<Renderer>();
            _promptShadowRenderer = _promptShadow.GetComponent<Renderer>();
            if (_promptRenderer != null) _promptRenderer.sortingOrder = 12;
            if (_promptShadowRenderer != null) _promptShadowRenderer.sortingOrder = 11;
        }

        TextMesh CreatePromptText(string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_promptRoot, false);
            var text = go.AddComponent<TextMesh>();
            text.text = promptText;
            text.fontSize = 56;
            text.characterSize = 0.024f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            return text;
        }

        void BuildBubble()
        {
            float top = Mathf.Clamp(GetVisualTop(), 2.2f, 4.5f);
            _bubble = NpcSpeechBubble.Create(transform, bubbleSprite, outlineSprite);
            _bubble.SetAnchorHeight(top + 0.45f);
        }

        float GetVisualTop()
        {
            var renderers = GetComponentsInChildren<Renderer>(true);
            float maxY = transform.position.y + 2f;
            foreach (var r in renderers)
            {
                if (r == null || !r.enabled) continue;
                if (r.GetComponent<TextMesh>() != null) continue;
                maxY = Mathf.Max(maxY, r.bounds.max.y);
            }
            return Mathf.Max(1.8f, maxY - transform.position.y);
        }

        void PlayIdle()
        {
            if (_animation == null) return;

            _animation.playAutomatically = false;
            string idle = FindAnimationState(_animation, "Idle");
            if (!string.IsNullOrEmpty(idle))
                _animation.CrossFade(idle, 0.2f);
        }

        static string FindAnimationState(Animation anim, string key)
        {
            foreach (AnimationState state in anim)
            {
                if (state.name == key
                    || state.name.EndsWith("|" + key)
                    || state.name.EndsWith("_" + key)
                    || state.name.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return state.name;
            }
            return null;
        }

        void Update()
        {
            if (input == null) return;

            if (_talking)
            {
                UpdateTalking();
                return;
            }

            if (!interactionEnabled)
            {
                SetPromptVisible(false);
                return;
            }

            // Menu utama atau sistem lain sedang mengunci input.
            if (input.inputBlocked)
            {
                SetPromptVisible(false);
                return;
            }

            if (rideSystem != null && rideSystem.IsRiding)
            {
                SetPromptVisible(false);
                return;
            }

            if (player == null)
            {
                SetPromptVisible(false);
                return;
            }

            float dx = player.position.x - transform.position.x;
            float dz = player.position.z - transform.position.z;
            bool close = dx * dx + dz * dz <= interactDistance * interactDistance;

            SetPromptVisible(close);
            if (close && input.InteractPressed)
                BeginDialogue();
        }

        void UpdateTalking()
        {
            FacePlayer();

            if (input.InteractPressed)
            {
                NextPage();
                return;
            }

            if (BackPressed())
            {
                EndDialogue();
                return;
            }

            if (autoAdvanceWithVoice && _voice != null && _voiceStarted && !_voice.isPlaying)
            {
                _voiceStarted = false;
                NextPage();
            }
        }

        void BeginDialogue()
        {
            if (_pages.Count == 0) return;

            _talking = true;
            TalkingCount++;
            _page = 0;
            _originalYaw = transform.eulerAngles.y;

            if (input != null) input.inputBlocked = true;
            if (BacksoundController.Instance != null)
                BacksoundController.Instance.SetDucked(true);
            SetPromptVisible(false);
            ShowCurrentPage();
        }

        void NextPage()
        {
            if (_page < _pages.Count - 1)
            {
                _page++;
                ShowCurrentPage();
            }
            else
            {
                EndDialogue();
            }
        }

        void ShowCurrentPage()
        {
            if (_bubble == null) return;
            _bubble.Show(speakerName, _pages[_page], _page, _pages.Count);
            PlayVoice(_page);
        }

        void PlayVoice(int index)
        {
            _voiceStarted = false;
            if (_voice == null || voiceClips == null || index >= voiceClips.Length) return;

            var clip = voiceClips[index];
            if (clip == null) return;

            _voice.clip = clip;
            _voice.Play();
            _voiceStarted = true;
        }

        void EndDialogue()
        {
            if (!_talking) return;

            _talking = false;
            TalkingCount = Mathf.Max(0, TalkingCount - 1);

            if (_bubble != null) _bubble.Hide();
            if (_voice != null) _voice.Stop();
            _voiceStarted = false;
            if (BacksoundController.Instance != null)
                BacksoundController.Instance.SetDucked(false);

            if (input != null)
            {
                input.inputBlocked = false;
                input.ClearGameplayEdges();
            }

            SetPromptVisible(false);

            if (onDialogueFinished != null) onDialogueFinished();
        }

        void FacePlayer()
        {
            if (player == null) return;

            Vector3 direction = player.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;

            Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * 4f);
        }

        bool BackPressed()
        {
            var pad = Gamepad.current;
            if (pad != null && pad.buttonEast.wasPressedThisFrame) return true;

            var kb = Keyboard.current;
            return kb != null && (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame);
        }

        void SetPromptVisible(bool visible)
        {
            if (_promptRenderer != null) _promptRenderer.enabled = visible;
            if (_promptShadowRenderer != null) _promptShadowRenderer.enabled = visible;

            if (!visible || _promptRoot == null) return;

            _promptRoot.position = transform.position + Vector3.up * _promptHeight;
            var cam = Camera.main;
            if (cam != null)
                _promptRoot.rotation = Quaternion.LookRotation(
                    _promptRoot.position - cam.transform.position, Vector3.up);
        }

        void LateUpdate()
        {
            if (_promptRoot == null) return;
            if (_promptRenderer != null && !_promptRenderer.enabled) return;
            SetPromptVisible(true);
        }

        public bool IsTalking { get { return _talking; } }

        void OnDisable()
        {
            SetPromptVisible(false);
            if (!_talking) return;
            _talking = false;
            TalkingCount = Mathf.Max(0, TalkingCount - 1);
            if (input != null) input.inputBlocked = false;
            if (_bubble != null) _bubble.Hide();
            if (BacksoundController.Instance != null)
                BacksoundController.Instance.SetDucked(false);
        }

        void OnDestroy()
        {
            if (_promptRoot != null) Destroy(_promptRoot.gameObject);
            if (_bubble != null) Destroy(_bubble.gameObject);
        }
    }
}
