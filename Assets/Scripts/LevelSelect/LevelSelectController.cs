using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Pilih level lewat tampilan tata surya. Klik planet -> kamera mendekat -> panel info -> Mulai.</summary>
public class LevelSelectController : MonoBehaviour
{
    [Header("Kamera")]
    public Camera cam;
    public Vector3 overviewOffset = new Vector3(0f, 70f, -95f);
    public float overviewShift = 0.42f;
    public float planetShift = 0.30f;
    public float cameraSmooth = 3f;

    [Header("Panel Info (kiri)")]
    public TMP_Text titleText;
    public TMP_Text nameText;
    public TMP_Text statusText;
    public TMP_Text descText;
    public TMP_Text statsText;
    public Image[] starImages;
    public Button startButton;
    public TMP_Text startLabel;
    public Button backButton;

    PlanetNode[] nodes;
    PlanetNode selected, hovered;
    readonly RaycastHit[] hitBuffer = new RaycastHit[16];

    static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
    static readonly Color Gray = new Color(0.3f, 0.3f, 0.35f, 0.9f);

    void Start()
    {
        Time.timeScale = 1f;
        if (!cam) cam = Camera.main;
        nodes = FindObjectsByType<PlanetNode>(FindObjectsSortMode.None);

        foreach (var n in nodes)
        {
            if (!n.label) continue;
            bool unlocked = PlanetDatabase.IsUnlocked(n.Data);
            n.label.text = n.Data.displayName;
            n.label.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.4f);
        }

        if (startButton) startButton.onClick.AddListener(OnStart);
        if (backButton) backButton.onClick.AddListener(() => GameFlow.Load(SceneNames.MainMenu));

