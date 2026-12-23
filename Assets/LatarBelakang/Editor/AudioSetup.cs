using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Import backsound + SFX, lalu pasang AudioSource di scene dan traktor.
    /// Menu: Tools > Latar Belakang > 16. Pasang Backsound & SFX
    /// </summary>
    public static class AudioSetup
    {
        const string MUSIC = "Assets/Backsound/soundtrack/Oh Minahasa _ Duo Kolintang Kayu _ Dwiki Dharmawan - Ferdinand Soputan - (320 Kbps) (1).mp3";
        const string CHICKEN = "Assets/Backsound/Ayam/soumages-chiken-sound-370337.mp3";
        const string COW_1 = "Assets/Backsound/Sapi/Cow_idle1.ogg";
        const string COW_3 = "Assets/Backsound/Sapi/Cow_idle3.ogg";
        const string EAGLE = "Assets/Backsound/Elang/koiroylers-eagle-355831.mp3";
        const string TRACTOR_IDLE = "Assets/Backsound/Traktor/idle.mp3";
        const string TRACTOR_GAS = "Assets/Backsound/Traktor/Gas.mp3";
        const string TRACTOR_START = "Assets/Backsound/Traktor/start_engine.mp3";
        const string VILLAGER = "Assets/Backsound/Warga/idle1.mp3";
        const string TRACTOR_PREFAB = "Assets/LatarBelakang/Prefabs/KTR_Traktor.prefab";

        [MenuItem("Tools/Latar Belakang/16. Pasang Backsound & SFX", false, 16)]
        public static void Setup()
        {
            ConfigureAudio(MUSIC, AudioClipLoadType.Streaming, false, false, true, 0.70f);
            ConfigureAudio(CHICKEN, AudioClipLoadType.DecompressOnLoad, true, true, false, 0.70f);
            ConfigureAudio(COW_1, AudioClipLoadType.DecompressOnLoad, true, true, false, 0.70f);
            ConfigureAudio(COW_3, AudioClipLoadType.DecompressOnLoad, true, true, false, 0.70f);
            ConfigureAudio(EAGLE, AudioClipLoadType.DecompressOnLoad, true, true, false, 0.70f);
            ConfigureAudio(VILLAGER, AudioClipLoadType.DecompressOnLoad, true, true, false, 0.70f);
            ConfigureAudio(TRACTOR_IDLE, AudioClipLoadType.DecompressOnLoad, true, true, false, 0.70f);
            ConfigureAudio(TRACTOR_GAS, AudioClipLoadType.DecompressOnLoad, true, true, false, 0.70f);
            ConfigureAudio(TRACTOR_START, AudioClipLoadType.CompressedInMemory, true, true, false, 0.70f);

            var musicClip = LoadClip(MUSIC);
            var chicken = LoadClip(CHICKEN);
            var cow1 = LoadClip(COW_1);
            var cow3 = LoadClip(COW_3);
            var eagle = LoadClip(EAGLE);
            var villager = LoadClip(VILLAGER);
            var tractorIdle = LoadClip(TRACTOR_IDLE);
            var tractorGas = LoadClip(TRACTOR_GAS);
            var tractorStart = LoadClip(TRACTOR_START);

            SetupBacksound(musicClip);
            SetupAmbient(chicken, cow1, cow3, eagle, villager);
            SetupTractor(tractorIdle, tractorGas, tractorStart);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log("[LatarBelakang] Backsound & SFX dipasang.");
        }

        static void SetupBacksound(AudioClip music)
        {
            var go = GameObject.Find("Backsound");
            if (go == null) go = new GameObject("Backsound");

            var source = go.GetComponent<AudioSource>();
            if (source == null) source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;

            var controller = go.GetComponent<BacksoundController>();
            if (controller == null) controller = go.AddComponent<BacksoundController>();
            controller.clip = music;
            controller.volume = 0.32f;
            controller.fadeInTime = 1.5f;
            controller.duckFactor = 0.4f;

            EditorUtility.SetDirty(source);
            EditorUtility.SetDirty(controller);
        }

        static void SetupAmbient(AudioClip chicken, AudioClip cow1, AudioClip cow3,
            AudioClip eagle, AudioClip villager)
        {
            var go = GameObject.Find("Audio_Ambient");
            if (go == null) go = new GameObject("Audio_Ambient");

            var ambient = go.GetComponent<AmbientSfxController>();
            if (ambient == null) ambient = go.AddComponent<AmbientSfxController>();

            ambient.chickenClips = chicken != null ? new[] { chicken } : new AudioClip[0];
            ambient.cowClips = (cow1 != null || cow3 != null)
                ? new[] { cow1, cow3 }
                : new AudioClip[0];
            ambient.eagleClips = eagle != null ? new[] { eagle } : new AudioClip[0];
            ambient.villagerClips = villager != null ? new[] { villager } : new AudioClip[0];
            ambient.interval = new Vector2(4f, 9f);
            ambient.firstDelay = new Vector2(2f, 4f);
            ambient.chickenVolume = 0.28f;
            ambient.cowVolume = 0.30f;
            ambient.eagleVolume = 0.18f;
            ambient.villagerVolume = 0.22f;

            EditorUtility.SetDirty(ambient);
        }

        static void SetupTractor(AudioClip idle, AudioClip gas, AudioClip start)
        {
            var contents = PrefabUtility.LoadPrefabContents(TRACTOR_PREFAB);
            if (contents == null)
            {
                Debug.LogWarning("[LatarBelakang] Prefab traktor tidak ditemukan: " + TRACTOR_PREFAB);
                return;
            }

            var tractor = contents.GetComponent<TractorController>();
            var audio = contents.GetComponent<TractorAudio>();
            if (audio == null) audio = contents.AddComponent<TractorAudio>();

            audio.tractor = tractor;
            audio.idleClip = idle;
            audio.gasClip = gas;
            audio.startClip = start;
            audio.idleVolume = 0.22f;
            audio.gasVolume = 0.32f;
            audio.startVolume = 0.45f;
            audio.startPlayTime = 3f;

            PrefabUtility.SaveAsPrefabAsset(contents, TRACTOR_PREFAB);
            PrefabUtility.UnloadPrefabContents(contents);
        }

        static void ConfigureAudio(string path, AudioClipLoadType loadType,
            bool forceMono, bool preload, bool background, float quality)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null)
            {
                Debug.LogWarning("[LatarBelakang] AudioImporter tidak ditemukan: " + path);
                return;
            }

            var settings = importer.defaultSampleSettings;
            settings.loadType = loadType;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = quality;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = forceMono;
            importer.preloadAudioData = preload;
            importer.loadInBackground = background;
            importer.SaveAndReimport();
        }

        static AudioClip LoadClip(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                Debug.LogWarning("[LatarBelakang] Audio tidak ditemukan: " + path);
            return clip;
        }
    }
}
