using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu bantu boss fight. TIDAK ada lagi pembuatan prefab: boss memakai Sharkbot+Animation.fbx langsung dari kode.
/// </summary>
public static class BossFightSetup
{
    const string GameplayScene = "Assets/Schweeper/Scenes/Gameplay.unity";

    [MenuItem("Schweeper/Boss/Tes Boss Fight (langsung Play)", false, 80)]
    public static void TestBossFight()
    {
        string disk = Path.Combine(Directory.GetParent(Application.dataPath).FullName, GameplayScene);
        if (!File.Exists(disk))
        {
            EditorUtility.DisplayDialog("Boss Fight", "Scene Gameplay tidak ditemukan:\n" + GameplayScene, "OK");
            return;
        }
        if (!BossModelProvider.Available)
        {
            if (!EditorUtility.DisplayDialog("Boss Fight",
                    "Model Sharkbot+Animation.fbx tidak ditemukan di:\n" + BossModelProvider.EditorModelPath +
                    "\n\nBoss akan memakai model cadangan dari primitive. Lanjut tes?", "Lanjut", "Batal"))
                return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SessionState.SetBool("Schweeper_BossTest", true);
        EditorSceneManager.OpenScene(GameplayScene);
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Schweeper/Boss/Reset Putaran Model (Yaw)", false, 81)]
    public static void ResetYaw()
    {
        EditorPrefs.DeleteKey("Schweeper_SharkYaw");
        EditorUtility.DisplayDialog("Boss Fight", "Putaran model hiu dikembalikan ke default.", "OK");
    }

    [MenuItem("Schweeper/Boss/Reset Status Boss (PlayerPrefs)", false, 82)]
    public static void ResetBossStatus()
    {
        foreach (var p in PlanetDatabase.All)
        {
            PlayerPrefs.DeleteKey("vs_stars_" + p.id + "_boss");
            PlayerPrefs.DeleteKey("vs_time_" + p.id + "_boss");
        }
        PlayerPrefs.Save();
        EditorUtility.DisplayDialog("Boss Fight", "Status kemenangan boss direset.", "OK");
    }
}
