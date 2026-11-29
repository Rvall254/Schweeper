using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bar nyawa boss (di bawah timer). Prefab dibuat dengan sprite UI Kit-mu lewat menu Schweeper > Boss > Setup,
/// atau dibuat sederhana lewat kode (CreateFallback) bila prefab tidak ada.
/// </summary>
public class BossHealthBarUI : MonoBehaviour
{
    public Image fill;
    public Image ghost;                 // jejak nyawa yang baru hilang
    public TMP_Text nameText;
    public TMP_Text hpText;
    public TMP_Text stateText;
    public CanvasGroup group;

    BossController boss;
    float shown;
    float ghostShown = 1f;
    float ghostHold;
    float lastTarget = 1f;
    bool fillFilled, ghostFilled;
    BossController.BossState lastState = BossController.BossState.Inactive;
    int lastHp = -1;

    static readonly Color White = Color.white;
    static readonly Color Orange = new Color(1f, 0.65f, 0.2f);
    static readonly Color Red = new Color(1f, 0.3f, 0.25f);
    static readonly Color Cyan = new Color(0.35f, 0.95f, 1f);

    public void Bind(BossController b)
    {
        boss = b;
        shown = 0f;
        ghostShown = 1f;
        lastTarget = 1f;
        lastHp = -1;
        lastState = BossController.BossState.Inactive;
        if (nameText != null) nameText.text = b.bossName;

        fillFilled = PrepareFilled(fill);
        ghostFilled = PrepareFilled(ghost);
        Apply();
    }

    static bool PrepareFilled(Image img)
    {
        if (img == null || img.sprite == null) return false;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = (int)Image.OriginHorizontal.Left;
        return true;
    }

    void SetAmount(Image img, bool filledMode, float v)
    {
        if (img == null) return;
        v = Mathf.Clamp01(v);
        if (filledMode) img.fillAmount = v;
        else img.rectTransform.anchorMax = new Vector2(v, img.rectTransform.anchorMax.y);
    }

    void Update()
    {
        if (boss == null)
        {
            if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * 2f);
            return;
        }

        float dt = Time.unscaledDeltaTime;
        float target = Mathf.Min(boss.Health01, boss.IntroProgress);     // terisi pelan-pelan saat boss masuk

        if (target < lastTarget - 0.0001f) ghostHold = 0.45f;            // tahan jejak sebentar sebelum menyusut
        lastTarget = target;

        shown = Mathf.MoveTowards(shown, target, dt * (boss.State == BossController.BossState.Intro ? 0.45f : 1.6f));
        if (ghostHold > 0f) ghostHold -= dt;
        else ghostShown = Mathf.MoveTowards(ghostShown, shown, dt * 0.35f);
        if (ghostShown < shown) ghostShown = shown;

