using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tutorial interaktif di level Bumi. Setiap fitur dijelaskan satu per satu:
/// gerak, dash, heart, mendekati sampah, kirim drone, drone bekerja, HUD, tujuan level.
/// Hanya aktif jika GameManager.IsTutorial.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text titleText;
    public TMP_Text bodyText;
    public TMP_Text stepText;
    public TMP_Text hintText;
    public Button continueButton;
    public RectTransform arrow;            // panah penunjuk arah ke tumpukan sampah
    public Camera cam;

    class Step
    {
        public string title, body;
        public Func<bool> done;            // null = langkah informasi (tunggu tombol Lanjut)
        public Action onEnter, onExit;
    }

    readonly List<Step> steps = new List<Step>();
    Step cur;
    int index;
    bool continuePressed, advancing, launched, arrowOn;
    int dashCount;
    float moved;
    Vector3 lastPos;
    DebrisCluster target;
    Mothership subscribedShip;

    void Start()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsTutorial)
        {
            PlayerInput.LaunchLocked = false;
            GameManager.TutorialTimerPaused = false;
            if (panel) panel.SetActive(false);
            if (arrow) arrow.gameObject.SetActive(false);
            enabled = false;
            return;
        }

        if (!cam) cam = Camera.main;
        subscribedShip = Mothership.Instance;
        if (subscribedShip != null)
        {
            lastPos = subscribedShip.transform.position;
            subscribedShip.OnDash += HandleDash;
            subscribedShip.OnDronesLaunched += HandleDronesLaunched;
        }
        if (continueButton) continueButton.onClick.AddListener(HandleContinueClicked);
        if (arrow) arrow.gameObject.SetActive(false);

        Asteroid.HazardsEnabled = false;      // bahaya baru aktif setelah penjelasan heart
        PlayerInput.LaunchLocked = true;      // cegah cluster habis sebelum langkah kirim drone

        BuildSteps();
        index = 0;
        Enter(steps[0]);
    }

    void OnDestroy()
    {
        if (subscribedShip != null)
        {
            subscribedShip.OnDash -= HandleDash;
            subscribedShip.OnDronesLaunched -= HandleDronesLaunched;
        }
        PlayerInput.LaunchLocked = false;
        GameManager.TutorialTimerPaused = false;
    }

    void HandleDash() { dashCount++; }
    void HandleDronesLaunched() { launched = true; }
    void HandleContinueClicked() { continuePressed = true; }

    void BuildSteps()
    {
        steps.Add(new Step {
            title = "Selamat Datang, Kapten!",
            body = "Ini misi pertamamu: membersihkan orbit Bumi.\nIkuti petunjuk singkat ini untuk mempelajari semua kemampuan kapalmu." });

        steps.Add(new Step {
            title = "Gerakkan Kapal Induk",
            body = "Tekan W A S D atau tombol PANAH untuk menggerakkan kapal induk.\nCoba terbang berkeliling.",
            onEnter = () => moved = 0f,
            done = () => moved >= 14f });

        steps.Add(new Step {
            title = "Boost / Dash",
            body = "SHIFT: melesat cepat & KEBAL sesaat (untuk menghindar/mengejar).\nPunya 3 dash (bar kiri atas), terisi ulang sendiri. Coba 2 kali!",
            onEnter = () => dashCount = 0,
            done = () => dashCount >= 2 });

        steps.Add(new Step {
            title = "Heart (Nyawa)",
            body = "Kamu punya 3 HEART di kiri atas layar.\nMenabrak asteroid mengurangi 1 heart. Jika heart habis, misi gagal. Setelah tertabrak kamu kebal sesaat (kapal berkedip).",
            onExit = () => Asteroid.HazardsEnabled = true });

        steps.Add(new Step {
            title = "Dekati Tumpukan Sampah",
            body = "Terbangkan kapal ke tumpukan sampah yang ditandai ring kuning.\nPanah di layar menunjukkan arahnya.",
            onEnter = () => { target = Nearest(); if (target) target.SetPinned(true); arrowOn = true; },
            done = () => { var t = Nearest(); return t == null || (Mothership.Instance != null && Flat(t.transform.position) <= Mothership.Instance.launchRange * 0.9f); },
            onExit = () => arrowOn = false });

        steps.Add(new Step {
            title = "Kirim Drone",
            body = "Arahkan kursor ke tumpukan sampah (akan menyala), lalu KLIK KIRI.\nDrone kecil akan terbang, mengambil sampah, lalu kembali ke kapal induk.",
            onEnter = () => { PlayerInput.LaunchLocked = false; launched = false; var t = Nearest(); if (t) { target = t; t.SetPinned(true); } },
            done = () => launched || Nearest() == null,
            onExit = () => { foreach (var c in DebrisCluster.All) c.SetPinned(false); } });

        steps.Add(new Step {
            title = "Drone Sedang Bekerja",
            body = "Kapal boleh terus bergerak, drone akan mengejar untuk pulang.\nAwas: asteroid menghancurkan drone dan sampah yang dibawanya jatuh kembali. Drone yang hancur dibangun ulang beberapa detik kemudian.",
            done = () => GameManager.Instance != null && GameManager.Instance.CollectedTrash > 0 });

        steps.Add(new Step {
            title = "Membaca HUD",
            body = "Kanan atas: jumlah sampah terkumpul dan drone yang siap dipakai.\nTengah atas: timer. Kiri atas: heart dan dash.\nTekan ESC kapan saja untuk pause." });

        steps.Add(new Step {
            title = "Bersihkan Semuanya!",
            body = "Kumpulkan seluruh sampah secepat mungkin.\nBintang: 1 = selesai, 2 = selesai di bawah waktu target, 3 = tanpa kehilangan satu pun heart.\nSelamat bertugas, Kapten!" });
    }

    void Update()
    {
        if (cur == null) return;

        // Sembunyikan tutorial jika game sudah menang/kalah
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
        {
            Finish();
            return;
        }

        // Jangan proses input/progres tutorial saat PausePanel aktif
        if (GameManager.Paused) return;

        var ship = Mothership.Instance;
        if (ship != null)
        {
            Vector3 p = ship.transform.position;
            moved += Vector3.Distance(p, lastPos);
            lastPos = p;
        }

        UpdateArrow();
        if (advancing) return;

        bool ok;
        if (cur.done == null)
            ok = continuePressed || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
        else
            ok = cur.done();

        if (ok) StartCoroutine(Complete());
    }

    IEnumerator Complete()
    {
        advancing = true;
        if (cur.onExit != null) cur.onExit();
        if (cur.done != null)
        {
            if (hintText) hintText.text = "Bagus!";
            float wait = 0f;
            while (wait < 0.9f)
            {
                if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                {
                    Finish();
                    yield break;
                }
                if (!GameManager.Paused) wait += Time.unscaledDeltaTime;
                yield return null;
            }
        }
        index++;
        if (index >= steps.Count) { Finish(); yield break; }
        Enter(steps[index]);
    }

    void Enter(Step s)
    {
        cur = s;
        advancing = false;
        continuePressed = false;
        if (panel) panel.SetActive(true);
        if (titleText) titleText.text = s.title;
        if (bodyText) bodyText.text = s.body;
        if (stepText) stepText.text = (index + 1) + "/" + steps.Count;
        bool info = s.done == null;
        GameManager.TutorialTimerPaused = info;   // jeda timer saat pemain membaca panel info
        if (hintText) hintText.text = info ? "Tekan SPASI atau klik Lanjut" : "";
        if (continueButton) continueButton.gameObject.SetActive(info);
        if (s.onEnter != null) s.onEnter();
    }

    void Finish()
    {
        cur = null;
        PlayerInput.LaunchLocked = false;
        GameManager.TutorialTimerPaused = false;
        Asteroid.HazardsEnabled = true;
        foreach (var c in DebrisCluster.All) if (c) c.SetPinned(false);
        if (panel) panel.SetActive(false);
        if (arrow) arrow.gameObject.SetActive(false);
        enabled = false;
    }

    float Flat(Vector3 p)
    {
        if (Mothership.Instance == null) return float.MaxValue;
        Vector3 d = p - Mothership.Instance.transform.position; d.y = 0;
        return d.magnitude;
    }

    DebrisCluster Nearest()
    {
        DebrisCluster best = null; float bd = float.MaxValue;
        foreach (var c in DebrisCluster.All)
        {
            if (c == null || c.Available <= 0) continue;
            float d = Flat(c.transform.position);
            if (d < bd) { bd = d; best = c; }
        }
        return best;
    }

    void UpdateArrow()
    {
        if (!arrow) return;
        var t = arrowOn ? Nearest() : null;
        if (t == null || !cam) { arrow.gameObject.SetActive(false); return; }

        Vector3 sp = cam.WorldToScreenPoint(t.transform.position);
        float margin = Mathf.Max(60f, Screen.height * 0.08f);
        bool onScreen = sp.z > 0 && sp.x > margin && sp.x < Screen.width - margin && sp.y > margin && sp.y < Screen.height - margin;
        if (onScreen) { arrow.gameObject.SetActive(false); return; }

        Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
        Vector2 dir = new Vector2(sp.x, sp.y) - center;
        if (sp.z < 0) dir = -dir;
        if (dir.sqrMagnitude < 1f) dir = Vector2.up;
        dir.Normalize();

        Rect parentRect = ((RectTransform)arrow.parent).rect;
        Vector2 radius = new Vector2(parentRect.width * 0.36f, parentRect.height * 0.34f);
        arrow.gameObject.SetActive(true);
        arrow.anchoredPosition = new Vector2(dir.x * radius.x, dir.y * radius.y);
        arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
    }
}
