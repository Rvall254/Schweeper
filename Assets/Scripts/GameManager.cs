using System;
using UnityEngine;

public enum GameState { Playing, Won, Lost }

/// <summary>Mengatur state level, timer, total sampah, pause, dan penilaian bintang.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static bool Paused { get; private set; }
    public static bool TutorialTimerPaused { get; set; }

    [Header("Level (nilai default; nilai planet dari PlanetDatabase menimpa parTime)")]
    public float parTimeSeconds = 120f;
    public float playAreaRadius = 70f;

    public PlanetData Level { get; private set; }
    public bool IsTutorial { get; private set; }
    public bool IsBossFight { get; private set; }
    public GameState State { get; private set; } = GameState.Playing;
    public float ElapsedTime { get; private set; }
    public int TotalTrash { get; private set; }
    public int CollectedTrash { get; private set; }
    public int TrashLeft { get { return TotalTrash - CollectedTrash; } }
    public int LastStars { get; private set; }

    public event Action<int> OnDeposit;

    public static void ResetStaticState()
    {
        Paused = false;
        TutorialTimerPaused = false;
    }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        ResetStaticState();

        Level = GameFlow.Level;
        IsTutorial = GameFlow.TutorialActive;
        IsBossFight = GameFlow.BossFightActive;
        if (Level.parTime > 0f) parTimeSeconds = Level.parTime;

        Asteroid.HazardsEnabled = true;
        Asteroid.SpeedMultiplier = Level.asteroidSpeedMul;
    }

    void Update()
    {
        if (State != GameState.Playing) return;
        if (!Paused && !TutorialTimerPaused)
            ElapsedTime += Time.deltaTime;
        if (TotalTrash > 0 && CollectedTrash >= TotalTrash) Win();
    }

    public void RegisterTrash(int amount) { TotalTrash += amount; }

    public void Deposit(int amount)
    {
        CollectedTrash += amount;
        if (OnDeposit != null) OnDeposit(amount);
    }

    public void SetPaused(bool pause)
    {
        if (State != GameState.Playing) return;
        Paused = pause;
        Time.timeScale = pause ? 0f : 1f;
    }

    public void Win()
    {
        if (State != GameState.Playing) return;
        State = GameState.Won;
        Paused = false;
        TutorialTimerPaused = false;
        LastStars = CalculateStars();
        // Boss fight disimpan terpisah (mars_boss) agar tidak menimpa waktu terbaik pembersihan planet
        GameProgress.SaveResult(IsBossFight ? Level.id + "_boss" : Level.id, LastStars, ElapsedTime);
        if (IsTutorial) GameProgress.TutorialDone = true;
        Time.timeScale = 0f;
    }

    public void Lose()
    {
        if (State != GameState.Playing) return;
        State = GameState.Lost;
        Paused = false;
        TutorialTimerPaused = false;
        Time.timeScale = 0f;
    }

    /// <summary>1 = selesai, +1 = di bawah par time, +1 = tidak kehilangan heart sama sekali.</summary>
    public int CalculateStars()
    {
        if (State != GameState.Won) return 0;
        int stars = 1;
        if (ElapsedTime <= parTimeSeconds) stars++;
        if (Mothership.Instance != null && Mothership.Instance.CurrentHearts >= Mothership.Instance.maxHearts) stars++;
        return stars;
    }
}