        Apply();
        UpdateTexts();
    }

    void Apply()
    {
        SetAmount(ghost, ghostFilled, ghostShown);
        SetAmount(fill, fillFilled, shown);
    }

    void UpdateTexts()
    {
        if (hpText != null && boss.Health != lastHp)
        {
            lastHp = boss.Health;
            hpText.text = boss.Health + " / " + boss.maxHealth;
        }

        if (stateText == null) return;
        if (boss.State != lastState)
        {
            lastState = boss.State;
            switch (lastState)
            {
                case BossController.BossState.Intro:      stateText.text = "BOSS MENDEKAT..."; stateText.color = White; break;
                case BossController.BossState.Summon:     stateText.text = "MEMANGGIL ANAKAN!"; stateText.color = Orange; break;
                case BossController.BossState.Reposition: stateText.text = "WASPADA - BOSS MENGINCAR"; stateText.color = Orange; break;
                case BossController.BossState.Telegraph:  stateText.text = "AWAS! TERJANGAN!"; stateText.color = Red; break;
                case BossController.BossState.Lunge:
                case BossController.BossState.Recover:    stateText.text = "HINDARI!"; stateText.color = Red; break;
                case BossController.BossState.Exhausted:  stateText.text = "BOSS KELELAHAN - SERANG DENGAN DRONE!"; stateText.color = Cyan; break;
                case BossController.BossState.Dying:
                case BossController.BossState.Dead:       stateText.text = "BOSS HANCUR!"; stateText.color = Orange; break;
                default:                                  stateText.text = ""; break;
            }
        }
        if (lastState == BossController.BossState.Exhausted || lastState == BossController.BossState.Telegraph)
        {
            Color c = stateText.color;
            c.a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);
            stateText.color = c;
        }
    }

    // ------------------------------------------------------------ versi cadangan lewat kode
    public static BossHealthBarUI CreateFallback(Transform parent)
    {
        var root = new GameObject("BossHealthBar", typeof(RectTransform));
        var rt = (RectTransform)root.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -108f);
        rt.sizeDelta = new Vector2(640f, 112f);

        var bar = root.AddComponent<BossHealthBarUI>();
        bar.group = root.AddComponent<CanvasGroup>();
        bar.group.blocksRaycasts = false;
        bar.group.interactable = false;

        bar.nameText = MakeText(rt, "NameText", new Vector2(0f, -2f), new Vector2(640f, 30f), 24f, TextAlignmentOptions.Center);

        var frame = MakeImage(rt, "Frame", new Vector2(0f, -34f), new Vector2(640f, 50f), new Color(0.05f, 0.06f, 0.1f, 0.85f));
        bar.ghost = MakeStretched(frame, "Ghost", 6f, new Color(1f, 0.85f, 0.35f, 0.9f));
        bar.fill = MakeStretched(frame, "Fill", 6f, new Color(0.9f, 0.15f, 0.15f, 1f));

        // Pakai sprite UI Kit jika ditemukan (langsung dari UIKit, tanpa prefab); jika tidak, warna polos
        Sprite frameSprite = BossModelProvider.LoadSprite("HUD_Bar_Frame");
        Sprite fillSprite = BossModelProvider.LoadSprite("HUD_Bar_Fill_Red");
        if (frameSprite != null)
        {
            frame.sprite = frameSprite;
            frame.type = Image.Type.Sliced;
            frame.color = Color.white;
        }
        if (fillSprite != null)
        {
            bar.fill.sprite = fillSprite;
            bar.fill.color = Color.white;
            bar.ghost.sprite = fillSprite;
            bar.ghost.color = new Color(1f, 0.85f, 0.35f, 0.95f);
            SetInset(bar.fill.rectTransform, 12f);
            SetInset(bar.ghost.rectTransform, 12f);
        }
        // mode non-filled: skala lewat anchorMax.x
        bar.ghost.rectTransform.pivot = new Vector2(0f, 0.5f);
        bar.fill.rectTransform.pivot = new Vector2(0f, 0.5f);

        bar.hpText = MakeText(frame.rectTransform, "HpText", Vector2.zero, new Vector2(640f, 48f), 20f, TextAlignmentOptions.Center);
        bar.hpText.rectTransform.anchorMin = Vector2.zero;
        bar.hpText.rectTransform.anchorMax = Vector2.one;
        bar.hpText.rectTransform.offsetMin = Vector2.zero;
        bar.hpText.rectTransform.offsetMax = Vector2.zero;

        bar.stateText = MakeText(rt, "StateText", new Vector2(0f, -86f), new Vector2(640f, 28f), 22f, TextAlignmentOptions.Center);
        return bar;
    }

    static void SetInset(RectTransform r, float inset)
    {
        r.offsetMin = new Vector2(inset, inset);
        r.offsetMax = new Vector2(-inset, -inset);
    }

    static Image MakeImage(RectTransform parent, string n, Vector2 pos, Vector2 size, Color c)
    {
        var go = new GameObject(n, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    static Image MakeStretched(Image parent, string n, float inset, Color c)
    {
        var go = new GameObject(n, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent.rectTransform, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(inset, inset);
        r.offsetMax = new Vector2(-inset, -inset);
        var img = go.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    static TMP_Text MakeText(RectTransform parent, string n, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        var go = new GameObject(n, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.text = "";
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Bungee-Regular SDF");
        if (font != null) t.font = font;
        return t;
    }
}
