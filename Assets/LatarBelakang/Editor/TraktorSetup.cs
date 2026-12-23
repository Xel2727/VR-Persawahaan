using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Import traktor dari FBX, buat prefab, dan pasang di scene.
    /// Menu: Tools > Latar Belakang > 12. Pasang Traktor
    /// </summary>
    public static class TraktorSetup
    {
        const string FBX_PATH = "Assets/LatarBelakang/Models/Traktor/KTR_Traktor.fbx";
        const string TEXTURE_PATH = "Assets/LatarBelakang/Textures/Traktor/T_Traktor_Atlas_512.png";
        const string MATERIAL_DIR = "Assets/LatarBelakang/Materials/Traktor";
        const string MATERIAL_PATH = MATERIAL_DIR + "/M_Traktor.mat";
        const string PREFAB_PATH = "Assets/LatarBelakang/Prefabs/KTR_Traktor.prefab";
        const string PLAYER_PREFAB = "Assets/LatarBelakang/Prefabs/Player_VR.prefab";

        [MenuItem("Tools/Latar Belakang/12. Pasang Traktor", false, 12)]
        public static void Setup()
        {
            EnsureFolder(MATERIAL_DIR);
            ConfigureImporter();
            ConfigureTexture();
            var material = CreateMaterial();

            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_PATH);
            if (modelAsset == null)
            {
                Debug.LogError("[LatarBelakang] FBX traktor tidak ditemukan: " + FBX_PATH);
                return;
            }

            var old = GameObject.Find("KTR_Traktor");
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject("KTR_Traktor");

            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "Model";
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            model.transform.localScale = Vector3.one * 2f;

            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = material;
                renderer.sharedMaterials = mats;
            }

            var cc = root.AddComponent<CharacterController>();
            cc.height = 2.2f;
            cc.radius = 0.9f;
            cc.center = new Vector3(0f, 1.1f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.45f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;

            var controllerPath = "Assets/LatarBelakang/Animations/Traktor/Traktor.controller";
            EnsureFolder("Assets/LatarBelakang/Animations/Traktor");

            var animatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (animatorController == null)
                animatorController = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            var stateMachine = animatorController.layers[0].stateMachine;
            var oldStates = new List<AnimatorState>();
            foreach (var child in stateMachine.states) oldStates.Add(child.state);
            foreach (var state in oldStates) stateMachine.RemoveState(state);

            var clips = LoadClips();
            var idleClip = FindClip(clips, "KTR_Idle");
            var driveClip = FindClip(clips, "KTR_Drive");
            var tillingClip = FindClip(clips, "KTR_Tilling");

            var idleState = stateMachine.AddState("Idle");
            idleState.motion = idleClip;
            var driveState = stateMachine.AddState("Drive");
            driveState.motion = driveClip;
            var tillingState = stateMachine.AddState("Tilling");
            tillingState.motion = tillingClip;
            stateMachine.defaultState = idleState;

            EditorUtility.SetDirty(animatorController);
            AssetDatabase.SaveAssets();

            foreach (var animation in model.GetComponentsInChildren<Animation>(true))
                Object.DestroyImmediate(animation);

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;

            if (idleClip == null || driveClip == null || tillingClip == null)
                Debug.LogWarning("[LatarBelakang] Sebagian clip traktor tidak ditemukan.");

            var controller = root.AddComponent<TractorController>();
            controller.animator = animator;
            controller.input = Object.FindObjectOfType<PlayerInputReader>();

            var anchor = new GameObject("RideAnchor");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = new Vector3(0f, 0f, -2.3f);

            var ride = root.AddComponent<TractorRideSystem>();
            ride.tractor = controller;
            ride.input = controller.input;
            ride.rideAnchor = anchor.transform;

            var riceCollector = root.AddComponent<RiceCollector>();
            riceCollector.ride = ride;
            riceCollector.tractor = controller;

            var promptGo = new GameObject("Prompt");
            promptGo.transform.SetParent(root.transform, false);
            var text = promptGo.AddComponent<TextMesh>();
            text.text = "X / Square : Kendarai";
            text.fontSize = 48;
            text.characterSize = 0.022f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(1f, 0.90f, 0.30f);
            var prompt = promptGo.AddComponent<TractorPrompt>();
            prompt.ride = ride;
            prompt.label = text;
            prompt.localOffset = new Vector3(0f, 3.2f, -0.8f);

            // Tempatkan di dekat spawn, menghadap ke sawah (+Z).
            var spawn = GameObject.Find("SpawnPoint");
            Vector3 position = spawn != null
                ? spawn.transform.position + new Vector3(4f, 0f, 8f)
                : new Vector3(4f, 14f, -132f);

            RaycastHit hit;
            if (Physics.Raycast(position + Vector3.up * 50f, Vector3.down, out hit, 120f,
                    ~0, QueryTriggerInteraction.Ignore))
            {
                position = hit.point + Vector3.up * 0.05f;
            }

            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            AddCangkulToPlayer();

            PrefabUtility.SaveAsPrefabAssetAndConnect(root, PREFAB_PATH, InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log(string.Format(
                "[LatarBelakang] Traktor dipasang di {0}. Animasi: {1}. Prefab: {2}",
                position, clips != null ? clips.Count.ToString() + " clip" : "tidak ada",
                PREFAB_PATH));
        }

        static void ConfigureImporter()
        {
            var importer = AssetImporter.GetAtPath(FBX_PATH) as ModelImporter;
            if (importer == null) return;

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.SaveAndReimport();
            AssetDatabase.Refresh();
        }

        static void ConfigureTexture()
        {
            var importer = AssetImporter.GetAtPath(TEXTURE_PATH) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
        }

        static Material CreateMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, MATERIAL_PATH);
            }

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXTURE_PATH);
            material.mainTexture = texture;
            material.color = Color.white;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.22f);
            EditorUtility.SetDirty(material);

            return material;
        }

        static AnimationClip FindClip(List<AnimationClip> clips, string name)
        {
            foreach (var clip in clips)
                if (CleanClipName(clip.name) == name) return clip;
            return null;
        }

        static List<AnimationClip> LoadClips()
        {
            var result = new List<AnimationClip>();
            var assets = AssetDatabase.LoadAllAssetsAtPath(FBX_PATH);
            foreach (var asset in assets)
            {
                var clip = asset as AnimationClip;
                if (clip == null) continue;
                if (clip.name.StartsWith("__preview__")) continue;
                if (result.Exists(c => CleanClipName(c.name) == CleanClipName(clip.name))) continue;
                result.Add(clip);
            }
            return result;
        }

        static string CleanClipName(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            if (name.StartsWith("__preview__")) return null;
            int index = name.LastIndexOf('|');
            return index >= 0 ? name.Substring(index + 1) : name;
        }

        static Transform FindTransform(Transform root, string name)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                if (tr.name == name) return tr;
            return null;
        }

        static void AddCangkulToPlayer()
        {
            var player = GameObject.Find("Player_VR");
            if (player == null)
            {
                Debug.LogWarning("[LatarBelakang] Player_VR tidak ditemukan; cangkul POV belum dipasang.");
                return;
            }

            var cam = player.GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                for (int i = cam.transform.childCount - 1; i >= 0; i--)
                {
                    var child = cam.transform.GetChild(i);
                    if (child.name == "Cangkul_Root")
                        Object.DestroyImmediate(child.gameObject);
                }

                if (cam.GetComponent<CangkulViewmodel>() == null)
                    cam.gameObject.AddComponent<CangkulViewmodel>();
            }

            if (PrefabUtility.IsPartOfPrefabInstance(player))
                PrefabUtility.ApplyPrefabInstance(player, InteractionMode.AutomatedAction);
            else
                PrefabUtility.SaveAsPrefabAsset(player, PLAYER_PREFAB);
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
