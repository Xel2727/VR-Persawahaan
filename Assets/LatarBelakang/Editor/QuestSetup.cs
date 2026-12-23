using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Memasang sistem quest panen berlevel di scene:
    /// RiceQuest + RiceHUD di RiceManager, dialog pembuka di NPC Pak Tani,
    /// dan 1 karung per zona.
    /// Menu: Tools > Latar Belakang > 17. Setup Quest Panen
    /// </summary>
    public static class QuestSetup
    {
        const string MANAGER_NAME = "RiceManager";
        const string ICON_PATH = "Assets/LatarBelakang/Textures/UI/Icon_Beras.png";
        const string UI_DIR = "Assets/LatarBelakang/Textures/UI/Menu";
        const string QUEST_DIALOG_PATH = "Assets/LatarBelakang/Dialog/Dialog_QuestPanen.txt";
        const string LORE_DIALOG_PATH = "Assets/LatarBelakang/Dialog/Dialog_PadiMinahasa.txt";
        const int SACKS_PER_ZONE = 1;

        [MenuItem("Tools/Latar Belakang/17. Setup Quest Panen", false, 17)]
        public static void Setup()
        {
            var manager = GameObject.Find(MANAGER_NAME);
            if (manager == null) manager = new GameObject(MANAGER_NAME);

            var collection = manager.GetComponent<RiceCollection>();
            if (collection == null) collection = manager.AddComponent<RiceCollection>();
            collection.rottenChance = 0.2f;

            var hud = manager.GetComponent<RiceHUD>();
            if (hud == null) hud = manager.AddComponent<RiceHUD>();
            hud.collection = collection;
            if (hud.icon == null) hud.icon = LoadIcon();
            if (hud.iconSprite == null) hud.iconSprite = LoadSprite(ICON_PATH);
            if (hud.roundedSprite == null) hud.roundedSprite = LoadSprite(UI_DIR + "/UI_Rounded.png");
            if (hud.outlineSprite == null) hud.outlineSprite = LoadSprite(UI_DIR + "/UI_Rounded_Outline.png");
            if (hud.circleSprite == null) hud.circleSprite = LoadSprite(UI_DIR + "/UI_Circle.png");
            hud.planeDistance = 1.2f;

            var quest = manager.GetComponent<RiceQuest>();
            if (quest == null) quest = manager.AddComponent<RiceQuest>();

            quest.collection = collection;
            quest.hud = hud;
            quest.input = Object.FindObjectOfType<PlayerInputReader>();
            quest.npc = Object.FindObjectOfType<NpcDialogue>();
            quest.questIntroDialogue = AssetDatabase.LoadAssetAtPath<TextAsset>(QUEST_DIALOG_PATH);

            if (quest.levels == null || quest.levels.Length == 0)
                quest.levels = RiceQuest.CreateDefaultLevels();

            hud.quest = quest;

            if (quest.npc != null)
            {
                quest.npc.interactionEnabled = true;

                // Jangan simpan dialog quest sebagai dialog default NPC;
                // RiceQuest menukarnya saat runtime lalu mengembalikan dialog lore.
                if (quest.npc.dialogueFile == quest.questIntroDialogue)
                {
                    var lore = AssetDatabase.LoadAssetAtPath<TextAsset>(LORE_DIALOG_PATH);
                    if (lore != null) quest.npc.dialogueFile = lore;
                }

                EditorUtility.SetDirty(quest.npc);
            }

            var areas = Object.FindObjectsOfType<RiceCollectArea>(true);
            foreach (var area in areas)
            {
                if (area == null) continue;
                area.amount = SACKS_PER_ZONE;
                EditorUtility.SetDirty(area);
            }

            EditorUtility.SetDirty(collection);
            EditorUtility.SetDirty(hud);
            EditorUtility.SetDirty(quest);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log(string.Format(
                "[Quest] Setup selesai: {0} zona x {1} karung, {2} level, dialog {3}.",
                areas.Length,
                SACKS_PER_ZONE,
                quest.levels != null ? quest.levels.Length : 0,
                quest.questIntroDialogue != null ? quest.questIntroDialogue.name : "BELUM ADA"));
        }

        static Texture2D LoadIcon()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ICON_PATH);
            if (sprite != null) return sprite.texture;
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ICON_PATH);
        }

        static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
