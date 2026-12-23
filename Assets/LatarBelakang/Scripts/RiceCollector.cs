using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Mendeteksi zona area collect saat pemain mengendarai traktor.
    /// Zona memberi 1 karung per masuk; harus keluar-masuk lagi setelah cooldown.
    /// </summary>
    [DisallowMultipleComponent]
    public class RiceCollector : MonoBehaviour
    {
        public RiceCollection collection;
        public TractorRideSystem ride;
        public TractorController tractor;
        public float checkInterval = 0.15f;

        RiceCollectArea[] _areas;
        float _timer;

        void Awake()
        {
            if (ride == null) ride = GetComponent<TractorRideSystem>();
            if (tractor == null) tractor = GetComponent<TractorController>();
        }

        void Start()
        {
            if (collection == null) collection = RiceCollection.Instance;
            _areas = FindObjectsOfType<RiceCollectArea>();
        }

        void Update()
        {
            if (ride == null || !ride.IsRiding)
            {
                if (_areas != null)
                    foreach (var area in _areas)
                        if (area != null) area.SetInside(false);
                return;
            }
            if (collection == null) collection = RiceCollection.Instance;
            if (collection == null || collection.IsFull) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = checkInterval;

            if (_areas == null || _areas.Length == 0)
                _areas = FindObjectsOfType<RiceCollectArea>();

            Vector3 position = tractor != null ? tractor.transform.position : transform.position;

            foreach (var area in _areas)
            {
                if (area == null) continue;

                bool inside = area.Contains(position);
                if (inside && area.IsReady)
                {
                    int good;
                    int rotten;
                    if (area.TryCollect(out good, out rotten) && RiceSackFx.Instance != null)
                    {
                        Transform target = tractor != null ? tractor.transform : transform;
                        RiceSackFx.Instance.Play(position, good, rotten, target);
                    }
                }

                area.SetInside(inside);
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, 5f);
        }
    }
}
