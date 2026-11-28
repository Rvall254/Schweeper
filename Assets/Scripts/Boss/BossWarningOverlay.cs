using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Layar peringatan: kedip merah + "WARNING / BOSS FIGHT" + sirene, lalu masuk ke boss fight.
/// Dibuat sepenuhnya lewat kode (tidak butuh perubahan scene) dan memakai waktu unscaled,
/// sehingga tetap jalan saat Time.timeScale = 0 (layar hasil level).
/// </summary>
public class BossWarningOverlay : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    const float WarningDuration = 3.1f;
    const float FadeDuration = 0.55f;

    Image red, black;
    TMP_Text title, subtitle;
    RectTransform banner;
    AudioSource audioSrc;

    /// <summary>Tampilkan peringatan lalu mulai boss fight (GameFlow.StartBossFight).</summary>
    public static void PlayThenStartBossFight()
    {
        if (IsPlaying) return;
        IsPlaying = true;
        var go = new GameObject("BossWarningOverlay");
        go.AddComponent<BossWarningOverlay>();
    }

    void Awake()
    {
        BuildUi();
        StartCoroutine(Run());
    }

    void OnDestroy() { IsPlaying = false; }

    void BuildUi()
    {
        var canvasGO = new GameObject("WarningCanvas", typeof(RectTransform));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        RectTransform root = (RectTransform)canvasGO.transform;

        red = MakeFull(root, "RedFlash", new Color(0.9f, 0.05f, 0.05f, 0f), true);      // memblokir klik di bawahnya

        // pita peringatan di tengah
        var bandGO = new GameObject("Banner", typeof(RectTransform));
        banner = (RectTransform)bandGO.transform;
        banner.SetParent(root, false);
        banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(0.5f, 0.5f);
        banner.sizeDelta = new Vector2(2200f, 300f);

        var band = bandGO.AddComponent<Image>();
        band.color = new Color(0f, 0f, 0f, 0.78f);
        band.raycastTarget = false;
        MakeBar(banner, "LineTop", 1f, new Color(1f, 0.85f, 0.1f, 1f));
        MakeBar(banner, "LineBottom", 0f, new Color(1f, 0.85f, 0.1f, 1f));

        title = MakeText(banner, "Title", new Vector2(0f, 38f), new Vector2(1800f, 170f), 150f, new Color(1f, 0.25f, 0.2f));
        title.text = "WARNING";
        subtitle = MakeText(banner, "Subtitle", new Vector2(0f, -78f), new Vector2(1800f, 90f), 62f, Color.white);
        subtitle.text = "BOSS FIGHT";

        var hint = MakeText(root, "Hint", new Vector2(0f, -250f), new Vector2(1600f, 60f), 34f, new Color(1f, 1f, 1f, 0.8f));
        hint.text = "Sharkbot Limbah terdeteksi mendekat!";
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        black = MakeFull(root, "Fade", new Color(0f, 0f, 0f, 0f), false);
        black.transform.SetAsLastSibling();

        banner.localScale = new Vector3(1f, 0f, 1f);

        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        audioSrc.spatialBlend = 0f;
        audioSrc.ignoreListenerPause = true;
        audioSrc.volume = 0.55f;
    }

    static Image MakeFull(RectTransform parent, string n, Color c, bool raycast)
    {
        var go = new GameObject(n, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = raycast;
        return img;
    }

    static void MakeBar(RectTransform parent, string n, float yAnchor, Color c)
    {
        var go = new GameObject(n, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = new Vector2(0f, yAnchor);
        r.anchorMax = new Vector2(1f, yAnchor);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(0f, 10f);
        r.anchoredPosition = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
    }

    static TMP_Text MakeText(RectTransform parent, string n, Vector2 pos, Vector2 size, float fontSize, Color c)
    {
        var go = new GameObject(n, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize;
        t.alignment = TextAlignmentOptions.Center;
        t.color = c;
        t.raycastTarget = false;
        t.enableAutoSizing = false;

        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Bungee-Regular SDF");
        if (font != null) t.font = font;
        return t;
    }

    IEnumerator Run()
    {
        var clip = BuildSiren();
        if (audioSrc != null && clip != null) audioSrc.PlayOneShot(clip);

        float t = 0f;
        while (t < WarningDuration)
        {
            t += Time.unscaledDeltaTime;

            float pulse = Mathf.Abs(Mathf.Sin(t * Mathf.PI / 0.5f));         // kedip tiap 0,5 detik
            float strength = t < 1.6f ? 0.62f : 0.4f;
            if (red != null) red.color = new Color(0.9f, 0.04f, 0.04f, 0.12f + strength * pulse);

            float pop = Mathf.Clamp01((t - 0.1f) / 0.25f);
            float eased = 1f - (1f - pop) * (1f - pop);
            if (banner != null) banner.localScale = new Vector3(1f, eased, 1f);
            if (title != null) title.color = Color.Lerp(new Color(1f, 0.25f, 0.2f), new Color(1f, 0.85f, 0.2f), pulse);
            yield return null;
        }

        t = 0f;
        while (t < FadeDuration)
        {
            t += Time.unscaledDeltaTime;
            if (black != null) black.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / FadeDuration));
            yield return null;
        }

        GameFlow.StartBossFight();
    }

    /// <summary>Sirene sederhana dibuat lewat kode (tidak butuh file audio).</summary>
    static AudioClip BuildSiren()
    {
        const int rate = 44100;
        const float len = 3.2f;
        int n = (int)(rate * len);
        var data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float tt = i / (float)rate;
            float sweep = Mathf.PingPong(tt * 1.25f, 1f);
            float f = Mathf.Lerp(520f, 900f, sweep);
            phase += 2f * Mathf.PI * f / rate;
            float env = Mathf.Clamp01(tt / 0.05f) * Mathf.Clamp01((len - tt) / 0.15f);
            data[i] = (Mathf.Sin(phase) * 0.35f + Mathf.Sin(phase * 2f) * 0.08f) * env;
        }
        var clip = AudioClip.Create("BossSiren", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
