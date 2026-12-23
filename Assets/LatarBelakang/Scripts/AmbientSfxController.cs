using System.Collections.Generic;
using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// SFX ambient pedesaan: ayam, kerbau, elang, dan warga.
    /// Memakai pool AudioSource 3D dan memilih aktor secara acak.
    /// </summary>
    [DisallowMultipleComponent]
    public class AmbientSfxController : MonoBehaviour
    {
        [Header("Clip")]
        public AudioClip[] chickenClips;
        public AudioClip[] cowClips;
        public AudioClip[] eagleClips;
        public AudioClip[] villagerClips;

        [Header("Waktu")]
        public Vector2 interval = new Vector2(4f, 9f);
        public Vector2 firstDelay = new Vector2(2f, 4f);

        [Header("Volume")]
        [Range(0f, 1f)] public float chickenVolume = 0.28f;
        [Range(0f, 1f)] public float cowVolume = 0.30f;
        [Range(0f, 1f)] public float eagleVolume = 0.18f;
        [Range(0f, 1f)] public float villagerVolume = 0.22f;

        readonly List<Transform> _chickens = new List<Transform>();
        readonly List<Transform> _cows = new List<Transform>();
        readonly List<Transform> _eagles = new List<Transform>();
        readonly List<Transform> _villagers = new List<Transform>();

        readonly List<AudioSource> _pool = new List<AudioSource>(4);

        void Start()
        {
            FindActors();
            BuildPool();
            Debug.Log(string.Format(
                "[LatarBelakang] Ambient: ayam={0}, kerbau={1}, elang={2}, warga={3}.",
                _chickens.Count, _cows.Count, _eagles.Count, _villagers.Count));
            StartCoroutine(AmbientLoop());
        }

        void FindActors()
        {
            var transforms = FindObjectsOfType<Transform>(true);
            foreach (var tr in transforms)
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name;

                if (n.StartsWith("AYM_Ayam")) _chickens.Add(tr);
                else if (n.StartsWith("KRB_Kerbau")) _cows.Add(tr);
                else if (n.StartsWith("BUR_Elang") || n.StartsWith("Elang_")) _eagles.Add(tr);
                else if (n.StartsWith("Pekerja_")) _villagers.Add(tr);
            }
        }

        void BuildPool()
        {
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("AmbientSource_" + (i + 1));
                go.transform.SetParent(transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.dopplerLevel = 0f;
                _pool.Add(source);
            }
        }

        System.Collections.IEnumerator AmbientLoop()
        {
            yield return new WaitForSeconds(Random.Range(firstDelay.x, firstDelay.y));

            while (true)
            {
                PlayRandomAmbient();
                yield return new WaitForSeconds(Random.Range(interval.x, interval.y));
            }
        }

        void PlayRandomAmbient()
        {
            float pick = Random.value;

            if (pick < 0.35f && TryPlay(_chickens, chickenClips, chickenVolume, 2f, 20f)) return;
            if (pick < 0.60f && TryPlay(_cows, cowClips, cowVolume, 2f, 26f)) return;
            if (pick < 0.80f && TryPlay(_eagles, eagleClips, eagleVolume, 12f, 180f)) return;
            if (TryPlay(_villagers, villagerClips, villagerVolume, 2f, 18f)) return;

            // fallback jika kategori yang terpilih kosong
            if (TryPlay(_chickens, chickenClips, chickenVolume, 2f, 20f)) return;
            if (TryPlay(_cows, cowClips, cowVolume, 2f, 26f)) return;
            TryPlay(_eagles, eagleClips, eagleVolume, 12f, 180f);
        }

        bool TryPlay(List<Transform> actors, AudioClip[] clips, float volume,
            float minDistance, float maxDistance)
        {
            if (actors.Count == 0 || clips == null || clips.Length == 0) return false;

            var clip = clips[Random.Range(0, clips.Length)];
            if (clip == null) return false;

            var actor = actors[Random.Range(0, actors.Count)];
            if (actor == null) return false;

            var source = GetFreeSource();
            if (source == null) return false;

            source.transform.position = actor.position + Vector3.up * 1.2f;
            source.clip = clip;
            source.volume = volume;
            source.spatialBlend = 1f;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.dopplerLevel = 0f;
            source.Play();
            return true;
        }

        AudioSource GetFreeSource()
        {
            foreach (var source in _pool)
                if (!source.isPlaying) return source;
            return null;
        }
    }
}
