using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Nama scene. Semua scene ini harus ada di Build Settings (dibuat otomatis oleh builder).</summary>
public static class SceneNames
{
    public const string MainMenu = "MainMenu";
    public const string Story = "Story";
    public const string LevelSelect = "LevelSelect";
    public const string Gameplay = "Gameplay";
}

/// <summary>Progress & pengaturan pemain (PlayerPrefs).</summary>
public static class GameProgress
{
    const string P = "vs_";

    public static bool TutorialDone
    {
        get { return PlayerPrefs.GetInt(P + "tutorial", 0) == 1; }
        set { PlayerPrefs.SetInt(P + "tutorial", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool ExpansionSeen
    {
        get { return PlayerPrefs.GetInt(P + "expansion", 0) == 1; }
        set { PlayerPrefs.SetInt(P + "expansion", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static float MasterVolume
    {
        get { return PlayerPrefs.GetFloat(P + "volume", 0.8f); }
        set { PlayerPrefs.SetFloat(P + "volume", value); AudioListener.volume = value; PlayerPrefs.Save(); }
    }

    /// <summary>True jika boss fight planet ini pernah dimenangkan.</summary>
    public static bool IsBossDefeated(string planetId) { return GetStars(planetId + "_boss") > 0; }

    public static int GetStars(string id) { return PlayerPrefs.GetInt(P + "stars_" + id, 0); }
    public static float GetBestTime(string id) { return PlayerPrefs.GetFloat(P + "time_" + id, 0f); }

    public static void SaveResult(string id, int stars, float time)
    {
        if (stars > GetStars(id)) PlayerPrefs.SetInt(P + "stars_" + id, stars);
        float best = GetBestTime(id);
        if (best <= 0f || time < best) PlayerPrefs.SetFloat(P + "time_" + id, time);
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(P + "tutorial");
        PlayerPrefs.DeleteKey(P + "expansion");
        foreach (var p in PlanetDatabase.All)
        {
            PlayerPrefs.DeleteKey(P + "stars_" + p.id);
            PlayerPrefs.DeleteKey(P + "time_" + p.id);
            PlayerPrefs.DeleteKey(P + "stars_" + p.id + "_boss");
            PlayerPrefs.DeleteKey(P + "time_" + p.id + "_boss");
        }
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyVolumeOnStart() { AudioListener.volume = MasterVolume; }
}

/// <summary>Alur game: Menu -> Prolog -> Tutorial(Bumi) -> Cerita lanjutan -> Pilih Planet -> Gameplay.</summary>
public static class GameFlow
{
    public static string PendingStory = "prologue";
    public static PlanetData CurrentLevel;

    /// <summary>True saat scene Gameplay dimuat sebagai boss fight Mars (bukan pembersihan sampah).</summary>
    public static bool BossFightActive;

    public static PlanetData Level
    {
        get { return CurrentLevel != null ? CurrentLevel : PlanetDatabase.Get("earth"); }
    }

    /// <summary>Tutorial aktif jika level = Bumi dan tutorial belum pernah selesai.</summary>
    public static bool TutorialActive
    {
        get { return Level.id == "earth" && !GameProgress.TutorialDone; }
    }

    public static void Load(string scene)
    {
        Time.timeScale = 1f;
        if (scene != SceneNames.Gameplay) BossFightActive = false;      // mode boss hanya bertahan untuk Gameplay (mis. Coba Lagi)
        GameManager.ResetStaticState();
        PlayerInput.LaunchLocked = false;
        SceneManager.LoadScene(scene);
    }

    /// <summary>Tombol Start Game.</summary>
    public static void StartGame()
    {
        if (!GameProgress.TutorialDone) PlayStory("prologue");
        else if (!GameProgress.ExpansionSeen) PlayStory("expansion");
        else Load(SceneNames.LevelSelect);
    }

    public static void PlayStory(string id)
    {
        PendingStory = id;
        Load(SceneNames.Story);
    }

    public static void OnStoryFinished()
    {
        if (PendingStory == "prologue")
        {
            CurrentLevel = PlanetDatabase.Get("earth");
            Load(SceneNames.Gameplay);
        }
        else
        {
            GameProgress.ExpansionSeen = true;
            Load(SceneNames.LevelSelect);
        }
    }

    public static void StartLevel(PlanetData planet)
    {
        CurrentLevel = planet;
        BossFightActive = false;
        Load(SceneNames.Gameplay);
    }

    /// <summary>Mars sudah dibersihkan tetapi bosnya belum dikalahkan.</summary>
    public static bool IsBossPending(PlanetData p)
    {
        return p != null && p.id == "mars" && GameProgress.GetStars("mars") > 0 && !GameProgress.IsBossDefeated("mars");
    }

    /// <summary>Mulai boss fight Mars (dipanggil setelah layar peringatan).</summary>
    public static void StartBossFight()
    {
        CurrentLevel = PlanetDatabase.Get("mars");
        BossFightActive = true;
        Load(SceneNames.Gameplay);
    }

    public static void AfterLevelWon(bool wasTutorial)
    {
        // Mars selesai dibersihkan -> layar kedip merah + warning boss fight
        if (!BossFightActive && Level.id == "mars" && !GameProgress.IsBossDefeated("mars"))
        {
            BossWarningOverlay.PlayThenStartBossFight();
            return;
        }

        if ((wasTutorial || Level.id == "earth") && !GameProgress.ExpansionSeen) PlayStory("expansion");
        else Load(SceneNames.LevelSelect);
    }
}
