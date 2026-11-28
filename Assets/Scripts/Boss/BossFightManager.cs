using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Mengatur boss fight di Mars: membuat boss, UI nyawa boss (di bawah timer), anakan, dan kemenangan.
/// Dibuat otomatis oleh BossFightBootstrap saat scene Gameplay dimuat dengan GameFlow.BossFightActive.
/// Pengaturan bisa diubah di prefab Assets/Resources/Boss/BossFightSystem.prefab.
/// </summary>
public class BossFightManager : MonoBehaviour
{
    public static BossFightManager Instance { get; private set; }

    [Header("Prefab (dibuat menu Schweeper > Boss > Setup; boleh kosong = model cadangan)")]
    public BossController bossPrefab;
    public MiniShark miniPrefab;
    public BossHealthBarUI healthBarPrefab;

    [Header("Arena (dibuat sepi agar pemain bisa menghindar)")]
    public int asteroidCount = 6;
    public float asteroidSpeedMultiplier = 0.6f;
    public float parTime = 150f;               // target waktu untuk bintang ke-2

    [Header("UI")]
    public float toastShift = 100f;            // toast diturunkan agar tidak menimpa bar nyawa boss

    public BossController Boss { get; private set; }
    public BossHealthBarUI HealthBar { get; private set; }
    public readonly List<MiniShark> Minis = new List<MiniShark>();

    public int MinisAlive
    {
        get
        {
            int n = 0;
            for (int i = 0; i < Minis.Count; i++)
                if (Minis[i] != null && Minis[i].IsAlive) n++;
            return n;
        }
    }

    public float BossHealth01 { get { return Boss != null ? Boss.Health01 : 0f; } }

    void Awake()
    {
        Instance = this;
        if (GameManager.Instance != null) GameManager.Instance.parTimeSeconds = parTime;
        Asteroid.SpeedMultiplier = asteroidSpeedMultiplier;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        StartCoroutine(BeginFight());
    }

