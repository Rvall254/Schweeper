using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Schweeper > Build ALL
/// Membuat semua scene (MainMenu, Story, LevelSelect, Gameplay) beserta aset dummy.
/// </summary>
public static class VoidSweeperPrototypeBuilder
{
    static bool Preflight()
    {
        if (TMP_Settings.instance == null)
        {
            if (EditorUtility.DisplayDialog("TextMeshPro belum di-import",
                "UI butuh TMP Essential Resources.\nKlik Import, setelah selesai jalankan menu ini sekali lagi.",
                "Import", "Batal"))
                EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");
            return false;
        }
        return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
    }

    [MenuItem("Schweeper/Build ALL (rekomendasi)", false, 0)]
    public static void BuildAll()
    {
        if (!Preflight()) return;
        VSAssets.EnsureAll();
        VSScenes.BuildMainMenu();
        VSScenes.BuildStory();
        VSScenes.BuildLevelSelect();
        bool gameplayOk = VSScenes.BuildGameplay();
        VSScenes.SetupBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        VSScenes.OpenMainMenu();

        EditorUtility.DisplayDialog("Schweeper",
            "Selesai!\n\nScene dibuat di Assets/Schweeper/Scenes:\nMainMenu, Story, LevelSelect, Gameplay" +
            (gameplayOk ? "" : "  (Gameplay dilewati, prefab tidak lengkap)") +
            "\n\nScene MainMenu sudah terbuka. Tekan Play untuk mencoba dari awal.", "OK");
    }

    // Menu lama tetap ada supaya tidak membingungkan
    [MenuItem("Schweeper/Build Prototype Scene", false, 1)]
    public static void Build() { BuildAll(); }

    [MenuItem("Schweeper/Scenes/Main Menu saja", false, 20)]
    static void OnlyMenu() { if (!Preflight()) return; VSAssets.EnsureAll(); VSScenes.BuildMainMenu(); VSScenes.SetupBuildSettings(); VSScenes.OpenMainMenu(); }

    [MenuItem("Schweeper/Scenes/Story saja", false, 21)]
    static void OnlyStory() { if (!Preflight()) return; VSAssets.EnsureAll(); VSScenes.BuildStory(); VSScenes.SetupBuildSettings(); }

    [MenuItem("Schweeper/Scenes/Level Select saja", false, 22)]
    static void OnlyLevelSelect() { if (!Preflight()) return; VSAssets.EnsureAll(); VSScenes.BuildLevelSelect(); VSScenes.SetupBuildSettings(); }

    [MenuItem("Schweeper/Scenes/Gameplay saja", false, 23)]
    static void OnlyGameplay() { if (!Preflight()) return; VSAssets.EnsureAll(); VSScenes.BuildGameplay(); VSScenes.SetupBuildSettings(); }

    [MenuItem("Schweeper/Reset Progress (PlayerPrefs)", false, 40)]
    static void ResetProgress()
    {
        GameProgress.ResetAll();
        EditorUtility.DisplayDialog("Schweeper", "Progress direset. Start Game akan mulai dari Prolog lagi.", "OK");
    }
}
