using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Memasang menu utama (overlay) di scene aktif.
    /// Menu membangun UI-nya sendiri saat runtime, jadi cukup satu GameObject.
    /// Menu: Tools > Latar Belakang > 14. Pasang Main Menu
    /// </summary>
    public static class MainMenuSetup
    {
        const string MENU_ROOT = "MainMenu";
        const string MENU_TEXTURE_DIR = "Assets/LatarBelakang/Textures/UI/Menu";

        [MenuItem("Tools/Latar Belakang/14. Pasang Main Menu", false, 14)]
        public static void Setup()
        {
            var existing = Object.FindObjectOfType<MainMenuController>();
            GameObject root;

            if (existing != null)
            {
                root = existing.gameObject;
            }
            else
            {
                root = GameObject.Find(MENU_ROOT);
                if (root == null) root = new GameObject(MENU_ROOT);
            }

            var menu = root.GetComponent<MainMenuController>();
            if (menu == null) menu = root.AddComponent<MainMenuController>();
            menu.showOnStart = true;
            menu.gameTitle = "Jelajah";
            menu.gameTitleLine2 = "Persawahan";
            menu.gameSubtitle =
                "Kendarai traktor, kelilingi sawah, dan kumpulkan karung beras dalam pengalaman virtual bergaya low poly.";

            menu.menuBackground = LoadSprite(MENU_TEXTURE_DIR + "/Menu_Background.png");
            menu.gamepadGuide = LoadSprite(MENU_TEXTURE_DIR + "/Gamepad_Guide.png");
            menu.headsetGuide = LoadSprite(MENU_TEXTURE_DIR + "/VRHeadset_Guide.png");
            menu.roundedSprite = LoadSprite(MENU_TEXTURE_DIR + "/UI_Rounded.png");
            menu.outlineSprite = LoadSprite(MENU_TEXTURE_DIR + "/UI_Rounded_Outline.png");
            menu.circleSprite = LoadSprite(MENU_TEXTURE_DIR + "/UI_Circle.png");
            menu.glowSprite = LoadSprite(MENU_TEXTURE_DIR + "/UI_Glow.png");

            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log("[LatarBelakang] Menu utama dipasang di scene.");
        }

        static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                Debug.LogWarning("[LatarBelakang] Sprite menu tidak ditemukan: " + path);
            return sprite;
        }
    }
}