    IEnumerator BeginFight()
    {
        yield return null;          // tunggu satu frame agar semua objek scene siap

        var ship = Mothership.Instance;
        if (ship == null)
        {
            Debug.LogError("BossFightManager: Mothership tidak ditemukan di scene.");
            yield break;
        }

        SetupHud();

        BossController b = bossPrefab != null ? Instantiate(bossPrefab) : CreateFallbackBoss();
        b.name = "Sharkbot Boss";
        Boss = b;
        b.Begin(ship, this, miniPrefab);
        if (HealthBar != null) HealthBar.Bind(b);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowToast("Sharkbot Limbah mendekat!");
            yield return new WaitForSeconds(2.4f);
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
                UIManager.Instance.ShowToast("Boss kelelahan setelah menerjang. Saat itu klik dia untuk kirim drone!");
        }
    }

    // ------------------------------------------------------------ pembuatan objek
    BossController CreateFallbackBoss()
    {
        Debug.LogWarning("BossFightManager: prefab boss belum dibuat, memakai model cadangan. Jalankan menu Schweeper > Boss > Setup Boss Fight.");
        var go = new GameObject("Sharkbot (cadangan)");
        var b = go.AddComponent<BossController>();
        b.hitRadius = 3.8f;
        b.hoverRadius = 6f;
        return b;
    }

    MiniShark CreateFallbackMini(Vector3 pos, Quaternion rot)
    {
        var go = new GameObject("SharkbotMini (cadangan)");
        go.transform.SetPositionAndRotation(pos, rot);
        var m = go.AddComponent<MiniShark>();
        m.hitRadius = 1.9f;
        m.hoverRadius = 3.2f;
        return m;
    }

    public void SpawnMinis(BossController boss, int count)
    {
        var ship = Mothership.Instance;
        if (boss == null || ship == null) return;

        for (int i = 0; i < count; i++)
        {
            float side = (i % 2 == 0) ? 1f : -1f;
            Vector3 pos = boss.transform.position + boss.transform.right * side * 3.2f + boss.transform.forward * 1.5f;
            pos.y = 0f;
            Quaternion rot = boss.transform.rotation;

            MiniShark m = miniPrefab != null ? Instantiate(miniPrefab, pos, rot) : CreateFallbackMini(pos, rot);
            m.Begin(ship, this, boss.Phase >= 3 ? 1.15f : 1f);
            Minis.Add(m);
        }
        BossFx.SpawnShockwave(boss.transform.position, new Color(1f, 0.5f, 0.2f, 0.6f), 9f, 0.6f);
    }

    public void NotifyMiniDied(MiniShark m)
    {
        Minis.Remove(m);
    }

    public void KillAllMinis()
    {
        var copy = new List<MiniShark>(Minis);
        for (int i = 0; i < copy.Count; i++)
            if (copy[i] != null) copy[i].Die(false);
        Minis.Clear();
    }

    public void NotifyBossDefeated()
    {
        StartCoroutine(WinAfterDelay(0.9f));
    }

    IEnumerator WinAfterDelay(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (GameManager.Instance != null) GameManager.Instance.Win();
    }

    // ------------------------------------------------------------ HUD
    void SetupHud()
    {
        var ui = UIManager.Instance;
        if (ui == null) return;

        Canvas canvas = ui.timerText != null ? ui.timerText.canvas : null;
        if (canvas != null) canvas = canvas.rootCanvas;
        if (canvas == null)
        {
            // UI diubah dan timer tidak ketemu: pakai Canvas overlay pertama yang ada
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c != null && c.isRootCanvas && c.renderMode != RenderMode.WorldSpace) { canvas = c; break; }
        }

        if (canvas != null)
        {
            BossHealthBarUI bar = healthBarPrefab != null
                ? Instantiate(healthBarPrefab, canvas.transform)
                : BossHealthBarUI.CreateFallback(canvas.transform);

            // letakkan tepat setelah elemen timer (di bawah panel hasil / pause / fade)
            int idx = canvas.transform.childCount - 1;
            if (ui.timerText != null)
            {
                Transform t = ui.timerText.transform;
                while (t.parent != null && t.parent != canvas.transform) t = t.parent;
                if (t.parent == canvas.transform) idx = t.GetSiblingIndex() + 1;
            }
            bar.transform.SetSiblingIndex(Mathf.Clamp(idx, 0, canvas.transform.childCount - 1));
            HealthBar = bar;
        }

        ShiftToast(ui);
        SetHint();
    }

    void ShiftToast(UIManager ui)
    {
        if (ui.toastText == null) return;
        Vector2 delta = new Vector2(0f, -toastShift);
        ui.toastText.rectTransform.anchoredPosition += delta;

        foreach (var sync in FindObjectsByType<Schweeper.UI.UITextBackdropSync>(FindObjectsSortMode.None))
        {
            if (sync != null && sync.sourceText == ui.toastText)
                ((RectTransform)sync.transform).anchoredPosition += delta;
        }
    }

    void SetHint()
    {
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            if (t == null || t.name != "Hint" || t.transform.parent == null) continue;
            if (t.transform.parent.GetComponent<Canvas>() == null) continue;       // hanya hint HUD di Canvas utama
            t.text = "WASD: gerak   |   SHIFT: dash   |   Klik BOSS saat kelelahan: kirim drone   |   ESC: pause";
        }
    }
}

/// <summary>Membuat BossFightManager otomatis saat scene Gameplay dimuat dalam mode boss fight.</summary>
public static class BossFightBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
#if UNITY_EDITOR
        // Menu Schweeper > Boss > Tes Boss Fight: langsung masuk boss fight dari scene Gameplay
        if (UnityEditor.SessionState.GetBool("Schweeper_BossTest", false))
        {
            UnityEditor.SessionState.SetBool("Schweeper_BossTest", false);
            GameFlow.BossFightActive = true;
            GameFlow.CurrentLevel = PlanetDatabase.Get("mars");
        }
        else
        {
            GameFlow.BossFightActive = false;       // jaga bila "Enter Play Mode" tanpa domain reload
        }
#endif
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneNames.Gameplay || !GameFlow.BossFightActive) return;
        var existing = BossFightManager.Instance;
        if (existing != null && existing.gameObject.scene == scene) return;

        var prefab = Resources.Load<BossFightManager>("Boss/BossFightSystem");
        BossFightManager m = prefab != null ? Object.Instantiate(prefab) : new GameObject().AddComponent<BossFightManager>();
        m.gameObject.name = "BossFightManager";
    }
}
