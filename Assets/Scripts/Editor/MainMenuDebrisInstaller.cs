using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Schweeper.Visual;

/// <summary>
/// Menambahkan GameObject mandiri dekorasi sampah melayang ke MainMenu, LevelSelect, dan Gameplay (luar stage)
/// tanpa menyentuh objek atau settingan lain di scene.
/// </summary>
[InitializeOnLoad]
public static class MainMenuDebrisInstaller
{
    const string MainMenuScenePath    = "Assets/Schweeper/Scenes/MainMenu.unity";
    const string LevelSelectScenePath = "Assets/Schweeper/Scenes/LevelSelect.unity";
    const string GameplayScenePath    = "Assets/Schweeper/Scenes/Gameplay.unity";

    static string AutoKeyMainMenu    => "Schweeper_MainMenuDebrisInstalled_20261128_" + Application.dataPath;
    static string AutoKeyLevelSelect => "Schweeper_LevelSelectDebrisInstalled_20261128_" + Application.dataPath;
    static string AutoKeyGameplay    => "Schweeper_GameplayDebrisInstalled_20261128_" + Application.dataPath;

    static MainMenuDebrisInstaller()
    {
        bool needMenu     = !EditorPrefs.GetBool(AutoKeyMainMenu, false);
        bool needSelect   = !EditorPrefs.GetBool(AutoKeyLevelSelect, false);
        bool needGameplay = !EditorPrefs.GetBool(AutoKeyGameplay, false);
        if (!needMenu && !needSelect && !needGameplay)
            return;

        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (needMenu && InstallIntoScene(MainMenuScenePath, "MainMenuDebrisField", withBlur: true, fgCount: 8, orbitalCount: 26, bgCount: 10, outerStageOnly: false, silent: true))
                EditorPrefs.SetBool(AutoKeyMainMenu, true);

            if (needSelect && InstallIntoScene(LevelSelectScenePath, "LevelSelectDebrisField", withBlur: false, fgCount: 0, orbitalCount: 30, bgCount: 12, outerStageOnly: false, silent: true))
                EditorPrefs.SetBool(AutoKeyLevelSelect, true);

            if (needGameplay && InstallIntoScene(GameplayScenePath, "GameplayOuterDebrisField", withBlur: false, fgCount: 0, orbitalCount: 32, bgCount: 14, outerStageOnly: true, silent: true))
                EditorPrefs.SetBool(AutoKeyGameplay, true);
        };
    }

    [MenuItem("Schweeper/Pasang Sampah Melayang di MainMenu", false, 52)]
    public static void InstallMainMenuFromMenu()
    {
        if (InstallIntoScene(MainMenuScenePath, "MainMenuDebrisField", withBlur: true, fgCount: 8, orbitalCount: 26, bgCount: 10, outerStageOnly: false, silent: false))
            EditorPrefs.SetBool(AutoKeyMainMenu, true);
    }

    [MenuItem("Schweeper/Pasang Sampah Melayang di LevelSelect", false, 53)]
    public static void InstallLevelSelectFromMenu()
    {
        if (InstallIntoScene(LevelSelectScenePath, "LevelSelectDebrisField", withBlur: false, fgCount: 0, orbitalCount: 30, bgCount: 12, outerStageOnly: false, silent: false))
            EditorPrefs.SetBool(AutoKeyLevelSelect, true);
    }

    [MenuItem("Schweeper/Pasang Sampah Melayang di Gameplay (Luar Stage)", false, 54)]
    public static void InstallGameplayFromMenu()
    {
        if (InstallIntoScene(GameplayScenePath, "GameplayOuterDebrisField", withBlur: false, fgCount: 0, orbitalCount: 32, bgCount: 14, outerStageOnly: true, silent: false))
            EditorPrefs.SetBool(AutoKeyGameplay, true);
    }

    static bool InstallIntoScene(string scenePath, string goName, bool withBlur, int fgCount, int orbitalCount, int bgCount, bool outerStageOnly, bool silent)
    {
        Scene active = SceneManager.GetActiveScene();
        bool alreadyOpen = active.path == scenePath;
        Scene scene = alreadyOpen ? active : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject existing = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == goName) { existing = root; break; }
        }

        GameObject go = existing != null ? existing : new GameObject(goName);
        var field = go.GetComponent<MainMenuDebrisField>() ?? go.AddComponent<MainMenuDebrisField>();

        var mats = new List<Material>();
        for (int i = 0; i <= 4; i++)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Schweeper/Materials/Trash{i}.mat");
            if (m != null) mats.Add(m);
        }
        field.trashMaterials = mats.ToArray();

        var meshes = new List<Mesh>();
        for (int i = 1; i <= 3; i++)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Schweeper/Meshes/Asteroid_{i}.asset");
            if (mesh != null) meshes.Add(mesh);
        }
        field.fallbackMeshes = meshes.ToArray();

        field.orbitalCount = orbitalCount;
        field.foregroundCount = fgCount;
        field.backgroundCount = bgCount;
        field.enableBackgroundBlur = withBlur;

        if (outerStageOnly)
        {
            // Di luar playAreaRadius (70) & sedikit di bawah bidang gameplay (y = 0) agar tidak tabrakan / membingungkan
            field.orbitalRadiusRange = new Vector2(82f, 135f);
            field.orbitalHeightRange = new Vector2(-18f, -4f);
            field.orbitalSpeedDegRange = new Vector2(1.0f, 3.0f);
            field.orbitalScaleRange = new Vector2(0.8f, 1.8f);

            field.bgRadiusRange = new Vector2(85f, 165f);
            field.bgHeightRange = new Vector2(-38f, -18f);
            field.bgScaleRange = new Vector2(0.6f, 1.2f);
        }

        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        if (!alreadyOpen && !string.IsNullOrEmpty(active.path) && System.IO.File.Exists(active.path))
            EditorSceneManager.OpenScene(active.path, OpenSceneMode.Single);

        if (!silent) Selection.activeGameObject = go;
        Debug.Log($"[MainMenuDebrisInstaller] {goName} berhasil dipasang ke {scenePath} (outerStageOnly={outerStageOnly}).");
        return true;
    }
}
