using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Teks melayang di atas traktor: "X / Square : Kendarai" atau "Turun".
    /// </summary>
    [DisallowMultipleComponent]
    public class TractorPrompt : MonoBehaviour
    {
        public TractorRideSystem ride;
        public TextMesh label;
        public Transform player;
        public float showDistance = 7f;
        public Vector3 localOffset = new Vector3(0f, 3.2f, -0.8f);

        void Awake()
        {
            if (ride == null) ride = GetComponentInParent<TractorRideSystem>();
            if (label == null) label = GetComponentInChildren<TextMesh>(true);
            if (player == null)
            {
                var go = GameObject.Find("Player_VR");
                if (go != null) player = go.transform;
            }
        }

        void LateUpdate()
        {
            if (label == null || ride == null) return;

            bool show;
            if (ride.IsRiding)
            {
                show = true;
            }
            else if (player == null)
            {
                show = false;
            }
            else
            {
                Vector3 a = player.position;
                Vector3 b = transform.position;
                float dx = a.x - b.x;
                float dz = a.z - b.z;
                show = Mathf.Sqrt(dx * dx + dz * dz) <= showDistance;
            }

            label.gameObject.SetActive(true);
            var labelRenderer = label.GetComponent<Renderer>();
            if (labelRenderer != null) labelRenderer.enabled = show;

            if (!show) return;

            label.text = ride.IsRiding ? "X / Square : Turun" : "X / Square : Kendarai";
            transform.localPosition = localOffset;

            var cam = Camera.main;
            if (cam != null)
            {
                // Hadapkan teks ke kamera (TextMesh menghadap +Z lokal).
                transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, Vector3.up);
            }
        }
    }
}
