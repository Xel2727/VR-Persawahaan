using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Membuat player first-person VR (OpenXR) + fallback keyboard untuk uji di Editor.
    /// Menu: Tools > Latar Belakang > 6. Buat Player VR
    /// </summary>
    public static class VrPlayerSetup
    {
        const string ROOT = "Assets/LatarBelakang";
        const string PREFABS = ROOT + "/Prefabs";
        const string PREFAB_PATH = PREFABS + "/Player_VR.prefab";
        const string XR_FOLDER = "Assets/XR";

        [MenuItem("Tools/Latar Belakang/6. Buat Player VR", false, 6)]
        public static void CreatePlayer()
        {
            LatarBelakangSetup.EnsureLayer("Player", 11);
            SetupXR();
            BuildRig();
        }

        /// <summary>
        /// Pasang komponen input baru ke Player_VR yang sudah ada tanpa membangun ulang rig.
        /// Aman dijalankan berulang.
        /// </summary>
        [MenuItem("Tools/Latar Belakang/8. Terapkan Kontrol Gamepad", false, 8)]
        public static void ApplyGamepadControls()
        {
            var root = GameObject.Find("Player_VR");
            if (root == null)
            {
                Debug.LogWarning("[LatarBelakang] Player_VR tidak ditemukan di scene aktif.");
                return;
            }

            var cam = root.GetComponentInChildren<Camera>(true);
            Transform head = cam != null ? cam.transform : null;

            if (cam != null)
            {
                cam.fieldOfView = 60f;
                var tracker = cam.GetComponent<VRHeadTracker>();
                if (tracker != null)
                {
                    tracker.applyPosition = false;
                    tracker.applyRotation = true;
                }

                var gyro = cam.GetComponent<GyroLook>();
                if (gyro == null) gyro = cam.gameObject.AddComponent<GyroLook>();
                gyro.forceGyro = true;
                gyro.disableXrHeadTracker = true;
                gyro.disableSmoothLook = true;
                gyro.moveRelativeToHead = true;
            }

            var bridge = root.GetComponent<CardboardBridge>();
            if (bridge != null)
            {
                bridge.scanDeviceParamsOnStart = false;
                bridge.recenterOnStart = true;
            }

            var input = root.GetComponent<PlayerInputReader>();
            if (input == null) input = root.AddComponent<PlayerInputReader>();

            var hud = root.GetComponent<InputDebugHUD>();
            if (hud == null) hud = root.AddComponent<InputDebugHUD>();
            hud.visibleOnStart = false;

            var locomotion = root.GetComponent<VRPlayerLocomotion>();
            if (locomotion != null) locomotion.head = head;

            var desktop = root.GetComponent<DesktopPlayerFallback>();
            if (desktop != null) desktop.head = head;

            EditorUtility.SetDirty(input);
            EditorUtility.SetDirty(hud);
            if (locomotion != null) EditorUtility.SetDirty(locomotion);
            if (desktop != null) EditorUtility.SetDirty(desktop);

            if (PrefabUtility.IsPartOfPrefabInstance(root))
                PrefabUtility.ApplyPrefabInstance(root, InteractionMode.AutomatedAction);
            else
                PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log("[LatarBelakang] Kontrol gamepad diterapkan ke Player_VR. " +
                      "Stick kiri = gerak, stick kanan = snap turn, A/Cross = lompat, LB/LT = sprint.");
        }

        // ---------------------------------------------------------------- XR settings

        static void SetupXR()
        {
            try
            {
                XRGeneralSettingsPerBuildTarget buildTargetSettings = null;
                EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out buildTargetSettings);

                if (buildTargetSettings == null)
                {
                    buildTargetSettings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    if (!AssetDatabase.IsValidFolder(XR_FOLDER))
                        AssetDatabase.CreateFolder("Assets", "XR");
                    AssetDatabase.CreateAsset(buildTargetSettings, XR_FOLDER + "/XRGeneralSettings.asset");
                    EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, buildTargetSettings, true);
                }

                var general = buildTargetSettings.SettingsForBuildTarget(BuildTargetGroup.Standalone);
                if (general == null)
                {
                    general = ScriptableObject.CreateInstance<XRGeneralSettings>();
                    general.name = "Standalone Settings";
                    buildTargetSettings.SetSettingsForBuildTarget(BuildTargetGroup.Standalone, general);
                    AssetDatabase.AddObjectToAsset(general, buildTargetSettings);
                }

                if (general.Manager == null)
                {
                    var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                    manager.name = "Standalone Providers";
                    general.Manager = manager;
                    AssetDatabase.AddObjectToAsset(manager, buildTargetSettings);
                }

                general.InitManagerOnStart = true;
                EditorUtility.SetDirty(general);

                bool ok = XRPackageMetadataStore.AssignLoader(general.Manager,
                    "UnityEngine.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Standalone);

                // refresh daftar feature OpenXR (butuh paket selesai diimpor)
                FeatureHelpers.RefreshFeatures(BuildTargetGroup.Standalone);

                var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
                int enabledCount = 0;
                if (settings != null)
                {
                    foreach (var feature in settings.GetFeatures<OpenXRFeature>())
                    {
                        if (feature == null) continue;
                        string typeName = feature.GetType().Name;
                        if (typeName.IndexOf("ControllerProfile", System.StringComparison.Ordinal) >= 0)
                        {
                            feature.enabled = true;
                            enabledCount++;
                        }
                    }
                    EditorUtility.SetDirty(settings);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log(string.Format("[LatarBelakang] XR setup: loader OpenXR={0}, interaction profile aktif={1}",
                    ok, enabledCount));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[LatarBelakang] Setup XR gagal (paket XR mungkin belum selesai diimpor): " + e.Message);
            }
        }

        // ---------------------------------------------------------------- rig

        static void BuildRig()
        {
            int playerLayer = Mathf.Max(0, LayerMask.NameToLayer("Player"));

            var old = GameObject.Find("Player_VR");
            if (old != null) Object.DestroyImmediate(old);

            var spawn = GameObject.Find("SpawnPoint");
            Vector3 spawnPos = spawn != null ? spawn.transform.position : new Vector3(0f, 14.1f, -140f);

            var root = new GameObject("Player_VR");
            root.layer = playerLayer;
            root.transform.position = spawnPos;

            // badan player 2x tinggi normal (POV mata di 3.3 m)
            var cc = root.AddComponent<CharacterController>();
            cc.height = 3.6f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 1.8f, 0f);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.03f;
            cc.minMoveDistance = 0f;

            var camOffset = new GameObject("CameraOffset");
            camOffset.layer = playerLayer;
            camOffset.transform.SetParent(root.transform, false);
            // offset tinggi (m): kamera + tangan naik bersama -> POV mata ~3.3 m di VR
            camOffset.transform.localPosition = new Vector3(0f, 1.65f, 0f);

            // pakai kamera yang sudah ada supaya setting & tag tetap
            var camGo = GameObject.Find("Main Camera");
            if (camGo == null)
            {
                camGo = new GameObject("Main Camera");
                camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
            }
            camGo.transform.SetParent(camOffset.transform, false);
            // DesktopPlayerFallback menimpa ke eyeHeight (3.3 m) saat tanpa headset
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            camGo.transform.localRotation = Quaternion.identity;
            camGo.layer = playerLayer;

            var cam = camGo.GetComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 4000f;
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = false;
            cam.allowMSAA = true;

            if (camGo.GetComponent<AudioListener>() == null) camGo.AddComponent<AudioListener>();

            var headTracker = camGo.GetComponent<VRHeadTracker>();
            if (headTracker == null) headTracker = camGo.AddComponent<VRHeadTracker>();
            headTracker.applyPosition = false;
            headTracker.applyRotation = true;

            var gyroLook = camGo.GetComponent<GyroLook>();
            if (gyroLook == null) gyroLook = camGo.AddComponent<GyroLook>();
            gyroLook.forceGyro = true;
            gyroLook.disableXrHeadTracker = true;
            gyroLook.disableSmoothLook = true;
            gyroLook.moveRelativeToHead = true;

            if (camGo.GetComponent<CangkulViewmodel>() == null) camGo.AddComponent<CangkulViewmodel>();

            var head = camGo.transform;

            // Satu pintu input: gamepad, controller XR, dan keyboard.
            root.AddComponent<PlayerInputReader>();

            // Stick kanan untuk melihat sekitar dengan halus.
            var smoothLook = root.AddComponent<SmoothLookController>();
            smoothLook.input = root.GetComponent<PlayerInputReader>();
            smoothLook.viewPivot = camOffset.transform;

            var locomotion = root.AddComponent<VRPlayerLocomotion>();
            locomotion.head = head;
            locomotion.walkSpeed = 4.8f;
            locomotion.sprintSpeed = 8.4f;
            locomotion.gravity = -24f;
            locomotion.jumpHeight = 1.8f;

            var desktop = root.AddComponent<DesktopPlayerFallback>();
            desktop.head = head;
            desktop.eyeHeight = 3.3f;
            desktop.walkSpeed = 8f;
            desktop.runSpeed = 15f;
            desktop.gravity = -24f;
            desktop.jumpHeight = 1.8f;

            var groundCheck = root.AddComponent<GroundCheck>();
            groundCheck.rayLength = 1.2f;

            var fall = root.AddComponent<FallRespawn>();
            fall.killY = -40f;
            fall.spawnPoint = spawn != null ? spawn.transform : null;
            fall.spawnPosition = spawnPos;

            var spawner = root.AddComponent<PlayerSpawnOnGround>();
            spawner.spawnPoint = spawn != null ? spawn.transform : null;

            // Overlay diagnosa input (F1 untuk sembunyikan).
            var debugHud = root.AddComponent<InputDebugHUD>();
            debugHud.visibleOnStart = false;

            // Jembatan Cardboard (aktif hanya saat build Android).
            var bridge = root.AddComponent<CardboardBridge>();
            bridge.scanDeviceParamsOnStart = false;
            bridge.recenterOnStart = true;

            CreateHand("LeftHand", XRNode.LeftHand, camOffset.transform, playerLayer);
            CreateHand("RightHand", XRNode.RightHand, camOffset.transform, playerLayer);

            // prefab
            if (!AssetDatabase.IsValidFolder(PREFABS)) AssetDatabase.CreateFolder(ROOT, "Prefabs");
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, PREFAB_PATH, InteractionMode.AutomatedAction);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log(string.Format("[LatarBelakang] Player VR dibuat di {0} (prefab: {1})", spawnPos, PREFAB_PATH));
        }

        static void CreateHand(string name, XRNode node, Transform parent, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Visual";
            visual.layer = layer;
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.06f, 0.04f, 0.12f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());

            var renderer = visual.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                var mat = new Material(Shader.Find("Standard"));
                mat.color = node == XRNode.LeftHand ? new Color(0.25f, 0.55f, 1f) : new Color(1f, 0.45f, 0.25f);
                mat.SetFloat("_Glossiness", 0.2f);
                renderer.sharedMaterial = mat;
            }

            var tracker = go.AddComponent<VRHandTracker>();
            tracker.node = node;
        }
    }
}