        // Pilih otomatis planet berikutnya yang belum selesai (Bulan -> Mars -> Bumi)
        PlanetNode rec = null;
        foreach (var id in new[] { "moon", "mars", "earth" })
        {
            var n = Find(id);
            if (n != null && PlanetDatabase.IsUnlocked(n.Data) && GameProgress.GetStars(id) == 0) { rec = n; break; }
        }
        if (rec == null) rec = Find("earth");
        Select(rec != null && PlanetDatabase.IsUnlocked(rec.Data) ? rec : null);
    }

    PlanetNode Find(string id)
    {
        if (nodes == null) return null;
        foreach (var n in nodes) if (n && n.planetId == id) return n;
        return null;
    }

    void Update()
    {
        UpdateHover();
        UpdateCamera();
        if (Input.GetKeyDown(KeyCode.Escape)) { if (selected != null) Select(null); else GameFlow.Load(SceneNames.MainMenu); }
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) CyclePlayable(1);
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) CyclePlayable(-1);
    }

    void CyclePlayable(int dir)
    {
        string[] order = { "earth", "moon", "mars" };
        int cur = -1;
        if (selected != null)
        {
            for (int i = 0; i < order.Length; i++)
                if (order[i] == selected.planetId) { cur = i; break; }
        }
        int next = cur < 0 ? 0 : (cur + dir + order.Length) % order.Length;
        var node = Find(order[next]);
        if (node != null) Select(node);
    }

    void UpdateHover()
    {
        if (!cam) return;

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        PlanetNode found = null;
        if (!overUI)
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            int count = Physics.RaycastNonAlloc(ray, hitBuffer, 1000f);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var n = hitBuffer[i].collider.GetComponentInParent<PlanetNode>();
                if (n != null && hitBuffer[i].distance < best) { best = hitBuffer[i].distance; found = n; }
            }
        }

        if (hovered != found)
        {
            if (hovered != null && hovered.label) hovered.label.color = BaseLabelColor(hovered);
            hovered = found;
            if (hovered != null && hovered.label) hovered.label.color = new Color(1f, 0.9f, 0.3f);
        }

        if (!overUI && Input.GetMouseButtonDown(0))
        {
            if (hovered != null) Select(hovered);
            else if (selected != null) Select(null);   // klik ruang kosong = zoom out / deselect
        }
    }

    Color BaseLabelColor(PlanetNode n)
    {
        return PlanetDatabase.IsUnlocked(n.Data) ? Color.white : new Color(1f, 1f, 1f, 0.4f);
    }

    void UpdateCamera()
    {
        if (!cam) return;
        Vector3 focus = Vector3.zero, offset = overviewOffset;
        float shift = overviewShift;
        if (selected != null)
        {
            focus = selected.transform.position;
            float d = selected.focusDistance;
            offset = new Vector3(0f, d * 0.65f, -d);
            shift = planetShift;
        }
        Vector3 pos; Quaternion rot;
        CameraUtil.Pose(cam, focus, offset, shift, out pos, out rot);
        float t = 1f - Mathf.Exp(-cameraSmooth * Time.unscaledDeltaTime);
        cam.transform.position = Vector3.Lerp(cam.transform.position, pos, t);
        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, rot, t);
    }

    void SetOrbitPaused(PlanetNode node, bool paused)
    {
        if (node == null) return;
        // Pause juga parent OrbitBody (misal Bumi saat Bulan dipilih) agar tidak melayang menjauh
        foreach (var orbit in node.GetComponentsInParent<OrbitBody>())
            orbit.paused = paused;
    }

    void Select(PlanetNode node)
    {
        SetOrbitPaused(selected, false);
        selected = node;
        SetOrbitPaused(selected, true);
        RefreshPanel();
    }

    void RefreshPanel()
    {
        if (titleText) titleText.text = "PILIH PLANET";

        if (selected == null)
        {
            if (nameText) nameText.text = "Tata Surya";
            if (statusText) statusText.text = "";
            if (descText) descText.text = "Klik sebuah planet untuk melihat detail misi pembersihan.";
            if (statsText) statsText.text = "";
            SetStars(0, false);
            if (startButton) startButton.gameObject.SetActive(false);
            return;
        }

        PlanetData p = selected.Data;
        bool unlocked = PlanetDatabase.IsUnlocked(p);
        if (nameText) nameText.text = p.displayName;
        if (descText) descText.text = p.description;

        if (!unlocked)
        {
            if (statusText) statusText.text = PlanetDatabase.LockedReason(p).ToUpper();
            if (statsText) statsText.text = "";
            SetStars(0, false);
        }
        else
        {
            int stars = GameProgress.GetStars(p.id);
            float best = GameProgress.GetBestTime(p.id);
            if (statusText) statusText.text = "Kesulitan: " + p.difficultyLabel + (GameFlow.IsBossPending(p) ? "  |  BOSS MENUNGGU!" : "");
            if (statsText) statsText.text =
                "Perkiraan sampah<pos=55%>~" + p.EstimatedTrash + "\n" +
                "Tumpukan<pos=55%>" + p.clusterCount + "\n" +
                "Asteroid<pos=55%>" + p.asteroidCount + "\n" +
                "Target waktu<pos=55%>" + Fmt(p.parTime) + "\n" +
                "Waktu terbaik<pos=55%>" + (best > 0f ? Fmt(best) : "-");
            SetStars(stars, true);
        }

        if (startButton)
        {
            startButton.gameObject.SetActive(unlocked);
            startButton.interactable = unlocked;
            if (startLabel) startLabel.text = GameFlow.IsBossPending(p) ? "LAWAN BOSS" : "MULAI PEMBERSIHAN";
        }
    }

    void SetStars(int count, bool visible)
    {
        if (starImages == null) return;
        for (int i = 0; i < starImages.Length; i++)
        {
            if (!starImages[i]) continue;
            starImages[i].gameObject.SetActive(visible);
            starImages[i].color = i < count ? Gold : Gray;
        }
    }

    void OnStart()
    {
        if (selected == null) return;
        PlanetData p = selected.Data;
        if (!PlanetDatabase.IsUnlocked(p)) return;

        // Mars sudah bersih tapi boss belum kalah -> langsung ke peringatan boss fight
        if (GameFlow.IsBossPending(p)) { BossWarningOverlay.PlayThenStartBossFight(); return; }
        GameFlow.StartLevel(p);
    }

    static string Fmt(float t)
    {
        int m = (int)(t / 60f), s = (int)(t % 60f);
        return m.ToString("00") + ":" + s.ToString("00");
    }
}
