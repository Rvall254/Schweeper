using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Schweeper.UI;

/// <summary>
/// Menerapkan Schweeper Industrial Hazard & Blueprint UI Kit (dari FigCraft)
/// sekaligus memasang polish UI/UX profesional (animasi modal, button juice, fade-in,
/// auto-sync backdrop, HUD juice, dan layout/margin rapi) ke seluruh scene VoidSweper.
/// Tidak mengubah model 3D, prefab, gameplay script, maupun game flow.
/// </summary>
[InitializeOnLoad]
public static class VoidSweeperUIKitApplier
{
    const string KitDir = "Assets/Schweeper/UI/UIKit";
    const string ScenesDir = "Assets/Schweeper/Scenes";
    static string AutoApplyKey => "Schweeper_FigCraftUIKitApplied_20261125_v2_" + Application.dataPath;

    static VoidSweeperUIKitApplier()
    {
        if (EditorPrefs.GetBool(AutoApplyKey, false))
            return;

        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            EditorPrefs.SetBool(AutoApplyKey, true);
            string prevScene = SceneManager.GetActiveScene().path;
            ApplyAll();
            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
        };
    }

    // Palette tokens dari Schweeper_UI_Kit (01_Industrial_ColorPalette)
    static readonly Color CautionYellow = Hex("#F4A91E");
    static readonly Color ArcaneInk     = Hex("#181416");
    static readonly Color DeepNavy      = Hex("#09222E");
    static readonly Color TileCyan      = Hex("#38C4EC");
    static readonly Color ShieldWhite   = Hex("#F1F5F9");
    static readonly Color VictoryGold   = Hex("#FFD100");
    static readonly Color ScrimDark     = new Color(0.02f, 0.06f, 0.10f, 0.72f);

    static Sprite sBtnDef, sBtnHover, sBtnPressed, sBtnDisabled, sBtnRed;
    static Sprite sPanelModal, sPanelInfo, sNameplate, sWellNavy, sStarPlate;
    static Sprite sBarFrame, sBarCyan, sBarRed, sPillFrame, sHintBar, sHeartPlaque;
    static Sprite sHeart, sStar;
    static Sprite sSliderTrack, sSliderFill, sSliderHandle;
    static Sprite sToggleBg, sToggleCheck, sSqPause;

    static Color Hex(string hex)
    {
        Color c;
        ColorUtility.TryParseHtmlString(hex, out c);
        return c;
    }

    [MenuItem("Schweeper/Apply Schweeper UI Kit + Polish")]
    public static void ApplyAll()
    {
        ConfigureSprites();
        LoadSprites();

        ApplyToScene("MainMenu");
        ApplyToScene("Story");
        ApplyToScene("LevelSelect");
        ApplyToScene("Gameplay");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[VoidSweeperUIKitApplier] UI Kit + Polish profesional berhasil diterapkan ke semua scene.");
    }

    static void ConfigureSprites()
    {
        var borders = new Dictionary<string, Vector4>
        {
            { "Btn_Default",            new Vector4(28, 26, 28, 26) },
            { "Btn_Hover",              new Vector4(28, 26, 28, 26) },
            { "Btn_Pressed",            new Vector4(28, 24, 28, 24) },
            { "Btn_Disabled",           new Vector4(28, 26, 28, 26) },
            { "Btn_RedAlert",           new Vector4(28, 26, 28, 26) },
            { "Panel_Modal_Hazard",     new Vector4(350, 96, 350, 96) },
            { "Panel_Info_Hazard",      new Vector4(350, 48, 350, 92) },
            { "Panel_Nameplate",        new Vector4(68, 16, 68, 16) },
            { "Panel_Well_Navy",        new Vector4(24, 20, 24, 20) },
            { "Panel_StarPlate_Yellow", new Vector4(28, 24, 28, 24) },
            { "HUD_Bar_Frame",          new Vector4(32, 24, 32, 24) },
            { "HUD_Bar_Fill_Cyan",      new Vector4(12, 10, 12, 10) },
            { "HUD_Bar_Fill_Red",       new Vector4(12, 10, 12, 10) },
            { "HUD_Pill_Frame",         new Vector4(32, 24, 32, 24) },
            { "HUD_Hint_Bar",           new Vector4(36, 28, 36, 28) },
            { "HUD_Heart_Plaque",       new Vector4(28, 24, 28, 24) },
            { "Slider_Track",           new Vector4(14, 10, 14, 10) },
            { "Slider_Fill",            new Vector4(14, 10, 14, 10) },
            { "Slider_Handle",          new Vector4(16, 16, 16, 16) },
            { "Toggle_Bg",              new Vector4(14, 14, 14, 14) },
        };

        string fullDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, KitDir);
        if (!Directory.Exists(fullDir))
        {
            Debug.LogError("[VoidSweeperUIKitApplier] Folder UIKit tidak ditemukan: " + fullDir);
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        foreach (var file in Directory.GetFiles(fullDir, "*.png"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            string assetPath = KitDir + "/" + Path.GetFileName(file);
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) continue;

            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
            if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
            if (ti.filterMode != FilterMode.Bilinear) { ti.filterMode = FilterMode.Bilinear; dirty = true; }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }

            if (borders.TryGetValue(name, out Vector4 b))
            {
                if (ti.spriteBorder != b) { ti.spriteBorder = b; dirty = true; }
            }

            if (dirty) ti.SaveAndReimport();
        }
    }

    static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{KitDir}/{name}.png");

    static void LoadSprites()
    {
        sBtnDef       = Load("Btn_Default");
        sBtnHover     = Load("Btn_Hover");
        sBtnPressed   = Load("Btn_Pressed");
        sBtnDisabled  = Load("Btn_Disabled");
        sBtnRed       = Load("Btn_RedAlert");
        sPanelModal   = Load("Panel_Modal_Hazard");
        sPanelInfo    = Load("Panel_Info_Hazard");
        sNameplate    = Load("Panel_Nameplate");
        sWellNavy     = Load("Panel_Well_Navy");
        sStarPlate    = Load("Panel_StarPlate_Yellow");
        sBarFrame     = Load("HUD_Bar_Frame");
        sBarCyan      = Load("HUD_Bar_Fill_Cyan");
        sBarRed       = Load("HUD_Bar_Fill_Red");
        sPillFrame    = Load("HUD_Pill_Frame");
        sHintBar      = Load("HUD_Hint_Bar");
        sHeartPlaque  = Load("HUD_Heart_Plaque");
        sHeart        = Load("Icon_Heart_Full");
        sStar         = Load("Icon_Star_Gold");
        sSliderTrack  = Load("Slider_Track");
        sSliderFill   = Load("Slider_Fill");
        sSliderHandle = Load("Slider_Handle");
        sToggleBg     = Load("Toggle_Bg");
        sToggleCheck  = Load("Toggle_Checkmark");
        sSqPause      = Load("SqBtn_Pause");
    }

    static void ApplyToScene(string sceneName)
    {
        string path = $"{ScenesDir}/{sceneName}.unity";
        string diskPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, path);
        if (!File.Exists(diskPath))
        {
            Debug.LogWarning($"[VoidSweeperUIKitApplier] Scene tidak ditemukan: {path}");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning($"[VoidSweeperUIKitApplier] Tidak ada Canvas di {sceneName}");
            return;
        }

        switch (sceneName)
        {
            case "MainMenu":    StyleMainMenu(canvas.transform); break;
            case "Story":       StyleStory(canvas.transform); break;
            case "LevelSelect": StyleLevelSelect(canvas.transform); break;
            case "Gameplay":    StyleGameplay(canvas.transform); break;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[VoidSweeperUIKitApplier] Saved: {path}");
    }

    // ------------------------------------------------------------------ MAIN MENU
    static void StyleMainMenu(Transform c)
    {
        var left = FindImage(c, "LeftPanel");
        if (left) left.color = new Color(DeepNavy.r, DeepNavy.g, DeepNavy.b, 0.94f);

        var title = FindTMP(c, "Title");
        if (title)
        {
            title.color = CautionYellow;
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 3f;
        }

        var sub = FindTMP(c, "Subtitle");
        if (sub)
        {
            sub.color = TileCyan;
            sub.fontStyle = FontStyles.Bold;
        }

        var ver = FindTMP(c, "Version");
        if (ver) ver.color = new Color(ShieldWhite.r, ShieldWhite.g, ShieldWhite.b, 0.65f);

        StyleButtonByName(c, "StartButton", false, new Vector2(460, 88));
        StyleButtonByName(c, "OptionsButton", false, new Vector2(460, 86));
        StyleButtonByName(c, "QuitButton", true, new Vector2(460, 86));

        var opt = FindChild(c, "OptionsPanel");
        if (opt)
        {
            var optRT = opt as RectTransform;
            if (optRT) optRT.sizeDelta = new Vector2(920, 680);
            StylePanel(opt.GetComponent<Image>(), sPanelModal);
            StyleModalTitle(opt, "Title", new Vector2(0, 275), new Vector2(360, 58));

            foreach (var lbl in new[] { "VolumeLabel", "FullscreenLabel" })
            {
                var t = FindTMP(opt, lbl);
                if (t) { t.color = ShieldWhite; t.fontStyle = FontStyles.Bold; }
            }

            var slider = opt.GetComponentInChildren<Slider>(true);
            if (slider) StyleSlider(slider);

            var toggle = opt.GetComponentInChildren<Toggle>(true);
            if (toggle) StyleToggle(toggle);

            StyleButtonByName(opt, "ResetButton", true, new Vector2(460, 76));
            StyleButtonByName(opt, "BackButton", false, new Vector2(320, 76));

            AttachModalPolish(opt, true);
        }

        EnsureSceneFadeIn(c);
    }

    // ------------------------------------------------------------------ STORY
    static void StyleStory(Transform c)
    {
        var chapter = FindTMP(c, "ChapterText");
        if (chapter)
        {
            chapter.color = ArcaneInk;
            chapter.fontStyle = FontStyles.Bold;
            chapter.fontSize = 36f;
            var plate = EnsureBacking(chapter.rectTransform, "UIKit_ChapterPlate", sNameplate, new Vector2(48, 12));
            AttachBackdropSync(plate, chapter);
        }

        var illus = FindImage(c, "Illustration");
        if (illus)
        {
            EnsureBacking(illus.rectTransform, "UIKit_IllusFrame", sHintBar, new Vector2(24, 24));
        }

        var box = FindChild(c, "TextBox");
        if (box)
        {
            StylePanel(box.GetComponent<Image>(), sPanelInfo);
            var body = FindTMP(box, "BodyText");
            if (body)
            {
                body.color = ShieldWhite;
                body.rectTransform.offsetMin = new Vector2(42f, 58f);
                body.rectTransform.offsetMax = new Vector2(-42f, -64f);
            }
            var ind = FindTMP(box, "Indicator");
            if (ind)
            {
                ind.color = CautionYellow;
                ind.fontStyle = FontStyles.Bold;
                ind.rectTransform.anchoredPosition = new Vector2(-38f, 20f);
            }
        }

        StyleButtonByName(c, "SkipButton", false, new Vector2(240, 66));
    }

    // ------------------------------------------------------------------ LEVEL SELECT
    static void StyleLevelSelect(Transform c)
    {
        var left = FindImage(c, "LeftPanel");
        if (left) left.color = new Color(DeepNavy.r, DeepNavy.g, DeepNavy.b, 0.94f);

        var title = FindTMP(c, "Title");
        if (title)
        {
            title.color = ArcaneInk;
            title.fontStyle = FontStyles.Bold;
            title.alignment = TextAlignmentOptions.Center;
            title.rectTransform.sizeDelta = new Vector2(340, 52);
            EnsureBacking(title.rectTransform, "UIKit_TitlePlate", sNameplate, new Vector2(24, 10));
        }

        var pname = FindTMP(c, "PlanetName");
        if (pname)
        {
            pname.color = ShieldWhite;
            pname.fontStyle = FontStyles.Bold;
        }

        var status = FindTMP(c, "Status");
        if (status)
        {
            status.color = TileCyan;
            status.fontStyle = FontStyles.Bold;
        }

        var desc = FindTMP(c, "Description");
        if (desc) desc.color = ShieldWhite;

        var stats = FindTMP(c, "Stats");
        if (stats)
        {
            stats.color = ShieldWhite;
            stats.margin = new Vector4(22, 18, 22, 18);
            var well = EnsureBacking(stats.rectTransform, "UIKit_StatsWell", sWellNavy, new Vector2(16, 12));
            AttachBackdropSync(well, stats);
        }

        for (int i = 0; i < 3; i++)
        {
            var st = FindImage(c, "Star" + i);
            if (st && sStar) { st.sprite = sStar; st.preserveAspect = true; }
        }

        StyleButtonByName(c, "StartButton", false, new Vector2(480, 86));
        StyleButtonByName(c, "BackButton", false, new Vector2(300, 68));

        EnsureSceneFadeIn(c);
    }

    // ------------------------------------------------------------------ GAMEPLAY
    static void StyleGameplay(Transform c)
    {
        // Top-Left: Hearts + Yellow Plaque
        var h0 = FindImage(c, "Heart0");
        if (h0 && sHeartPlaque)
        {
            EnsureGroupBacking(c, "UIKit_HeartPlaque", h0.rectTransform, sHeartPlaque,
                new Vector2(26, -26), new Vector2(252, 90), h0.transform.GetSiblingIndex());
        }
        for (int i = 0; i < 3; i++)
        {
            var hi = FindImage(c, "Heart" + i);
            if (hi && sHeart) { hi.sprite = sHeart; hi.preserveAspect = true; }
        }
        var uiMgr = Object.FindAnyObjectByType<UIManager>();
        if (uiMgr && sHeart)
        {
            var sHeartEmpty = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Schweeper/UI/Heart_Empty.png");
            uiMgr.heartFull = sHeart;
            uiMgr.heartEmpty = sHeartEmpty != null ? sHeartEmpty : sHeart;
            EditorUtility.SetDirty(uiMgr);
        }

        // Top-Left: Dash Bar
        var dashBg = FindImage(c, "DashBarBg");
        if (dashBg)
        {
            StylePanel(dashBg, sBarFrame);
            dashBg.rectTransform.anchoredPosition = new Vector2(32, -130);
            dashBg.rectTransform.sizeDelta = new Vector2(310, 48);
            var fill = FindImage(dashBg.transform, "DashFill");
            if (fill && sBarCyan)
            {
                fill.sprite = sBarCyan;
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.rectTransform.offsetMin = new Vector2(8, 6);
                fill.rectTransform.offsetMax = new Vector2(-8, -6);
            }
        }
        var dashText = FindTMP(c, "DashText");
        if (dashText)
        {
            dashText.color = TileCyan;
            dashText.fontStyle = FontStyles.Bold;
            dashText.rectTransform.anchoredPosition = new Vector2(34, -174);
        }

        // Top-Center: Timer Pill
        var timer = FindTMP(c, "Timer");
        if (timer)
        {
            timer.color = CautionYellow;
            timer.fontStyle = FontStyles.Bold;
            timer.fontSize = 46f;
            timer.rectTransform.anchoredPosition = new Vector2(0, -28);
            timer.rectTransform.sizeDelta = new Vector2(220, 62);
            EnsureBacking(timer.rectTransform, "UIKit_Pill_Timer", sPillFrame, new Vector2(36, 14));
        }

        // Top-Center: Toast (auto-hides backing when empty!)
        var toast = FindTMP(c, "Toast");
        if (toast)
        {
            toast.color = VictoryGold;
            toast.fontStyle = FontStyles.Bold;
            toast.fontSize = 32f;
            toast.rectTransform.anchoredPosition = new Vector2(0, -118);
            toast.rectTransform.sizeDelta = new Vector2(680, 56);
            var toastBg = EnsureBacking(toast.rectTransform, "UIKit_ToastPill", sHintBar, new Vector2(44, 14));
            AttachBackdropSync(toastBg, toast);
        }

        // Top-Right: Trash & Drones Pills
        var trash = FindTMP(c, "Trash");
        if (trash)
        {
            trash.color = ShieldWhite;
            trash.fontStyle = FontStyles.Bold;
            trash.fontSize = 32f;
            trash.alignment = TextAlignmentOptions.Center;
            trash.rectTransform.anchoredPosition = new Vector2(-34, -28);
            trash.rectTransform.sizeDelta = new Vector2(330, 52);
            EnsureBacking(trash.rectTransform, "UIKit_Pill_Trash", sPillFrame, new Vector2(28, 12));
        }

        var drones = FindTMP(c, "Drones");
        if (drones)
        {
            drones.color = TileCyan;
            drones.fontStyle = FontStyles.Bold;
            drones.fontSize = 30f;
            drones.alignment = TextAlignmentOptions.Center;
            drones.rectTransform.anchoredPosition = new Vector2(-34, -98);
            drones.rectTransform.sizeDelta = new Vector2(330, 52);
            EnsureBacking(drones.rectTransform, "UIKit_Pill_Drones", sPillFrame, new Vector2(28, 12));
        }

        // Top-Right: On-Screen Pause Button (SqBtn_Pause dari FigCraft UI Kit)
        if (sSqPause && uiMgr)
        {
            Transform existingPause = c.Find("UIKit_PauseBtn");
            GameObject pauseGo = existingPause ? existingPause.gameObject : new GameObject("UIKit_PauseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            var prt = (RectTransform)pauseGo.transform;
            if (!existingPause) prt.SetParent(c, false);
            prt.anchorMin = new Vector2(1f, 1f);
            prt.anchorMax = new Vector2(1f, 1f);
            prt.pivot = new Vector2(1f, 1f);
            prt.anchoredPosition = new Vector2(-396, -24);
            prt.sizeDelta = new Vector2(68, 72);
            var pImg = pauseGo.GetComponent<Image>();
            pImg.sprite = sSqPause;
            pImg.type = Image.Type.Simple;
            pImg.preserveAspect = true;
            pImg.color = Color.white;
            var pBtn = pauseGo.GetComponent<Button>();
            pBtn.targetGraphic = pImg;
            if (pauseGo.GetComponent<UIButtonJuice>() == null) pauseGo.AddComponent<UIButtonJuice>();
            uiMgr.hudPauseButton = pBtn;
            EditorUtility.SetDirty(uiMgr);
        }

        // Bottom-Center: Controls Hint Bar
        var hint = FindTMP(c, "Hint");
        if (hint)
        {
            hint.color = ShieldWhite;
            hint.fontStyle = FontStyles.Bold;
            hint.fontSize = 24f;
            hint.rectTransform.anchoredPosition = new Vector2(0, 24);
            hint.rectTransform.sizeDelta = new Vector2(1320, 48);
            EnsureBacking(hint.rectTransform, "UIKit_HintBar", sHintBar, new Vector2(48, 14));
        }

        // Tutorial Panel (safe margins below top hazard trim + smooth pop-in without blocking scrim)
        var tut = FindChild(c, "TutorialPanel");
        if (tut)
        {
            var tutRT = tut as RectTransform;
            if (tutRT)
            {
                tutRT.anchoredPosition = new Vector2(0, 96);
                tutRT.sizeDelta = new Vector2(1140, 290);
            }
            StylePanel(tut.GetComponent<Image>(), sPanelInfo);
            var tTitle = FindTMP(tut, "Title");
            if (tTitle)
            {
                tTitle.color = CautionYellow;
                tTitle.fontStyle = FontStyles.Bold;
                tTitle.rectTransform.anchoredPosition = new Vector2(40, -64);
            }
            var tBody = FindTMP(tut, "Body");
            if (tBody)
            {
                tBody.color = ShieldWhite;
                tBody.rectTransform.anchoredPosition = new Vector2(40, -118);
                tBody.rectTransform.sizeDelta = new Vector2(1060, 108);
            }
            var tStep = FindTMP(tut, "Step");
            if (tStep)
            {
                tStep.color = TileCyan;
                tStep.fontStyle = FontStyles.Bold;
                tStep.rectTransform.anchoredPosition = new Vector2(-40, -66);
            }
            var tHint = FindTMP(tut, "Hint");
            if (tHint)
            {
                tHint.color = CautionYellow;
                tHint.rectTransform.anchoredPosition = new Vector2(40, 28);
            }
            StyleButtonByName(tut, "ContinueButton", false, new Vector2(220, 68));
            AttachModalPolish(tut, false);
        }

        // End Panel (Level Complete / Game Over)
        var end = FindChild(c, "EndPanel");
        if (end)
        {
            var endRT = end as RectTransform;
            if (endRT) endRT.sizeDelta = new Vector2(940, 680);
            StylePanel(end.GetComponent<Image>(), sPanelModal);
            StyleModalTitle(end, "Title", new Vector2(0, 265), new Vector2(560, 66));

            var s0 = FindImage(end, "Star0");
            if (s0 && sStarPlate)
            {
                EnsureGroupBacking(end, "UIKit_StarPlate", s0.rectTransform, sStarPlate,
                    new Vector2(0, 130), new Vector2(380, 118), s0.transform.GetSiblingIndex());
            }
            for (int i = 0; i < 3; i++)
            {
                var st = FindImage(end, "Star" + i);
                if (st && sStar) { st.sprite = sStar; st.preserveAspect = true; }
            }

            var info = FindTMP(end, "Info");
            if (info)
            {
                info.color = ShieldWhite;
                info.fontStyle = FontStyles.Bold;
                info.rectTransform.anchoredPosition = new Vector2(0, 0);
                info.rectTransform.sizeDelta = new Vector2(780, 118);
                EnsureBacking(info.rectTransform, "UIKit_EndInfoWell", sWellNavy, new Vector2(28, 16));
            }

            StyleButtonByName(end, "ContinueButton", false, new Vector2(420, 78));
            StyleButtonByName(end, "RetryButton", false, new Vector2(360, 74));
            StyleButtonByName(end, "MenuButton", true, new Vector2(360, 74));
            AttachModalPolish(end, true);
        }

        // Pause Panel
        var pause = FindChild(c, "PausePanel");
        if (pause)
        {
            var pRT = pause as RectTransform;
            if (pRT) pRT.sizeDelta = new Vector2(720, 560);
            StylePanel(pause.GetComponent<Image>(), sPanelModal);
            StyleModalTitle(pause, "Title", new Vector2(0, 215), new Vector2(320, 60));

            StyleButtonByName(pause, "ResumeButton", false, new Vector2(400, 76));
            StyleButtonByName(pause, "RetryButton", false, new Vector2(400, 76));
            StyleButtonByName(pause, "MenuButton", true, new Vector2(400, 76));
            AttachModalPolish(pause, true);
        }

        // HUD Juice (heart punch + staggered star pop-in)
        var hudJuice = c.GetComponent<UIHudJuice>() ?? c.gameObject.AddComponent<UIHudJuice>();
        hudJuice.uiManager = uiMgr;

        EnsureSceneFadeIn(c);
    }

    // ------------------------------------------------------------------ HELPERS
    static void StylePanel(Image img, Sprite sprite)
    {
        if (!img || !sprite) return;
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        EditorUtility.SetDirty(img);
    }

    static void StyleModalTitle(Transform panel, string titleName, Vector2 pos, Vector2 plateSize)
    {
        var t = FindTMP(panel, titleName);
        if (!t) return;
        t.color = ArcaneInk;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = plateSize;
        if (t.fontSize > 44f) t.fontSize = 42f;
        EnsureBacking(t.rectTransform, "UIKit_Nameplate", sNameplate, new Vector2(36, 12));
    }

    static void StyleButtonByName(Transform root, string name, bool isDanger, Vector2? overrideSize = null)
    {
        var tr = FindChild(root, name);
        if (!tr) return;
        var btn = tr.GetComponent<Button>();
        if (!btn) return;
        if (overrideSize.HasValue && tr is RectTransform rt) rt.sizeDelta = overrideSize.Value;
        StyleButton(btn, isDanger);
    }

    static void StyleButton(Button btn, bool isDanger)
    {
        var img = btn.targetGraphic as Image ?? btn.GetComponent<Image>();
        if (img)
        {
            img.sprite = isDanger ? sBtnRed : sBtnDef;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            EditorUtility.SetDirty(img);
        }

        if (!isDanger && sBtnHover && sBtnPressed && sBtnDisabled)
        {
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = sBtnHover,
                pressedSprite = sBtnPressed,
                selectedSprite = sBtnHover,
                disabledSprite = sBtnDisabled
            };
        }
        else
        {
            btn.transition = Selectable.Transition.ColorTint;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.90f, 0.90f, 1f);
            cb.pressedColor = new Color(0.76f, 0.76f, 0.76f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.8f);
            btn.colors = cb;
        }

        var label = btn.GetComponentInChildren<TMP_Text>(true);
        if (label)
        {
            label.color = isDanger ? ShieldWhite : ArcaneInk;
            label.fontStyle = FontStyles.Bold;
            EditorUtility.SetDirty(label);
        }

        // Tactile scale & SFX juice
        if (!btn.GetComponent<UIButtonJuice>()) btn.gameObject.AddComponent<UIButtonJuice>();
        EditorUtility.SetDirty(btn);
    }

    static void StyleSlider(Slider slider)
    {
        var bg = FindImage(slider.transform, "Background");
        if (bg && sSliderTrack) { bg.sprite = sSliderTrack; bg.type = Image.Type.Sliced; bg.color = Color.white; }

        if (slider.fillRect)
        {
            var fill = slider.fillRect.GetComponent<Image>();
            if (fill && sSliderFill) { fill.sprite = sSliderFill; fill.type = Image.Type.Sliced; fill.color = Color.white; }
        }

        if (slider.handleRect)
        {
            var h = slider.handleRect.GetComponent<Image>();
            if (h && sSliderHandle)
            {
                h.sprite = sSliderHandle;
                h.type = Image.Type.Simple;
                h.preserveAspect = true;
                h.color = Color.white;
                slider.handleRect.sizeDelta = new Vector2(44f, 0f);
            }
        }
        EditorUtility.SetDirty(slider);
    }

    static void StyleToggle(Toggle toggle)
    {
        var bg = toggle.targetGraphic as Image ?? toggle.GetComponent<Image>();
        if (bg && sToggleBg) { bg.sprite = sToggleBg; bg.type = Image.Type.Sliced; bg.color = Color.white; }

        var chk = toggle.graphic as Image;
        if (chk && sToggleCheck)
        {
            chk.sprite = sToggleCheck;
            chk.type = Image.Type.Simple;
            chk.preserveAspect = true;
            chk.color = CautionYellow;
        }
        if (!toggle.GetComponent<UIButtonJuice>()) toggle.gameObject.AddComponent<UIButtonJuice>();
        EditorUtility.SetDirty(toggle);
    }

    static void AttachModalPolish(Transform panel, bool withBackdropScrim)
    {
        var cg = panel.GetComponent<CanvasGroup>() ?? panel.gameObject.AddComponent<CanvasGroup>();
        var anim = panel.GetComponent<UIModalAnimator>() ?? panel.gameObject.AddComponent<UIModalAnimator>();

        if (withBackdropScrim && panel.parent != null)
        {
            string scrimName = "UIKit_Scrim_" + panel.name;
            Transform existing = panel.parent.Find(scrimName);
            GameObject scrimGO;
            if (existing != null)
            {
                scrimGO = existing.gameObject;
            }
            else
            {
                scrimGO = new GameObject(scrimName, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                scrimGO.transform.SetParent(panel.parent, false);
            }

            var rt = scrimGO.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Tepat di belakang panel modal
            int panelIdx = panel.GetSiblingIndex();
            if (scrimGO.transform.GetSiblingIndex() > panelIdx)
                scrimGO.transform.SetSiblingIndex(panelIdx);

            var img = scrimGO.GetComponent<Image>();
            img.color = ScrimDark;
            img.raycastTarget = true;

            var scrimCG = scrimGO.GetComponent<CanvasGroup>();
            anim.backdropScrim = scrimCG;
            scrimGO.SetActive(panel.gameObject.activeSelf);
        }
    }

    static void EnsureSceneFadeIn(Transform canvas)
    {
        string fadeName = "UIKit_SceneFadeIn";
        Transform existing = canvas.Find(fadeName);
        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject(fadeName, typeof(RectTransform), typeof(Image), typeof(UISceneFadeIn));
            go.transform.SetParent(canvas, false);
        }

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.transform.SetAsLastSibling();

        var img = go.GetComponent<Image>();
        img.color = new Color(0.03f, 0.06f, 0.10f, 0f); // transparan di Editor agar tidak menghalangi preview; Awake() set alpha=1 saat Play
        img.raycastTarget = false;
        go.SetActive(true);
    }

    static GameObject EnsureBacking(RectTransform target, string bgName, Sprite sprite, Vector2 padding)
    {
        if (!target || !sprite || target.parent == null) return null;
        Transform existing = target.parent.Find(bgName);
        RectTransform rt;
        Image img;
        if (existing != null)
        {
            rt = existing as RectTransform;
            img = existing.GetComponent<Image>() ?? existing.gameObject.AddComponent<Image>();
        }
        else
        {
            var go = new GameObject(bgName, typeof(RectTransform), typeof(Image));
            rt = go.GetComponent<RectTransform>();
            rt.SetParent(target.parent, false);
            img = go.GetComponent<Image>();
        }

        rt.anchorMin = target.anchorMin;
        rt.anchorMax = target.anchorMax;
        rt.pivot = target.pivot;
        rt.anchoredPosition = target.anchoredPosition;
        rt.sizeDelta = target.sizeDelta + padding;

        int targetIdx = target.GetSiblingIndex();
        if (rt.GetSiblingIndex() > targetIdx) rt.SetSiblingIndex(targetIdx);

        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        img.raycastTarget = false;
        return rt.gameObject;
    }

    static void AttachBackdropSync(GameObject backingGO, TMP_Text text)
    {
        if (!backingGO || !text) return;
        if (!backingGO.GetComponent<CanvasGroup>()) backingGO.AddComponent<CanvasGroup>();
        var sync = backingGO.GetComponent<UITextBackdropSync>() ?? backingGO.AddComponent<UITextBackdropSync>();
        sync.sourceText = text;
    }

    static void EnsureGroupBacking(Transform parent, string bgName, RectTransform refRect, Sprite sprite, Vector2 pos, Vector2 size, int siblingIndex)
    {
        if (!parent || !refRect || !sprite) return;
        Transform existing = parent.Find(bgName);
        RectTransform rt;
        Image img;
        if (existing != null)
        {
            rt = existing as RectTransform;
            img = existing.GetComponent<Image>() ?? existing.gameObject.AddComponent<Image>();
        }
        else
        {
            var go = new GameObject(bgName, typeof(RectTransform), typeof(Image));
            rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            img = go.GetComponent<Image>();
        }

        rt.anchorMin = refRect.anchorMin;
        rt.anchorMax = refRect.anchorMax;
        rt.pivot = refRect.pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.SetSiblingIndex(Mathf.Max(0, siblingIndex));

        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        img.raycastTarget = false;
    }

    static Transform FindChild(Transform root, string name)
    {
        if (!root) return null;
        var direct = root.Find(name);
        if (direct) return direct;
        foreach (Transform ch in root)
        {
            var found = FindChild(ch, name);
            if (found) return found;
        }
        return null;
    }

    static TMP_Text FindTMP(Transform root, string name)
    {
        var tr = FindChild(root, name);
        return tr ? tr.GetComponent<TMP_Text>() : null;
    }

    static Image FindImage(Transform root, string name)
    {
        var tr = FindChild(root, name);
        return tr ? tr.GetComponent<Image>() : null;
    }
}
