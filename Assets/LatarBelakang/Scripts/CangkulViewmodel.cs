using UnityEngine;
using UnityEngine.Rendering;

namespace LatarBelakang
{
    /// <summary>
    /// Cangkul POV yang menempel di kamera: gagang kayu, mata besi, dua tangan.
    /// Ada bob/swing saat berjalan dan disembunyikan saat mengendarai traktor.
    /// </summary>
    [DisallowMultipleComponent]
    public class CangkulViewmodel : MonoBehaviour
    {
        [Header("Tampilan")]
        public bool visible = true;
        public float bobSpeed = 9f;
        public float bobAmount = 0.016f;
        public float swayAmount = 1.4f;
        public float idleAmount = 0.004f;

        public PlayerInputReader input;

        Transform _root;
        Vector3 _basePosition;
        Quaternion _baseRotation;
        float _bob;
        bool _built;
        bool _warned;

        void Awake()
        {
            if (input == null) input = GetComponentInParent<PlayerInputReader>();
            if (!Application.isPlaying) return;
            Build();
        }

        void Build()
        {
            if (_built) return;
            _built = true;

            // Hapus root lama yang mungkin tersimpan di prefab/scene.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name == "Cangkul_Root")
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }

            _root = new GameObject("Cangkul_Root").transform;
            _root.SetParent(transform, false);
            _basePosition = new Vector3(0.18f, -0.14f, 0.95f);
            _baseRotation = Quaternion.Euler(6f, -28f, 12f);
            _root.localPosition = _basePosition;
            _root.localRotation = _baseRotation;

            var wood = MakeMaterial(new Color(0.42f, 0.25f, 0.11f), 0f, 0.15f);
            var metal = MakeMaterial(new Color(0.55f, 0.57f, 0.60f), 0.65f, 0.55f);
            var skin = MakeMaterial(new Color(0.78f, 0.56f, 0.38f), 0f, 0.1f);

            // Gagang (silinder sepanjang sumbu Z lokal).
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Gagang";
            handle.transform.SetParent(_root, false);
            handle.transform.localPosition = Vector3.zero;
            handle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            handle.transform.localScale = new Vector3(0.016f, 0.28f, 0.016f);
            StripCollider(handle);
            Paint(handle, wood);

            // Mata cangkul.
            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Mata_Cangkul";
            blade.transform.SetParent(_root, false);
            blade.transform.localPosition = new Vector3(0f, -0.02f, 0.30f);
            blade.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            blade.transform.localScale = new Vector3(0.14f, 0.02f, 0.18f);
            StripCollider(blade);
            Paint(blade, metal);

            // Dua tangan memegang gagang.
            MakeHand("Tangan_Kanan", new Vector3(0.005f, 0.01f, 0.03f), skin);
            MakeHand("Tangan_Kiri", new Vector3(-0.005f, 0.005f, -0.09f), skin);

            SetVisible(visible);
        }

        void MakeHand(string name, Vector3 localPosition, Material skin)
        {
            var hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hand.name = name;
            hand.transform.SetParent(_root, false);
            hand.transform.localPosition = localPosition;
            hand.transform.localScale = new Vector3(0.032f, 0.04f, 0.042f);
            StripCollider(hand);
            Paint(hand, skin);
        }

        static void StripCollider(GameObject go)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        static void Paint(GameObject go, Material material)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        Material MakeMaterial(Color color, float metallic, float smoothness)
        {
            var shader = Shader.Find("Standard");
            if (shader == null)
            {
                if (!_warned)
                {
                    _warned = true;
                    Debug.LogWarning("[LatarBelakang] Shader Standard tidak ditemukan untuk cangkul.");
                }
                shader = Shader.Find("Unlit/Color");
            }

            var material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            return material;
        }

        void Update()
        {
            if (_root == null) Build();
            if (_root == null) return;

            _root.gameObject.SetActive(visible);
            if (!visible) return;

            float speed = input != null ? input.Move.magnitude : 0f;
            bool walking = speed > 0.08f;
            _bob += Time.deltaTime * (walking ? bobSpeed : 2f);

            float amount = walking ? bobAmount : idleAmount;
            Vector3 offset = new Vector3(
                Mathf.Cos(_bob * 0.5f) * amount * 0.6f,
                Mathf.Sin(_bob) * amount,
                0f);

            _root.localPosition = _basePosition + offset;
            _root.localRotation = _baseRotation * Quaternion.Euler(
                Mathf.Sin(_bob) * swayAmount * 0.35f,
                Mathf.Cos(_bob * 0.5f) * swayAmount,
                0f);
        }

        public void SetVisible(bool value)
        {
            visible = value;
            if (_root != null) _root.gameObject.SetActive(value);
        }
    }
}
