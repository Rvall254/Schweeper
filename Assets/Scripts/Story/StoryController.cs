using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Storyboard dengan teks mengetik pelan-pelan.
/// Kontrol: SPASI / ENTER / klik = percepat ketikan atau lanjut. ESC atau tombol Lewati = skip semua.
/// </summary>
public class StoryController : MonoBehaviour
{
    [Header("UI")]
    public Image background;
    public Image illustration;
    public TMP_Text artHintText;
    public TMP_Text chapterText;
    public TMP_Text bodyText;
    public TMP_Text indicatorText;
    public Button skipButton;
    public Image fadeOverlay;

    [Header("Pengetikan")]
    public float charsPerSecond = 26f;
    public float punctuationPause = 0.35f;
    public float commaPause = 0.15f;
    public AudioSource typeSound;            // opsional: suara ketik

    bool pressed;
    bool finished;

    void Start()
    {
        Time.timeScale = 1f;
        if (skipButton) skipButton.onClick.AddListener(Finish);
        if (indicatorText) indicatorText.gameObject.SetActive(false);
        StartCoroutine(Run());
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { Finish(); return; }

        bool keyAdvance = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
        bool clickAdvance = Input.GetMouseButtonDown(0) &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());

        if (keyAdvance || clickAdvance)
            pressed = true;
    }

    void Finish()
    {
        if (finished) return;
        finished = true;
        StopAllCoroutines();
        GameFlow.OnStoryFinished();
    }

    IEnumerator Run()
    {
        StoryPanel[] panels = StoryData.Get(GameFlow.PendingStory);
        if (fadeOverlay) SetFade(1f);

        for (int i = 0; i < panels.Length; i++)
        {
            StoryPanel p = panels[i];
            if (i > 0)
                yield return Fade(0.4f, 1f);                    // fade ke hitam hanya antar panel, bukan dead fade di awal
            ShowPanel(p);
            yield return Fade(0.75f, 0f);

            yield return Type(p.text);

            pressed = false;
            if (indicatorText)
            {
                string page = "(" + (i + 1) + "/" + panels.Length + ")  ";
                indicatorText.text = page + (i == panels.Length - 1
                    ? "Tekan SPASI / klik untuk melanjutkan"
                    : "Tekan SPASI / klik untuk lanjut");
                indicatorText.gameObject.SetActive(true);
            }
            while (!pressed)
            {
                if (indicatorText) indicatorText.alpha = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                yield return null;
            }
            pressed = false;
            if (indicatorText) indicatorText.gameObject.SetActive(false);
        }

        yield return Fade(0.5f, 1f);
        Finish();
    }

    void ShowPanel(StoryPanel p)
    {
        if (background) background.color = p.tint * 0.6f;

        Sprite art = string.IsNullOrEmpty(p.artName) ? null : Resources.Load<Sprite>("Story/" + p.artName);
        if (illustration)
        {
            if (art != null) { illustration.sprite = art; illustration.color = Color.white; }
            else { illustration.sprite = null; illustration.color = p.tint; }      // placeholder warna
        }
        if (artHintText)
        {
            artHintText.gameObject.SetActive(art == null);
            artHintText.text = "[ ILUSTRASI ]\n" + p.artHint;
        }
        if (chapterText)
        {
            chapterText.gameObject.SetActive(!string.IsNullOrEmpty(p.chapter));
            chapterText.text = p.chapter;
        }
        if (bodyText) { bodyText.text = p.text; bodyText.maxVisibleCharacters = 0; }
    }

    IEnumerator Type(string text)
    {
        if (!bodyText) yield break;

        bodyText.text = text;
        bodyText.maxVisibleCharacters = 0;
        bodyText.ForceMeshUpdate();
        int total = bodyText.textInfo.characterCount;
        pressed = false;

        float delay = 1f / Mathf.Max(1f, charsPerSecond);
        for (int i = 0; i < total; i++)
        {
            if (pressed) { pressed = false; break; }       // klik = langsung tampil semua
            bodyText.maxVisibleCharacters = i + 1;
            char c = bodyText.textInfo.characterInfo[i].character;
            if (typeSound && !char.IsWhiteSpace(c)) typeSound.Play();

            float wait = delay;
            if (c == '.' || c == '!' || c == '?') wait += punctuationPause;
            else if (c == ',' || c == ':' || c == ';') wait += commaPause;
            else if (c == '\n') wait += punctuationPause;

            float elapsed = 0f;
            while (elapsed < wait)
            {
                if (pressed) { pressed = false; bodyText.maxVisibleCharacters = total; yield break; }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }
        bodyText.maxVisibleCharacters = total;
    }

    IEnumerator Fade(float duration, float toAlpha)
    {
        if (!fadeOverlay) yield break;
        float from = fadeOverlay.color.a;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetFade(Mathf.Lerp(from, toAlpha, Mathf.Clamp01(t / duration)));
            yield return null;
        }
        SetFade(toAlpha);
    }

    void SetFade(float a)
    {
        fadeOverlay.color = new Color(0f, 0f, 0f, a);
        fadeOverlay.raycastTarget = a > 0.05f;
    }
}
