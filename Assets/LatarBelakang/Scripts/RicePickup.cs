using System.Collections;
using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Satu karung beras yang bisa diambil traktor.
    /// </summary>
    [DisallowMultipleComponent]
    public class RicePickup : MonoBehaviour
    {
        public int amount = 10;
        public float collectRadius = 3f;
        public Transform visualRoot;

        public bool collected;

        public bool CanCollect
        {
            get { return !collected; }
        }

        void Awake()
        {
            if (visualRoot == null) visualRoot = transform;
        }

        public void Collect()
        {
            if (collected) return;

            var collection = RiceCollection.Instance;
            if (collection == null || !collection.TryAdd(amount)) return;

            collected = true;
            StartCoroutine(CollectRoutine());
        }

        IEnumerator CollectRoutine()
        {
            if (visualRoot == null) visualRoot = transform;

            Vector3 start = visualRoot.localScale;
            float t = 0f;
            const float duration = 0.35f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                visualRoot.localScale = Vector3.Lerp(start, Vector3.zero, k);
                visualRoot.Rotate(0f, 240f * Time.deltaTime, 0f, Space.World);
                yield return null;
            }

            gameObject.SetActive(false);
        }
    }
}
