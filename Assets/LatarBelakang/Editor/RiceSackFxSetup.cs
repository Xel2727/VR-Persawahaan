using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Membuat prefab karung panen low-poly, material karung busuk, dan
    /// memasang RiceSackFx di RiceManager.
    /// Menu: Tools > Latar Belakang > 18. Setup Efek Karung
    /// </summary>
    public static class RiceSackFxSetup
    {
        const string MANAGER_NAME = "RiceManager";
        const string PREFAB_DIR = "Assets/LatarBelakang/Prefabs/Beras";
        const string PREFAB_PATH = PREFAB_DIR + "/KarungPanen.prefab";
        const string MATERIAL_DIR = "Assets/LatarBelakang/Materials/Beras";
        const string GOOD_MATERIAL_PATH = MATERIAL_DIR + "/M_Karung.mat";
        const string ROPE_MATERIAL_PATH = MATERIAL_DIR + "/M_Karung_Tali.mat";
        const string ROTTEN_MATERIAL_PATH = MATERIAL_DIR + "/M_Karung_Busuk.mat";
        const string PUFF_SPRITE_PATH = "Assets/LatarBelakang/Textures/UI/Menu/UI_Glow.png";

        [MenuItem("Tools/Latar Belakang/18. Setup Efek Karung", false, 18)]
        public static void Setup()
        {
            EnsureFolder(PREFAB_DIR);
            EnsureFolder(MATERIAL_DIR);

            var goodMaterial = AssetDatabase.LoadAssetAtPath<Material>(GOOD_MATERIAL_PATH);
            var ropeMaterial = AssetDatabase.LoadAssetAtPath<Material>(ROPE_MATERIAL_PATH);
            if (goodMaterial == null)
            {
                Debug.LogError("[RiceSackFx] Material tidak ditemukan: " + GOOD_MATERIAL_PATH);
                return;
            }
            if (ropeMaterial == null)
            {
                Debug.LogWarning("[RiceSackFx] Material tali tidak ditemukan, memakai material karung.");
                ropeMaterial = goodMaterial;
            }

            var rottenMaterial = CreateRottenMaterial();
            var prefab = BuildPrefab(goodMaterial, ropeMaterial);

            var manager = GameObject.Find(MANAGER_NAME);
            if (manager == null) manager = new GameObject(MANAGER_NAME);

            var fx = manager.GetComponent<RiceSackFx>();
            if (fx == null) fx = manager.AddComponent<RiceSackFx>();

            fx.sackPrefab = prefab;
            fx.goodMaterial = goodMaterial;
            fx.rottenMaterial = rottenMaterial;
            fx.puffSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PUFF_SPRITE_PATH);
            fx.prewarm = 12;
            fx.spawnRadius = 2.8f;
            fx.spawnSpread = 140f;
            fx.scaleMin = 1.1f;
            fx.scaleMax = 1.35f;

            EditorUtility.SetDirty(fx);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log(string.Format(
                "[RiceSackFx] Selesai: prefab {0}, material busuk {1}, asap {2}.",
                prefab != null ? prefab.name : "GAGAL",
                rottenMaterial != null ? rottenMaterial.name : "GAGAL",
                fx.puffSprite != null ? fx.puffSprite.name : "TIDAK ADA"));
        }

        static Material CreateRottenMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ROTTEN_MATERIAL_PATH);
            if (material == null)
            {
                var shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    Debug.LogError("[RiceSackFx] Shader Standard tidak ditemukan.");
                    return null;
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, ROTTEN_MATERIAL_PATH);
            }

            material.color = new Color(0.30f, 0.27f, 0.12f, 1f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.06f);

            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject BuildPrefab(Material goodMaterial, Material ropeMaterial)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH) != null)
                AssetDatabase.DeleteAsset(PREFAB_PATH);

            var root = new GameObject("KarungPanen");

            AddPart(root.transform, PrimitiveType.Capsule, "Body",
                new Vector3(0f, 0.36f, 0f),
                new Vector3(0.52f, 0.36f, 0.52f),
                goodMaterial);

            AddPart(root.transform, PrimitiveType.Cylinder, "Band",
                new Vector3(0f, 0.47f, 0f),
                new Vector3(0.56f, 0.02f, 0.56f),
                ropeMaterial);

            AddPart(root.transform, PrimitiveType.Cylinder, "Neck",
                new Vector3(0f, 0.68f, 0f),
                new Vector3(0.18f, 0.06f, 0.18f),
                goodMaterial);

            AddPart(root.transform, PrimitiveType.Cylinder, "Tie",
                new Vector3(0f, 0.76f, 0f),
                new Vector3(0.22f, 0.016f, 0.22f),
                ropeMaterial);

            AddPart(root.transform, PrimitiveType.Sphere, "Tuft",
                new Vector3(0f, 0.82f, 0f),
                new Vector3(0.12f, 0.08f, 0.12f),
                goodMaterial);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
            Object.DestroyImmediate(root);

            if (prefab != null) prefab.name = "KarungPanen";
            return prefab;
        }

        static void AddPart(Transform parent, PrimitiveType type, string name,
            Vector3 localPosition, Vector3 localScale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;

            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
