using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Memasang NPC petani yang menjelaskan sawah padi Minahasa.
    /// Menu: Tools > Latar Belakang > 15. Pasang NPC Padi Minahasa
    /// </summary>
    public static class NpcPadiSetup
    {
        const string NPC_NAME = "NPC_PadiMinahasa";
        const string PREFAB_PATH = "Assets/LatarBelakang/Prefabs/Characters/Pekerja_01.prefab";
        const string DIALOG_PATH = "Assets/LatarBelakang/Dialog/Dialog_PadiMinahasa.txt";
        const string UI_DIR = "Assets/LatarBelakang/Textures/UI/Menu";

        [MenuItem("Tools/Latar Belakang/15. Pasang NPC Padi Minahasa", false, 15)]
        public static void Setup()
        {
            var old = GameObject.Find(NPC_NAME);
            if (old != null) Object.DestroyImmediate(old);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null)
            {
                Debug.LogError("[LatarBelakang] Prefab NPC tidak ditemukan: " + PREFAB_PATH);
                return;
            }

            var dialogue = AssetDatabase.LoadAssetAtPath<TextAsset>(DIALOG_PATH);
            if (dialogue == null)
                Debug.LogWarning("[LatarBelakang] Naskah dialog belum ada: " + DIALOG_PATH);

            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null)
            {
                Debug.LogError("[LatarBelakang] Gagal membuat NPC dari prefab.");
                return;
            }

            instance.name = NPC_NAME;

            Vector3 position = new Vector3(12f, 0f, -128f);
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(position.x, 60f, position.z), Vector3.down,
                    out hit, 150f, ~0, QueryTriggerInteraction.Ignore))
            {
                position = hit.point + Vector3.up * 0.02f;
            }
            instance.transform.position = position;

            var spawn = GameObject.Find("SpawnPoint");
            Vector3 lookAt = spawn != null ? spawn.transform.position : new Vector3(0f, 0f, -140f);
            Vector3 direction = lookAt - position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
                instance.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

            // Petani berdiri di tempat, bukan berjalan seperti NPC dekorasi lain.
            foreach (var wander in instance.GetComponentsInChildren<ActorWander>(true))
                wander.enabled = false;

            var npc = instance.GetComponent<NpcDialogue>();
            if (npc == null) npc = instance.AddComponent<NpcDialogue>();

            npc.dialogueFile = dialogue;
            npc.speakerName = "Pak Tani";
            npc.promptText = "X / Square : Bicara";
            npc.interactDistance = 3.6f;
            npc.bubbleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(UI_DIR + "/UI_Rounded.png");
            npc.outlineSprite = AssetDatabase.LoadAssetAtPath<Sprite>(UI_DIR + "/UI_Rounded_Outline.png");

            EditorUtility.SetDirty(npc);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log("[LatarBelakang] NPC Padi Minahasa dipasang di " + position.ToString("F1") + ".");
        }
    }
}
