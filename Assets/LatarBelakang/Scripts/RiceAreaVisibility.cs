using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Menyembunyikan ring dan ikon zona beras yang jauh dari kamera.
    /// Dengan puluhan zona, ini menjaga jumlah draw call tetap rendah di Android/VR.
    /// </summary>
    [DisallowMultipleComponent]
    public class RiceAreaVisibility : MonoBehaviour
    {
        [Header("Jarak Tampil")]
        [Tooltip("Ring disembunyikan bila lebih jauh dari jarak ini (meter).")]
        public float ringDistance = 90f;
        [Tooltip("Ikon disembunyikan bila lebih jauh dari jarak ini (meter).")]
        public float iconDistance = 55f;
        [Tooltip("Interval pembaruan visibilitas (detik).")]
        public float updateInterval = 0.5f;

        Transform _target;
        RiceCollectArea[] _areas;
        SpriteRenderer[] _icons;
        float _timer;

        void Start()
        {
            RefreshAreas();
            UpdateVisibility(false);
        }

        void RefreshAreas()
        {
            _areas = GetComponentsInChildren<RiceCollectArea>(true);
            _icons = new SpriteRenderer[_areas.Length];

            for (int i = 0; i < _areas.Length; i++)
            {
                var icon = _areas[i] != null ? _areas[i].icon : null;
                if (icon != null) _icons[i] = icon.GetComponent<SpriteRenderer>();
            }
        }

        void Update()
        {
            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f) return;
            _timer = Mathf.Max(0.1f, updateInterval);
            UpdateVisibility(false);
        }

        void UpdateVisibility(bool force)
        {
            if (_areas == null || _areas.Length == 0) return;

            if (_target == null)
            {
                var cam = Camera.main;
                if (cam != null) _target = cam.transform;
            }
            if (_target == null) return;

            float ringSqr = ringDistance * ringDistance;
            float iconSqr = iconDistance * iconDistance;
            Vector3 position = _target.position;

            for (int i = 0; i < _areas.Length; i++)
            {
                var area = _areas[i];
                if (area == null) continue;

                float distance = (area.transform.position - position).sqrMagnitude;

                if (area.ring != null)
                {
                    bool show = force || distance <= ringSqr;
                    if (area.ring.enabled != show) area.ring.enabled = show;
                }

                var icon = _icons[i];
                if (icon != null)
                {
                    bool show = force || distance <= iconSqr;
                    if (icon.enabled != show) icon.enabled = show;
                }
            }
        }
    }
}
