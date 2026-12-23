using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Musik latar 2D yang diputar berulang.
    /// Volume bisa dikecilkan sementara (ducking) saat dialog NPC.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public class BacksoundController : MonoBehaviour
    {
        public static BacksoundController Instance { get; private set; }

        [Header("Lagu")]
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.32f;
        [Tooltip("Lama fade-in saat scene mulai (detik).")]
        public float fadeInTime = 1.5f;

        [Header("Ducking Dialog")]
        [Range(0f, 1f)] public float duckFactor = 0.4f;

        AudioSource _source;
        bool _ducked;
        bool _playing;

        void Awake()
        {
            Instance = this;
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.volume = 0f;
            _source.mute = false;
        }

        void Start()
        {
            Play();
        }

        public void Play()
        {
            if (clip == null)
            {
                Debug.LogWarning("[LatarBelakang] Backsound belum diberi AudioClip.");
                return;
            }

            _source.clip = clip;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.volume = 0f;
            _source.Play();
            _playing = true;
            Debug.Log(string.Format("[LatarBelakang] Backsound mulai: {0} ({1:F1} detik, loop={2}).",
                clip.name, clip.length, _source.loop));
        }

        public void SetDucked(bool ducked)
        {
            _ducked = ducked;
        }

        void Update()
        {
            if (!_playing || _source == null) return;

            float target = _ducked ? volume * duckFactor : volume;
            float speed = fadeInTime > 0.01f
                ? Mathf.Max(0.02f, volume / fadeInTime)
                : 10f;

            _source.volume = Mathf.MoveTowards(_source.volume, target, speed * Time.unscaledDeltaTime);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
