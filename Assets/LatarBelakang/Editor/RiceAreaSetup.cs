using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Membuat satu zona area collect beras untuk setiap petak sawah (ring + icon),
    /// HUD KARUNG 0/199, serta memasang SmoothLookController dan RiceCollector.
    /// Menu: Tools > Latar Belakang > 13. Setup Area Beras
    /// </summary>
    public static class RiceAreaSetup
    {
        const string ICON_PATH = "Assets/LatarBelakang/Textures/UI/Icon_Beras.png";
        const string MATERIAL_DIR = "Assets/LatarBelakang/Materials/Beras";
        const string SACK_PREFAB = "Assets/LatarBelakang/Prefabs/RiceSack.prefab";
        const string AREA_ROOT = "Area_Beras";
        const string MANAGER_ROOT = "RiceManager";

        // Sawah_Air_Petak berisi satu pulau mesh per petak (termasuk petak air).
        // Padi_Hamparan dipakai sebagai cadangan bila mesh air tidak tersedia.
        const string PLOT_MESH_PATH = "LatarBelakang/ENV_ModulSawah/Sawah_Air_Petak";
        const string PLOT_MESH_FALLBACK = "LatarBelakang/ENV_ModulSawah/Padi_Hamparan";

        const float AreaRadius = 5f;
        const float AreaCooldown = 10f;
        const float MinRadius = 2.5f;
        const float MaxRadius = 5.5f;
        const float OverlapGap = 0.9f;
        // Jarak minimum antar pusat zona agar map tidak terlalu padat.
        const float MinZoneDistance = 28f;

        // Dipakai hanya kalau mesh petak tidak bisa dibaca.
        static readonly Vector3[] AreaCenters =
        {
            new Vector3(4f, 14f, -122f),
            new Vector3(30f, 13f, -104f),
            new Vector3(56f, 12f, -94f),
            new Vector3(6f, 12f, -66f),
            new Vector3(-30f, 14f, -118f),
            new Vector3(-58f, 15f, -104f),
            new Vector3(-88f, 15f, -88f),
            new Vector3(-62f, 14f, -70f),
            new Vector3(-32f, 14f, -54f),
            new Vector3(12f, 12f, -42f),
            new Vector3(50f, 12f, -46f),
            new Vector3(84f, 11f, -60f),
            new Vector3(92f, 11f, -90f),
            new Vector3(80f, 12f, -120f),
            new Vector3(63f, 12f, -112f),
            new Vector3(30f, 13f, -117f),
            new Vector3(-24f, 15f, -107f),
            new Vector3(-46f, 15f, -124f),
            new Vector3(-80f, 15f, -116f),
            new Vector3(-110f, 16f, -100f)
        };

        struct PlotZone
        {
            public Vector3 center;
            public float radius;
        }

        [MenuItem("Tools/Latar Belakang/13. Setup Area Beras", false, 13)]
        public static void Setup()
        {
            EnsureFolder(MATERIAL_DIR);

            Sprite iconSprite;
            Texture2D iconTexture;
            ConfigureIcon(out iconSprite, out iconTexture);

            var manager = GameObject.Find(MANAGER_ROOT);
            if (manager == null) manager = new GameObject(MANAGER_ROOT);

            var collection = manager.GetComponent<RiceCollection>();
            if (collection == null) collection = manager.AddComponent<RiceCollection>();

            var hud = manager.GetComponent<RiceHUD>();
            if (hud == null) hud = manager.AddComponent<RiceHUD>();
            hud.icon = iconTexture;
            hud.collection = collection;

            var zones = CollectPlotZones();

            var oldArea = GameObject.Find(AREA_ROOT);
            if (oldArea != null) Object.DestroyImmediate(oldArea);

            // Prefab karung lama tidak dipakai lagi.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SACK_PREFAB) != null)
                AssetDatabase.DeleteAsset(SACK_PREFAB);

            var areaRoot = new GameObject(AREA_ROOT);
            var ringMaterial = MakeMaterial(MATERIAL_DIR + "/M_Beras_Ring.mat",
                Color.white, 0f, 0f, "Sprites/Default");

            for (int i = 0; i < zones.Count; i++)
            {
                var zone = new GameObject(string.Format("Zona_Beras_{0:000}", i + 1));
                zone.transform.SetParent(areaRoot.transform, false);

                Vector3 position = zones[i].center;
                position.y = GroundY(position, position.y);
                zone.transform.position = position + Vector3.up * 0.02f;

                float radius = zones[i].radius;

                var area = zone.AddComponent<RiceCollectArea>();
                area.radius = radius;
                area.cooldown = AreaCooldown;
                area.amount = 1;

                var ringGo = new GameObject("Ring");
                ringGo.transform.SetParent(zone.transform, false);
                var ring = ringGo.AddComponent<LineRenderer>();
                ring.useWorldSpace = false;
                ring.loop = true;
                ring.positionCount = 48;
                ring.startWidth = 0.22f;
                ring.endWidth = 0.22f;
                ring.numCornerVertices = 2;
                ring.numCapVertices = 2;
                ring.sharedMaterial = ringMaterial;
                ring.startColor = new Color(1f, 0.82f, 0.15f, 1f);
                ring.endColor = new Color(1f, 0.82f, 0.15f, 1f);
                ring.shadowCastingMode = ShadowCastingMode.Off;
                ring.receiveShadows = false;

                for (int p = 0; p < ring.positionCount; p++)
                {
                    float angle = Mathf.PI * 2f * p / ring.positionCount;
                    ring.SetPosition(p, new Vector3(
                        Mathf.Cos(angle) * radius,
                        0.07f,
                        Mathf.Sin(angle) * radius));
                }

                area.ring = ring;

                var iconGo = new GameObject("Icon_Beras");
                iconGo.transform.SetParent(zone.transform, false);
                iconGo.transform.localPosition = new Vector3(0f, 3.8f, 0f);
                iconGo.transform.localScale = Vector3.one * 0.16f;

                var spriteRenderer = iconGo.AddComponent<SpriteRenderer>();
                spriteRenderer.sprite = iconSprite;
                spriteRenderer.shadowCastingMode = ShadowCastingMode.Off;
                spriteRenderer.receiveShadows = false;

                area.icon = iconGo.transform;
            }

            var visibility = areaRoot.AddComponent<RiceAreaVisibility>();
            visibility.ringDistance = 90f;
            visibility.iconDistance = 55f;
            visibility.updateInterval = 0.5f;

            AddSmoothLook();
            AddRiceCollector(collection);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log(string.Format(
                "[LatarBelakang] Area beras dibuat: {0} zona (satu per petak), +1 karung per masuk, " +
                "cooldown {1}s, radius {2}-{3}m, max {4}.",
                zones.Count, AreaCooldown, MinRadius, MaxRadius, RiceCollection.MaxKarung));
        }

        /// <summary>
        /// Membaca pulau-pulau mesh petak sawah dan mengubahnya menjadi zona.
        /// Satu pulau = satu petak, jadi setiap kotak sawah mendapat satu area beras.
        /// </summary>
        static List<PlotZone> CollectPlotZones()
        {
            var zones = new List<PlotZone>();

            if (CollectPlotZonesFromMesh(PLOT_MESH_PATH, zones))
                return ApplySpacing(zones);

            zones.Clear();
            if (CollectPlotZonesFromMesh(PLOT_MESH_FALLBACK, zones))
                return ApplySpacing(zones);

            zones.Clear();
            for (int i = 0; i < AreaCenters.Length; i++)
            {
                zones.Add(new PlotZone
                {
                    center = AreaCenters[i],
                    radius = AreaRadius
                });
            }

            return ApplySpacing(zones);
        }

        static bool CollectPlotZonesFromMesh(string path, List<PlotZone> zones)
        {
            var plotObject = GameObject.Find(path);
            if (plotObject == null) return false;

            var filter = plotObject.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null || !mesh.isReadable) return false;

            var vertices = mesh.vertices;
            if (vertices.Length == 0) return false;

            int[] parent = new int[vertices.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;

            int Find(int index)
            {
                while (parent[index] != index)
                {
                    parent[index] = parent[parent[index]];
                    index = parent[index];
                }
                return index;
            }

            void Union(int a, int b)
            {
                a = Find(a);
                b = Find(b);
                if (a != b) parent[b] = a;
            }

            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var indices = mesh.GetTriangles(s);
                for (int t = 0; t < indices.Length; t += 3)
                {
                    Union(indices[t], indices[t + 1]);
                    Union(indices[t + 1], indices[t + 2]);
                }
            }

            var components = new Dictionary<int, List<Vector3>>();
            var plotTransform = plotObject.transform;

            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var indices = mesh.GetTriangles(s);
                for (int t = 0; t < indices.Length; t += 3)
                {
                    int root = Find(indices[t]);
                    List<Vector3> triangles;
                    if (!components.TryGetValue(root, out triangles))
                    {
                        triangles = new List<Vector3>();
                        components.Add(root, triangles);
                    }

                    triangles.Add(plotTransform.TransformPoint(vertices[indices[t]]));
                    triangles.Add(plotTransform.TransformPoint(vertices[indices[t + 1]]));
                    triangles.Add(plotTransform.TransformPoint(vertices[indices[t + 2]]));
                }
            }

            foreach (var pair in components)
            {
                var triangles = pair.Value;
                if (triangles.Count < 3) continue;

                var min = triangles[0];
                var max = triangles[0];
                for (int i = 1; i < triangles.Count; i++)
                {
                    min = Vector3.Min(min, triangles[i]);
                    max = Vector3.Max(max, triangles[i]);
                }

                var size = max - min;
                if (size.x < 4f || size.z < 4f) continue;

                // Pusat bounding box adalah tengah petak. Jangan memakai
                // pusat segitiga: mesh petak berupa dinding/tepi, sehingga
                // pusat segitiga bisa jatuh di jalan atau pematang.
                Vector3 center = (min + max) * 0.5f;
                float radius = Mathf.Clamp(
                    Mathf.Min(size.x, size.z) * 0.22f, MinRadius, MaxRadius);

                zones.Add(new PlotZone { center = center, radius = radius });
            }

            Debug.Log(string.Format("[RiceArea] Mesh {0}: komponen={1}, kandidat zona={2}.",
                path, components.Count, zones.Count));

            // Urutan utara -> selatan lalu barat -> timur agar nama zona stabil.
            zones.Sort(delegate(PlotZone a, PlotZone b)
            {
                int byZ = b.center.z.CompareTo(a.center.z);
                if (byZ != 0) return byZ;
                return a.center.x.CompareTo(b.center.x);
            });

            return zones.Count > 0;
        }

        static List<PlotZone> ApplySpacing(List<PlotZone> candidates)
        {
            var sorted = new List<PlotZone>(candidates);
            sorted.Sort(delegate(PlotZone a, PlotZone b)
            {
                return b.radius.CompareTo(a.radius);
            });

            Debug.Log(string.Format("[RiceArea] ApplySpacing: kandidat={0}", sorted.Count));

            var accepted = new List<PlotZone>();
            for (int i = 0; i < sorted.Count; i++)
            {
                var zone = sorted[i];
                float radius = zone.radius;

                for (int j = 0; j < accepted.Count; j++)
                {
                    float dx = zone.center.x - accepted[j].center.x;
                    float dz = zone.center.z - accepted[j].center.z;
                    float distance = Mathf.Sqrt(dx * dx + dz * dz);

                    if (distance < MinZoneDistance)
                    {
                        radius = 0f;
                        break;
                    }

                    radius = Mathf.Min(radius, distance - accepted[j].radius - OverlapGap);
                }

                if (radius < MinRadius) continue;

                accepted.Add(new PlotZone
                {
                    center = zone.center,
                    radius = radius
                });
            }

            accepted.Sort(delegate(PlotZone a, PlotZone b)
            {
                int byZ = b.center.z.CompareTo(a.center.z);
                if (byZ != 0) return byZ;
                return a.center.x.CompareTo(b.center.x);
            });

            Debug.Log(string.Format("[RiceArea] ApplySpacing: diterima={0}", accepted.Count));

            return accepted;
        }

        static void ConfigureIcon(out Sprite sprite, out Texture2D texture)
        {
            AssetDatabase.ImportAsset(ICON_PATH);

            var importer = AssetImporter.GetAtPath(ICON_PATH) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 512;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }

            sprite = null;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ICON_PATH))
            {
                sprite = asset as Sprite;
                if (sprite != null) break;
            }

            texture = sprite != null ? sprite.texture : AssetDatabase.LoadAssetAtPath<Texture2D>(ICON_PATH);
        }

        static void AddSmoothLook()
        {
            var player = GameObject.Find("Player_VR");
            if (player == null) return;

            var cam = player.GetComponentInChildren<Camera>(true);
            if (cam == null) return;

            var look = player.GetComponent<SmoothLookController>();
            if (look == null) look = player.AddComponent<SmoothLookController>();

            look.input = player.GetComponent<PlayerInputReader>();
            look.viewPivot = cam.transform.parent;

            EditorUtility.SetDirty(look);
            if (PrefabUtility.IsPartOfPrefabInstance(player))
                PrefabUtility.ApplyPrefabInstance(player, InteractionMode.AutomatedAction);
        }

        static void AddRiceCollector(RiceCollection collection)
        {
            var tractor = GameObject.Find("KTR_Traktor");
            if (tractor == null) return;

            var collector = tractor.GetComponent<RiceCollector>();
            if (collector == null) collector = tractor.AddComponent<RiceCollector>();

            collector.collection = collection;
            collector.ride = tractor.GetComponent<TractorRideSystem>();
            collector.tractor = tractor.GetComponent<TractorController>();

            EditorUtility.SetDirty(collector);
            if (PrefabUtility.IsPartOfPrefabInstance(tractor))
                PrefabUtility.ApplyPrefabInstance(tractor, InteractionMode.AutomatedAction);
        }

        static float GroundY(Vector3 point, float fallback)
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            int mask = groundLayer >= 0 ? 1 << groundLayer : ~0;

            RaycastHit hit;
            if (Physics.Raycast(point + Vector3.up * 80f, Vector3.down, out hit, 160f,
                    mask, QueryTriggerInteraction.Ignore))
                return hit.point.y;

            return fallback;
        }

        static Material MakeMaterial(string path, Color color, float metallic, float smoothness, string shaderName)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find(shaderName);
                if (shader == null) shader = Shader.Find("Unlit/Color");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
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
