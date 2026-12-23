using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Merapikan padi 3D hasil import ulang <c>ENV_ModulSawah.fbx</c>
    /// (sumber: "Latar Background fiks - backup 2026-11-03 sebelum populasi.blend").
    ///
    /// Ekspor FBX-nya dilakukan di Blender lewat
    /// <c>Asset\Latar Belakang\scripts\export_env_fbx.py</c>. Setelah FBX ditimpa,
    /// jalankan menu ini untuk:
    /// - memasang tekstur bake alas sawah (T_Tanah_Baked),
    /// - memberi shader vertex color ke material padi 3D,
    /// - membersihkan material padi lama,
    /// - mematikan cast shadow & static batching pada objek padi berat.
    ///
    /// Aman dijalankan ulang.
    /// </summary>
    public static class Padi3DSetup
    {
        const string MODELS = "Assets/LatarBelakang/Models";
        const string MATERIALS = MODELS + "/Materials";
        const string TEXTURES = "Assets/LatarBelakang/Textures";
        const string SHADER_PATH = "Assets/LatarBelakang/Shaders/VertexColorLit.shader";
        const string PREFAB = "Assets/LatarBelakang/Prefabs/ENV_ModulSawah.prefab";

        const string GROUND_MAT = "M_Padi_Tanah_Baked";
        const string GROUND_TEX = "T_Tanah_Baked.png";

        static readonly string[] VCOL_MATS =
        {
            "M_Padi_Daun_3D", "M_Padi_Bulir_3D", "M_Padi_Batang_3D"
        };

        static readonly string[] OLD_MATS =
        {
            "M_Padi_A", "M_Padi_B", "M_Padi_C", "M_Padi_D",
            "M_Padi_Tegak_1", "M_Padi_Tegak_2", "M_Padi_Tegak_3", "M_Padi_Tegak_4"
        };

        // objek padi yang berat: jangan di-static-batch (mesh besar tidak untung,
        // static batching justru menduplikasi vertex di memori)
        static readonly string[] HEAVY =
        {
            "Padi_Rumpun_3D", "Padi_Batang_3D"
        };

        [MenuItem("Tools/Latar Belakang/16. Material Padi 3D", false, 116)]
        public static void Apply()
        {
            SetupGroundTexture();
            SetupVertexColorMaterials();
            SetupGroundMaterial();
            RemoveOldMaterials();
            SetupObjectFlags();
            AssetDatabase.SaveAssets();
            LogPadiInfo();
            Debug.Log("[Padi3D] Selesai: shader vertex color, tekstur alas, dan flag objek padi sudah dirapikan.");
        }

        static void SetupGroundTexture()
        {
            var path = TEXTURES + "/" + GROUND_TEX;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning("[Padi3D] Tekstur tidak ada: " + path);
                return;
            }
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }

        static void SetupVertexColorMaterials()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(SHADER_PATH);
            if (shader == null)
            {
                Debug.LogError("[Padi3D] Shader tidak ketemu: " + SHADER_PATH);
                return;
            }

            var smoothness = new Dictionary<string, float>
            {
                { "M_Padi_Daun_3D", 0.38f },
                { "M_Padi_Bulir_3D", 0.60f },
                { "M_Padi_Batang_3D", 0.22f }
            };

            foreach (var name in VCOL_MATS)
            {
                var path = MATERIALS + "/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    Debug.LogWarning("[Padi3D] Material tidak ada: " + path);
                    continue;
                }
                mat.shader = shader;
                mat.SetColor("_Color", Color.white);
                mat.SetFloat("_Glossiness", smoothness[name]);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_VertexColorGamma", 1f);
                mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }
        }

        static void SetupGroundMaterial()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXTURES + "/" + GROUND_TEX);

            // Material alas bisa dinamai beda oleh Unity (mis. "tanah_bake2" kalau
            // FBX masih membawa tekstur). Ambil langsung dari renderer Padi_Hamparan.
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + "/" + GROUND_MAT + ".mat");
            if (mat == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
                var t = prefab != null ? FindDeep(prefab.transform, "Padi_Hamparan") : null;
                var r = t != null ? t.GetComponent<Renderer>() : null;
                if (r != null) mat = r.sharedMaterial;
            }
            if (mat == null)
            {
                Debug.LogWarning("[Padi3D] Material alas tidak ketemu.");
                return;
            }
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mat)))
            {
                Debug.LogWarning("[Padi3D] Material alas tidak punya file .mat.");
                return;
            }

            mat.shader = Shader.Find("Standard");
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_Glossiness", 0.1f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        static void RemoveOldMaterials()
        {
            foreach (var name in OLD_MATS)
            {
                var path = MATERIALS + "/" + name + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                {
                    AssetDatabase.DeleteAsset(path);
                    Debug.Log("[Padi3D] Hapus material lama: " + path);
                }
            }
        }

        static void SetupObjectFlags()
        {
            var prefabPath = PREFAB;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning("[Padi3D] Prefab tidak ada: " + prefabPath);
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.StartsWith("Padi_"))
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        r.receiveShadows = true;
                    }
                }
                foreach (var name in HEAVY)
                {
                    var t = FindDeep(root.transform, name);
                    if (t == null) continue;
                    var flags = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                        flags & ~StaticEditorFlags.BatchingStatic);
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static Transform FindDeep(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            foreach (Transform child in parent)
            {
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        static void LogPadiInfo()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            if (prefab == null) return;
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("Padi_")) continue;
                var mf = r.GetComponent<MeshFilter>();
                var m = mf != null ? mf.sharedMesh : null;
                var sb = new System.Text.StringBuilder();
                sb.Append("[Padi3D] ").Append(r.name);
                sb.Append(" tris=").Append(m != null ? m.triangles.Length / 3 : -1);
                sb.Append(" verts=").Append(m != null ? m.vertexCount : -1);
                sb.Append(" uv=").Append(m != null ? m.uv.Length : -1);
                sb.Append(" cols=").Append(m != null ? m.colors.Length : -1);
                sb.Append(" shadow=").Append(r.shadowCastingMode);
                sb.Append(" mats=").Append(string.Join(",", System.Array.ConvertAll(r.sharedMaterials, x => x == null ? "null" : x.name)));
                if (m != null && m.colors.Length > 0)
                {
                    float mn = 9f, mx = -9f;
                    int n = Mathf.Min(m.colors.Length, 4000);
                    for (int i = 0; i < n; i++)
                    {
                        mn = Mathf.Min(mn, m.colors[i].r);
                        mx = Mathf.Max(mx, m.colors[i].r);
                    }
                    var c0 = m.colors[0];
                    sb.Append(" colorR[min=").Append(mn.ToString("0.000")).Append(" max=").Append(mx.ToString("0.000")).Append("]");
                    sb.Append(" first=").Append(c0.r.ToString("0.000")).Append(",")
                      .Append(c0.g.ToString("0.000")).Append(",").Append(c0.b.ToString("0.000"));
                }
                Debug.Log(sb.ToString());
            }
        }
    }
}
