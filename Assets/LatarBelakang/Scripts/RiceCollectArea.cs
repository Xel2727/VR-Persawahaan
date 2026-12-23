using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Zona area collect beras. Traktor yang masuk zona mendapat 1 karung,
    /// lalu zona cooldown dan harus keluar-masuk lagi untuk mengambil berikutnya.
    /// </summary>
    [DisallowMultipleComponent]
    public class RiceCollectArea : MonoBehaviour
    {
        public float radius = 5f;
        public float cooldown = 10f;
        public int amount = 1;

        [Header("Visual")]
        public LineRenderer ring;
        public Transform icon;
        public Color readyColor = new Color(1f, 0.82f, 0.15f, 1f);
        public Color cooldownColor = new Color(0.45f, 0.45f, 0.45f, 0.45f);

        bool _inside;
        float _cooldownTimer;
        Vector3 _iconBaseScale;

        void Awake()
        {
            if (icon != null) _iconBaseScale = icon.localScale;
        }

        public bool IsReady
        {
            get
            {
                if (_inside || _cooldownTimer > 0f) return false;
                var collection = RiceCollection.Instance;
                return collection == null || !collection.IsFull;
            }
        }

        public bool Contains(Vector3 worldPosition)
        {
            float dx = worldPosition.x - transform.position.x;
            float dz = worldPosition.z - transform.position.z;
            return dx * dx + dz * dz <= radius * radius;
        }

        public void SetInside(bool inside)
        {
            _inside = inside;
        }

        public bool TryCollect()
        {
            int good;
            int rotten;
            return TryCollect(out good, out rotten);
        }

        public bool TryCollect(out int good, out int rotten)
        {
            good = 0;
            rotten = 0;

            if (!IsReady) return false;

            var collection = RiceCollection.Instance;
            if (collection == null || !collection.TryAdd(amount, out good, out rotten)) return false;

            _cooldownTimer = cooldown;
            _inside = true;
            return true;
        }

        void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;
            UpdateVisual();
        }

        void UpdateVisual()
        {
            var collection = RiceCollection.Instance;
            bool full = collection != null && collection.IsFull;
            bool ready = _cooldownTimer <= 0f && !_inside && !full;

            if (ring != null)
            {
                Color color = ready ? readyColor : cooldownColor;
                ring.startColor = color;
                ring.endColor = color;
            }

            if (icon != null)
            {
                float pulse = ready ? 1f + Mathf.Sin(Time.time * 3f) * 0.05f : 0.55f;
                icon.localScale = _iconBaseScale * pulse;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
