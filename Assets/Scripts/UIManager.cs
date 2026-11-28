using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>HUD gameplay: heart, dash, timer, sampah, drone, layar hasil, dan pause.</summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("HUD")]
    public Image[] heartImages;
    public Sprite heartFull;
    public Sprite heartEmpty;
    public RectTransform dashFill;          // bar isi dash
    public Image dashFillImage;
    public TMP_Text dashText;
    public TMP_Text timerText;
    public TMP_Text trashText;
    public TMP_Text dronesText;
    public TMP_Text toastText;
    public Image damageFlash;
    public Button hudPauseButton;           // tombol pause di layar (opsional)

    [Header("Layar Hasil")]
    public GameObject endPanel;
    public TMP_Text endTitleText;
    public TMP_Text endInfoText;
    public Image[] endStars;
    public Button continueButton;
    public Button retryButton;
    public Button menuButton;

    [Header("Pause (Esc)")]
    public GameObject pausePanel;
    public Button resumeButton;
    public Button pauseRetryButton;
    public Button pauseMenuButton;

    float toastTimer;
    float flashAlpha;
    bool endShown;
    bool useFilledDash;
    Mothership subscribedShip;

    // Cache nilai terakhir untuk mencegah alokasi string GC setiap frame
    int lastHearts = -1;
    int lastMaxHearts = -1;
    int lastDashCharges = -1;
    int lastMaxDash = -1;
    int lastTimerSec = -1;
    int lastCollected = -1;
    int lastTotal = -1;
    int lastDronesReady = -1;
    int lastMinis = -1;
    int lastTotalDrones = -1;

    static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
    static readonly Color Gray = new Color(0.25f, 0.25f, 0.3f, 0.9f);
    static readonly Color DashReady = new Color(0.3f, 0.9f, 1f);
    static readonly Color DashCooling = new Color(0.5f, 0.55f, 0.65f);

    void Awake()
    {
        Instance = this;
        if (endPanel) endPanel.SetActive(false);
        if (pausePanel) pausePanel.SetActive(false);
        if (toastText) toastText.text = "";
        if (damageFlash) damageFlash.color = new Color(1, 0, 0, 0);
    }

    void Start()
    {
        if (continueButton) continueButton.onClick.AddListener(OnContinueClicked);
        if (retryButton) retryButton.onClick.AddListener(OnRetryClicked);
        if (menuButton) menuButton.onClick.AddListener(OnMenuClicked);
        if (resumeButton) resumeButton.onClick.AddListener(() => SetPause(false));
        if (pauseRetryButton) pauseRetryButton.onClick.AddListener(OnRetryClicked);
        if (pauseMenuButton) pauseMenuButton.onClick.AddListener(OnMenuClicked);
        if (hudPauseButton) hudPauseButton.onClick.AddListener(() => SetPause(true));

        subscribedShip = Mothership.Instance;
        if (subscribedShip) subscribedShip.OnDamaged += HandleDamaged;

        // Gunakan Image.Type.Filled agar 9-slice bar dash tidak gepeng saat charge rendah
        if (dashFillImage && dashFillImage.sprite != null)
        {
            dashFillImage.type = Image.Type.Filled;
            dashFillImage.fillMethod = Image.FillMethod.Horizontal;
            dashFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            if (dashFill) dashFill.localScale = Vector3.one;
            useFilledDash = true;
        }

        BuildDashDividers();
    }

    void OnDestroy()
    {
        if (subscribedShip != null)
            subscribedShip.OnDamaged -= HandleDamaged;
    }

    void HandleDamaged() { flashAlpha = 0.4f; }

    /// <summary>Garis pembagi pada bar dash sebanyak maxDashCharges (inset vertikal agar tidak menimpa bingkai).</summary>
    void BuildDashDividers()
    {
        if (!dashFill || !Mothership.Instance) return;
        var holder = dashFill.parent as RectTransform;
        int n = Mothership.Instance.maxDashCharges;
        if (holder == null || n < 2) return;
        for (int i = 1; i < n; i++)
        {
            var go = new GameObject("DashDivider" + i, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(holder, false);
            float x = i / (float)n;
            rt.anchorMin = new Vector2(x, 0f);
            rt.anchorMax = new Vector2(x, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(-2f, 6f);
            rt.offsetMax = new Vector2(2f, -6f);
            var img = go.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.85f);
            img.raycastTarget = false;
        }
    }

    public void ShowToast(string msg)
    {
        if (!toastText) return;
        toastText.text = msg;
        toastTimer = 2f;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        var ship = Mothership.Instance;
        if (gm == null || ship == null) return;

        // Hearts (update hanya saat berubah)
        if (heartImages != null && (ship.CurrentHearts != lastHearts || ship.maxHearts != lastMaxHearts))
        {
            lastHearts = ship.CurrentHearts;
            lastMaxHearts = ship.maxHearts;
            for (int i = 0; i < heartImages.Length; i++)
            {
                if (!heartImages[i]) continue;
                bool full = i < ship.CurrentHearts;
                if (heartFull && heartEmpty) heartImages[i].sprite = full ? heartFull : heartEmpty;
                heartImages[i].color = full ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                heartImages[i].gameObject.SetActive(i < ship.maxHearts);
            }
        }

        // Dash bar
        bool canDash = ship.DashCharges >= 1;
        if (useFilledDash && dashFillImage) dashFillImage.fillAmount = ship.DashFraction;
        else if (dashFill) dashFill.localScale = new Vector3(ship.DashFraction, 1f, 1f);
        if (dashFillImage) dashFillImage.color = canDash ? DashReady : DashCooling;

        if (dashText && (ship.DashCharges != lastDashCharges || ship.maxDashCharges != lastMaxDash))
        {
            lastDashCharges = ship.DashCharges;
            lastMaxDash = ship.maxDashCharges;
            dashText.text = "DASH [SHIFT]  " + ship.DashCharges + "/" + ship.maxDashCharges;
        }

        int curSec = Mathf.FloorToInt(gm.ElapsedTime);
        if (timerText && curSec != lastTimerSec)
        {
            lastTimerSec = curSec;
            timerText.text = FormatTime(curSec);
        }

        if (gm.IsBossFight)
        {
            // Boss fight tidak ada sampah: kotak ini menampilkan jumlah anakan boss yang masih aktif
            int minis = BossFightManager.Instance != null ? BossFightManager.Instance.MinisAlive : 0;
            if (trashText && minis != lastMinis)
            {
                lastMinis = minis;
                trashText.text = "Anakan: " + minis;
            }
        }
        else if (trashText && (gm.CollectedTrash != lastCollected || gm.TotalTrash != lastTotal))
        {
            lastCollected = gm.CollectedTrash;
            lastTotal = gm.TotalTrash;
            trashText.text = "Sampah: " + gm.CollectedTrash + "/" + gm.TotalTrash;
        }

        if (dronesText && (ship.DronesReady != lastDronesReady || ship.totalDrones != lastTotalDrones))
        {
            lastDronesReady = ship.DronesReady;
            lastTotalDrones = ship.totalDrones;
            dronesText.text = "Drone: " + ship.DronesReady + "/" + ship.totalDrones;
        }

        if (toastText && toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0f) toastText.text = "";
        }

        if (damageFlash && flashAlpha > 0f)
        {
            flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * 0.8f);
            damageFlash.color = new Color(1f, 0.1f, 0.1f, flashAlpha);
        }

        if (gm.State == GameState.Playing && Input.GetKeyDown(KeyCode.Escape))
            SetPause(!GameManager.Paused);

        if (gm.State != GameState.Playing && !endShown) ShowEnd(gm);
    }

    public void SetPause(bool pause)
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.SetPaused(pause);
        if (pausePanel) pausePanel.SetActive(pause);
    }

    void ShowEnd(GameManager gm)
    {
        endShown = true;
        if (pausePanel) pausePanel.SetActive(false);
        if (!endPanel) return;
        endPanel.SetActive(true);

        bool won = gm.State == GameState.Won;
        if (continueButton) continueButton.gameObject.SetActive(won);

        // Sembunyikan kotak kuning UIKit_StarPlate saat Game Over agar tidak tampil kosong
        Transform starPlate = endPanel.transform.Find("UIKit_StarPlate");
        if (starPlate) starPlate.gameObject.SetActive(won);

        if (endStars != null)
            for (int i = 0; i < endStars.Length; i++)
                if (endStars[i]) { endStars[i].gameObject.SetActive(won); endStars[i].color = i < gm.LastStars ? Gold : Gray; }

        if (won)
        {
            if (endTitleText) endTitleText.text = gm.IsBossFight ? "BOSS DIKALAHKAN!" : (gm.IsTutorial ? "LATIHAN SELESAI!" : "PLANET BERSIH!");
            if (endInfoText)
            {
                int hearts = Mothership.Instance ? Mothership.Instance.CurrentHearts : 0;
                int maxH = Mothership.Instance ? Mothership.Instance.maxHearts : 3;
                endInfoText.text = "Waktu: " + FormatTime(gm.ElapsedTime) + "  (target " + FormatTime(gm.parTimeSeconds) + ")\n" +
                    "Heart tersisa: " + hearts + "/" + maxH;
            }
        }
        else
        {
            if (endTitleText) endTitleText.text = "KAPAL HANCUR";
            if (endInfoText)
            {
                if (gm.IsBossFight)
                {
                    int pct = Mathf.RoundToInt((BossFightManager.Instance != null ? BossFightManager.Instance.BossHealth01 : 1f) * 100f);
                    endInfoText.text = "Nyawa boss tersisa: " + pct + "%";
                }
                else endInfoText.text = "Sampah terkumpul: " + gm.CollectedTrash + "/" + gm.TotalTrash;
            }
        }
    }

    static string FormatTime(float t)
    {
        int m = (int)(t / 60f);
        int s = (int)(t % 60f);
        return m.ToString("00") + ":" + s.ToString("00");
    }

    public void OnContinueClicked()    { GameFlow.AfterLevelWon(GameManager.Instance != null && GameManager.Instance.IsTutorial); }
    public void OnRetryClicked()       { GameFlow.Load(SceneNames.Gameplay); }
    public void OnLevelSelectClicked() { GameFlow.Load(SceneNames.LevelSelect); }
    public void OnMenuClicked()        { GameFlow.Load(SceneNames.MainMenu); }
}
