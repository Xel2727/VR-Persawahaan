using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Efek 3D saat panen: karung muncul di sekitar traktor, yang siap
    /// panen terbang ke traktor, yang busuk bergoyang dan mengeluarkan asap.
    /// Memakai pool agar ringan di Android/VR.
    /// </summary>
    [DisallowMultipleComponent]
    public class RiceSackFx : MonoBehaviour
    {
        public static RiceSackFx Instance { get; private set; }

        [Header("Aset")]
        public GameObject sackPrefab;
        public Material goodMaterial;
        public Material rottenMaterial;
        public Sprite puffSprite;

        [Header("Pengaturan")]
        [Min(0)] public int prewarm = 12;
        public float groundOffset = 0.02f;
        public float spawnRadius = 2.8f;
        [Tooltip("Sudut sebaran karung di depan traktor (derajat).")]
        public float spawnSpread = 140f;
        public float scaleMin = 1.1f;
        public float scaleMax = 1.35f;

        readonly List<GameObject> _pool = new List<GameObject>();
        Transform _poolRoot;

        void Awake()
        {
            Instance = this;

            _poolRoot = new GameObject("RiceSackFxPool").transform;
            _poolRoot.SetParent(transform, false);

            if (sackPrefab == null) return;

            int count = Mathf.Max(0, prewarm);
            for (int i = 0; i < count; i++) _pool.Add(CreateSack());
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        GameObject CreateSack()
        {
            var go = Instantiate(sackPrefab, _poolRoot);
            go.name = "KarungPanen";
            go.SetActive(false);
            return go;
        }

        GameObject GetSack()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool[i] != null && !_pool[i].activeSelf) return _pool[i];
            }

            var go = CreateSack();
            if (go != null) _pool.Add(go);
            return go;
        }

        /// <summary>Putar efek karung di sekitar posisi panen.</summary>
        public void Play(Vector3 center, int good, int rotten, Transform target)
        {
            int total = good + rotten;
            if (total <= 0 || sackPrefab == null) return;

            var results = new List<bool>(total);
            for (int i = 0; i < good; i++) results.Add(false);
            for (int i = 0; i < rotten; i++) results.Add(true);
            Shuffle(results);

            Vector3 forward = target != null ? target.forward : Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();

            for (int i = 0; i < total; i++)
            {
                float t = total <= 1 ? 0.5f : i / (float)(total - 1);
                float angle = Mathf.Lerp(-spawnSpread * 0.5f, spawnSpread * 0.5f, t);
                Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * forward;
                Vector3 pos = center + dir * spawnRadius;
                pos.y = GroundY(pos, center.y);

                GameObject sack = GetSack();
                if (sack == null) return;

                sack.transform.position = pos + Vector3.up * groundOffset;
                sack.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                sack.transform.localScale = Vector3.one;

                bool isRotten = results[i];
                ApplyMaterial(sack, isRotten);
                sack.SetActive(true);

                float scale = Random.Range(scaleMin, scaleMax);
                StartCoroutine(AnimateSack(sack, isRotten, target, scale, 0.07f * i));
            }

            SpawnLabel(center + forward * (spawnRadius * 0.75f), good, rotten);
        }

        void ApplyMaterial(GameObject sack, bool isRotten)
        {
            Material material = isRotten ? rottenMaterial : goodMaterial;
            if (material == null) return;

            SetRendererMaterial(sack.transform, "Body", material);
            SetRendererMaterial(sack.transform, "Neck", material);
            SetRendererMaterial(sack.transform, "Tuft", material);
        }

        static void SetRendererMaterial(Transform root, string childName, Material material)
        {
            var child = root.Find(childName);
            if (child == null) return;

            var renderer = child.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }

        IEnumerator AnimateSack(GameObject sack, bool isRotten, Transform target,
            float scale, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (sack == null || !sack.activeSelf) yield break;

            Transform tr = sack.transform;
            Vector3 basePos = tr.position;
            Vector3 endScale = Vector3.one * scale;

            float t = 0f;
            const float popTime = 0.25f;
            while (t < popTime)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / popTime);
                float eased = 1f - (1f - k) * (1f - k);
                tr.localScale = Vector3.LerpUnclamped(Vector3.one * 0.01f, endScale, eased);
                tr.position = basePos + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.35f);
                yield return null;
            }

            tr.position = basePos;
            tr.localScale = endScale;

            if (isRotten)
            {
                SpawnPuff(basePos + Vector3.up * 0.45f);

                float wobble = 0f;
                while (wobble < 0.55f)
                {
                    wobble += Time.deltaTime;
                    float roll = Mathf.Sin(wobble * 22f) * 9f;
                    tr.rotation = Quaternion.Euler(0f, tr.eulerAngles.y, roll);
                    yield return null;
                }

                tr.rotation = Quaternion.Euler(0f, tr.eulerAngles.y, 0f);

                t = 0f;
                Vector3 sinkFrom = tr.position;
                const float sinkTime = 0.5f;
                while (t < sinkTime)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / sinkTime);
                    tr.position = sinkFrom + Vector3.down * (0.25f * k);
                    tr.localScale = Vector3.Lerp(endScale, Vector3.zero, k);
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(0.45f);

                Vector3 from = tr.position;
                Vector3 to = target != null
                    ? target.position + target.forward * 1.2f + Vector3.up * 0.25f
                    : from + Vector3.up * 1.4f;

                t = 0f;
                const float flyTime = 0.5f;
                while (t < flyTime)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / flyTime);
                    float eased = k * k;
                    tr.position = Vector3.Lerp(from, to, eased);
                    tr.localScale = Vector3.Lerp(endScale, Vector3.zero, eased);
                    yield return null;
                }
            }

            if (sack != null)
            {
                sack.SetActive(false);
                sack.transform.localScale = Vector3.one;
            }
        }

        void SpawnPuff(Vector3 position)
        {
            if (puffSprite == null) return;

            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("AsapBusuk");
                go.transform.position = position + new Vector3(
                    Random.Range(-0.18f, 0.18f),
                    Random.Range(0f, 0.18f),
                    Random.Range(-0.18f, 0.18f));

                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = puffSprite;
                renderer.color = new Color(0.55f, 0.85f, 0.35f, 0.38f);
                renderer.sortingOrder = 4;

                StartCoroutine(AnimatePuff(go.transform, renderer));
            }
        }

        IEnumerator AnimatePuff(Transform puff, SpriteRenderer renderer)
        {
            Vector3 start = puff.position;
            float t = 0f;
            const float duration = 0.9f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);

                puff.position = start + Vector3.up * (0.55f * k);
                puff.localScale = Vector3.Lerp(Vector3.one * 0.22f, Vector3.one * 0.85f, k);

                Color color = renderer.color;
                color.a = 0.38f * (1f - k);
                renderer.color = color;
                yield return null;
            }

            if (renderer != null) Destroy(renderer.gameObject);
        }

        void SpawnLabel(Vector3 groundCenter, int good, int rotten)
        {
            var root = new GameObject("LabelHasilPanen").transform;
            root.position = new Vector3(groundCenter.x, groundCenter.y + 2.0f, groundCenter.z);

            var texts = new List<TextMesh>();
            var colors = new List<Color>();

            float y = 0f;
            if (good > 0)
            {
                AddLabel(root, string.Format("+{0} SIAP PANEN", good),
                    new Color(0.78f, 0.95f, 0.42f, 1f), new Vector3(0f, y, 0f), texts, colors);
                y -= 0.26f;
            }

            if (rotten > 0)
            {
                AddLabel(root, string.Format("{0} BUSUK", rotten),
                    new Color(1f, 0.38f, 0.30f, 1f), new Vector3(0f, y, 0f), texts, colors);
            }

            if (texts.Count == 0)
            {
                Destroy(root.gameObject);
                return;
            }

            StartCoroutine(AnimateLabel(root, texts, colors));
        }

        void AddLabel(Transform parent, string text, Color color, Vector3 localPos,
            List<TextMesh> texts, List<Color> colors)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(go.transform, false);
            shadowGo.transform.localPosition = new Vector3(0.012f, -0.012f, 0.01f);

            var main = go.AddComponent<TextMesh>();
            var shadow = shadowGo.AddComponent<TextMesh>();

            ConfigureText(main, text, color);
            ConfigureText(shadow, text, new Color(0f, 0f, 0f, 0.6f));

            var mainRenderer = go.GetComponent<MeshRenderer>();
            var shadowRenderer = shadowGo.GetComponent<MeshRenderer>();
            if (mainRenderer != null) mainRenderer.sortingOrder = 21;
            if (shadowRenderer != null) shadowRenderer.sortingOrder = 20;

            texts.Add(main);
            texts.Add(shadow);
            colors.Add(color);
            colors.Add(new Color(0f, 0f, 0f, 0.6f));
        }

        static void ConfigureText(TextMesh text, string content, Color color)
        {
            text.text = content;
            text.fontSize = 72;
            text.characterSize = 0.014f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
        }

        IEnumerator AnimateLabel(Transform root, List<TextMesh> texts, List<Color> colors)
        {
            float t = 0f;
            const float hold = 1.5f;
            const float fade = 0.7f;
            Camera cam = Camera.main;

            while (t < hold + fade)
            {
                t += Time.deltaTime;

                if (cam != null)
                    root.rotation = Quaternion.LookRotation(
                        root.position - cam.transform.position, Vector3.up);

                root.position += Vector3.up * (0.08f * Time.deltaTime);

                float alpha = t <= hold
                    ? 1f
                    : Mathf.Clamp01(1f - (t - hold) / fade);

                for (int i = 0; i < texts.Count; i++)
                {
                    if (texts[i] == null) continue;
                    Color baseColor = colors[i];
                    texts[i].color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
                }

                yield return null;
            }

            if (root != null) Destroy(root.gameObject);
        }

        static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }

        static float GroundY(Vector3 position, float fallback)
        {
            RaycastHit hit;
            if (Physics.Raycast(
                    new Vector3(position.x, position.y + 30f, position.z),
                    Vector3.down, out hit, 90f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;

            return fallback;
        }
    }
}
