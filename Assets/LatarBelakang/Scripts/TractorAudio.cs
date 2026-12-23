using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Suara mesin traktor: idle loop, gas loop saat bergerak,
    /// dan start_engine satu kali saat pemain naik.
    /// </summary>
    [RequireComponent(typeof(TractorController))]
    [DisallowMultipleComponent]
    public class TractorAudio : MonoBehaviour
    {
        [Header("Clip")]
        public AudioClip idleClip;
        public AudioClip gasClip;
        public AudioClip startClip;

        [Header("Volume")]
        [Range(0f, 1f)] public float idleVolume = 0.22f;
        [Range(0f, 1f)] public float gasVolume = 0.32f;
        [Range(0f, 1f)] public float startVolume = 0.45f;
        [Tooltip("Hanya pakai bagian awal start_engine agar tidak memutar klip 2 menit.")]
        public float startPlayTime = 3f;

        public TractorController tractor;

        AudioSource _idle;
        AudioSource _gas;
        AudioSource _oneShot;
        bool _wasRidden;

        void Awake()
        {
            if (tractor == null) tractor = GetComponent<TractorController>();

            _idle = CreateSource("Audio_Idle", idleClip, true, idleVolume);
            _gas = CreateSource("Audio_Gas", gasClip, true, gasVolume);
            _oneShot = CreateSource("Audio_Start", startClip, false, startVolume);
            _wasRidden = tractor != null && tractor.IsRidden;
        }

        AudioSource CreateSource(string name, AudioClip clip, bool loop, float volume)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 3f;
            source.maxDistance = 42f;
            source.dopplerLevel = 0f;
            source.volume = volume;
            return source;
        }

        void Start()
        {
            if (_idle.clip != null) _idle.Play();
            if (_gas.clip != null) _gas.Stop();
        }

        void Update()
        {
            if (tractor == null) return;

            bool ridden = tractor.IsRidden;
            if (ridden && !_wasRidden && _oneShot.clip != null)
            {
                _oneShot.Stop();
                _oneShot.time = 0f;
                _oneShot.Play();
                CancelInvoke("StopStart");
                Invoke("StopStart", Mathf.Min(startPlayTime, _oneShot.clip.length));
            }
            _wasRidden = ridden;

            bool moving = Mathf.Abs(tractor.CurrentSpeed) > 0.25f;

            if (moving)
            {
                if (_idle.isPlaying) _idle.Stop();
                if (_gas.clip != null && !_gas.isPlaying) _gas.Play();
            }
            else
            {
                if (_gas.isPlaying) _gas.Stop();
                if (_idle.clip != null && !_idle.isPlaying) _idle.Play();
            }
        }

        void StopStart()
        {
            if (_oneShot != null && _oneShot.isPlaying) _oneShot.Stop();
        }
    }
}
