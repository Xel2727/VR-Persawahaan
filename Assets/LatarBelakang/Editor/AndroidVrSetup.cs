using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Menyiapkan proyek untuk build Android + Google Cardboard.
    /// Menu: Tools > Latar Belakang > 9. Setup Android Cardboard
    ///
    /// Catatan: Android Build Support (SDK/NDK/OpenJDK) harus sudah di-install
    /// lewat Unity Hub sebelum build bisa dilakukan.
    /// </summary>
    public static class AndroidVrSetup
    {
        const string SCENE_PATH = "Assets/Scenes/SampleScene.unity";
        const string XR_FOLDER = "Assets/XR";
        const string PREFAB_PATH = "Assets/LatarBelakang/Prefabs/Player_VR.prefab";
        const string CARDBOARD_LOADER = "Google.XR.Cardboard.XRLoader";
        const string OPENXR_LOADER = "UnityEngine.XR.OpenXR.OpenXRLoader";

        [MenuItem("Tools/Latar Belakang/9. Setup Android Cardboard", false, 9)]
        public static void Setup()
        {
            SetupAndroidXR();
            ApplyPlayerSettings();
            ApplyPlayerComponents();
            SetupBuildScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[LatarBelakang] Setup Android Cardboard selesai.\n" +
                      "- XR Android: Cardboard (OpenXR dimatikan untuk Android)\n" +
                      "- Landscape, API 26/35, IL2CPP, ARM64, OpenGLES3\n" +
                      "- Gradle dependency disuntik saat build oleh AndroidGradlePostProcessor\n" +
                      "- Build scene: " + SCENE_PATH);
        }

        // ---------------------------------------------------------------- XR

        static void SetupAndroidXR()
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

            var general = buildTargetSettings.SettingsForBuildTarget(BuildTargetGroup.Android);
            if (general == null)
            {
                general = ScriptableObject.CreateInstance<XRGeneralSettings>();
                general.name = "Android Settings";
                buildTargetSettings.SetSettingsForBuildTarget(BuildTargetGroup.Android, general);
                AssetDatabase.AddObjectToAsset(general, buildTargetSettings);
            }

            if (general.Manager == null)
            {
                var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                manager.name = "Android Providers";
                general.Manager = manager;
                AssetDatabase.AddObjectToAsset(manager, buildTargetSettings);
            }

            general.InitManagerOnStart = true;
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(buildTargetSettings);
            AssetDatabase.SaveAssets();

            bool removedOpenXR = XRPackageMetadataStore.RemoveLoader(
                general.Manager, OPENXR_LOADER, BuildTargetGroup.Android);

            bool assignedCardboard = XRPackageMetadataStore.AssignLoader(
                general.Manager, CARDBOARD_LOADER, BuildTargetGroup.Android);

            EditorUtility.SetDirty(general.Manager);
            AssetDatabase.SaveAssets();

            Debug.Log(string.Format(
                "[LatarBelakang] XR Android: Cardboard={0}, OpenXR dihapus={1}. " +
                "Kalau Cardboard=false, aktifkan manual di Project Settings > XR Plug-in Management > Android.",
                assignedCardboard, removedOpenXR));
        }

        // ---------------------------------------------------------------- Player Settings

        static void ApplyPlayerSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.minifyDebug = false;
            PlayerSettings.Android.minifyRelease = false;
            PlayerSettings.Android.useAPKExpansionFiles = false;
            PlayerSettings.Android.bundleVersionCode = 1;

            // Jangan timpa bundle id yang sudah diisi manual.
            string currentId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (string.IsNullOrEmpty(currentId) || currentId == "com.DefaultCompany.RTRM")
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.rtrm.persawahan");

            Debug.Log("[LatarBelakang] Player Settings Android diterapkan.");
        }

        // ---------------------------------------------------------------- komponen player

        static void ApplyPlayerComponents()
        {
            var root = GameObject.Find("Player_VR");
            if (root == null)
            {
                Debug.LogWarning("[LatarBelakang] Player_VR tidak ditemukan; komponen CardboardBridge belum dipasang.");
                return;
            }

            var bridge = root.GetComponent<CardboardBridge>();
            if (bridge == null) bridge = root.AddComponent<CardboardBridge>();
            bridge.scanDeviceParamsOnStart = false;
            bridge.recenterOnStart = true;

            var cam = root.GetComponentInChildren<Camera>(true);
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

            if (root.GetComponent<PlayerInputReader>() == null)
                root.AddComponent<PlayerInputReader>();

            if (root.GetComponent<InputDebugHUD>() == null)
                root.AddComponent<InputDebugHUD>();

            EditorUtility.SetDirty(bridge);

            if (PrefabUtility.IsPartOfPrefabInstance(root))
                PrefabUtility.ApplyPrefabInstance(root, InteractionMode.AutomatedAction);
            else
                PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log("[LatarBelakang] CardboardBridge + input dipasang ke Player_VR.");
        }

        static void SetupBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;

            foreach (var scene in scenes)
            {
                if (scene.path == SCENE_PATH)
                {
                    scene.enabled = true;
                    found = true;
                    break;
                }
            }

            if (!found)
                scenes.Insert(0, new EditorBuildSettingsScene(SCENE_PATH, true));

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------------------------------------------------------------- build

        [MenuItem("Tools/Latar Belakang/10. Build APK Android", false, 10)]
        public static void BuildApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog(
                    "Android Build Support belum terpasang",
                    "Install 'Android Build Support' + 'Android SDK & NDK Tools' + 'OpenJDK' " +
                    "untuk Unity 2021.3.45f2 lewat Unity Hub, lalu jalankan menu ini lagi.",
                    "OK");
                return;
            }

            Setup();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(
                        BuildTargetGroup.Android, BuildTarget.Android))
                {
                    Debug.LogError("[LatarBelakang] Gagal switch ke Android.");
                    return;
                }
            }

            if (!AssetDatabase.IsValidFolder("Assets/Builds") && !Directory.Exists("Builds"))
                Directory.CreateDirectory("Builds");

            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SCENE_PATH },
                locationPathName = "Builds/RTRM_VR.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log(string.Format(
                    "[LatarBelakang] Build APK sukses: {0} ({1:F1} MB)",
                    options.locationPathName,
                    report.summary.totalSize / (1024f * 1024f)));
            }
            else
            {
                Debug.LogError("[LatarBelakang] Build APK gagal: " + report.summary.result);
            }
        }
    }
}
