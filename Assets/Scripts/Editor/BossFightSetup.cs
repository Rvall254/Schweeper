using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu: Schweeper > Boss > Setup Boss Fight (Mars)
/// Membuat prefab boss dari Sharkbot+Animation.fbx di Assets/Resources/Boss:
///   Sharkbot.prefab, SharkbotMini.prefab, BossHealthBar.prefab (memakai sprite UI Kit), BossFightSystem.prefab, BossFx.mat
/// Aman dijalankan ulang (prefab dibuat ulang; pengaturan manual di prefab akan tertimpa).
/// </summary>
public static class BossFightSetup
{
    const string FbxPath = "Assets/Schweeper/Prefabs/_fbx/Sharkbot+Animation.fbx";
    const string Dir = "Assets/Resources/Boss";
    const string UIKit = "Assets/Schweeper/UI/UIKit/";
    const string GameplayScene = "Assets/Schweeper/Scenes/Gameplay.unity";

    struct ModelInfo
    {
        public bool analyzed;
        public float yaw;
        public string note;
    }

    // ============================================================ MENU
    [MenuItem("Schweeper/Boss/Setup Boss Fight (Mars)", false, 80)]
    public static void Setup()
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbx == null || fbx.GetComponentsInChildren<Renderer>(true).Length == 0)
        {
            EditorUtility.DisplayDialog("Boss Fight",
                "Model boss tidak bisa dibaca:\n" + FbxPath +
                "\n\nPastikan file FBX ada dan benar-benar ter-download (bukan file pointer Git LFS 130 byte). " +
                "Kalau pakai git, jalankan 'git lfs pull' dulu.\n\nSetup tetap bisa dijalankan setelah FBX tersedia.", "OK");
            return;
        }

        EnsureFolder(Dir);
        MakeFxMaterial();

        ModelInfo info = AnalyzeModel(fbx);
        AnimationClip[] clips = LoadClips(FbxPath);

        string bossPath = Dir + "/Sharkbot.prefab";
        string miniPath = Dir + "/SharkbotMini.prefab";
        string barPath = Dir + "/BossHealthBar.prefab";
        string sysPath = Dir + "/BossFightSystem.prefab";

        BuildShark(bossPath, "Sharkbot", fbx, 9f, info.yaw, clips, true);
        BuildShark(miniPath, "SharkbotMini", fbx, 3.4f, info.yaw, clips, false);
        BuildHealthBar(barPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        BuildSystem(sysPath, bossPath, miniPath, barPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string clipNames = clips.Length == 0 ? "(tidak ada klip animasi; hiu memakai goyangan sederhana)" : string.Join(", ", System.Array.ConvertAll(clips, c => c.name));
        string msg =
            "Boss fight siap!\n\n" +
            "Prefab dibuat di " + Dir + ":\nSharkbot, SharkbotMini, BossHealthBar, BossFightSystem.\n\n" +
            "Orientasi model: " + info.note + "\nYaw Offset otomatis = " + info.yaw + "\n" +
            "Klip animasi: " + clipNames + "\n\n" +
            "Cek arah kepala: buka Sharkbot.prefab dan lihat panah biru (+Z). Jika kepala tidak menghadap panah biru, " +
            "ubah 'Yaw Offset' di komponen SharkVisual (coba 0, 90, 180, -90).\n\n" +
            "Tes cepat: menu Schweeper > Boss > Tes Boss Fight (langsung Play).";
        Debug.Log("[Boss Fight] " + msg);
        EditorUtility.DisplayDialog("Boss Fight", msg, "OK");
    }

    [MenuItem("Schweeper/Boss/Tes Boss Fight (langsung Play)", false, 81)]
    public static void TestBossFight()
    {
        if (!File.Exists(VSUtilPath(GameplayScene)))
        {
            EditorUtility.DisplayDialog("Boss Fight", "Scene Gameplay tidak ditemukan:\n" + GameplayScene, "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SessionState.SetBool("Schweeper_BossTest", true);
        EditorSceneManager.OpenScene(GameplayScene);
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Schweeper/Boss/Reset Status Boss (PlayerPrefs)", false, 82)]
    public static void ResetBossStatus()
    {
        foreach (var p in PlanetDatabase.All)
        {
            PlayerPrefs.DeleteKey("vs_stars_" + p.id + "_boss");
            PlayerPrefs.DeleteKey("vs_time_" + p.id + "_boss");
        }
        PlayerPrefs.Save();
        EditorUtility.DisplayDialog("Boss Fight", "Status kemenangan boss direset.", "OK");
    }

    static string VSUtilPath(string assetPath)
    {
        return Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
    }

    // ============================================================ UTIL
    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void MakeFxMaterial()
    {
        string path = Dir + "/BossFx.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) { Debug.LogWarning("[Boss Fight] Shader Sprites/Default tidak ditemukan, efek boss memakai cadangan runtime."); return; }
        AssetDatabase.CreateAsset(new Material(sh), path);
    }

    static AnimationClip[] LoadClips(string fbxPath)
    {
        var list = new List<AnimationClip>();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            var c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview__")) list.Add(c);
        }
        return list.ToArray();
    }

    // ============================================================ ANALISIS MODEL (tebakan arah kepala)
    static ModelInfo AnalyzeModel(GameObject fbx)
    {
        var info = new ModelInfo { analyzed = false, yaw = 0f, note = "tidak bisa dianalisis, memakai Yaw 0" };
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, scene);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;

            var rends = new List<Renderer>();
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                if (r is MeshRenderer || r is SkinnedMeshRenderer) rends.Add(r);
            if (rends.Count == 0) return info;

            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Count; i++) b.Encapsulate(rends[i].bounds);
            bool alongX = b.size.x > b.size.z;

            // kumpulkan titik vertex (bind pose) untuk menebak ujung kepala (ujung yang lebih "tebal")
            var pts = new List<Vector3>();
            foreach (var r in rends)
            {
                Mesh m = null;
                var smr = r as SkinnedMeshRenderer;
                if (smr != null) m = smr.sharedMesh;
                else
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null) m = mf.sharedMesh;
                }
                if (m == null) continue;
                Vector3[] v = m.vertices;
                if (v == null || v.Length == 0) continue;
                int step = Mathf.Max(1, v.Length / 3000);
                for (int i = 0; i < v.Length; i += step)
                    pts.Add(inst.transform.InverseTransformPoint(r.transform.TransformPoint(v[i])));
            }

            string axisName = alongX ? "X" : "Z";
            if (pts.Count < 20)
            {
                info.yaw = alongX ? -90f : 0f;
                info.note = "badan memanjang di sumbu " + axisName + ", arah kepala ditebak (+" + axisName + ")";
                info.analyzed = true;
                return info;
            }

            float lo = alongX ? b.min.x : b.min.z;
            float hi = alongX ? b.max.x : b.max.z;
            const int bins = 6;
            var minY = new float[bins]; var maxY = new float[bins];
            var minL = new float[bins]; var maxL = new float[bins];
            var cnt = new int[bins];
            for (int i = 0; i < bins; i++) { minY[i] = minL[i] = float.MaxValue; maxY[i] = maxL[i] = float.MinValue; }

            foreach (var p in pts)
            {
                float a = alongX ? p.x : p.z;
                float lat = alongX ? p.z : p.x;
                int bi = Mathf.Clamp((int)((a - lo) / Mathf.Max(0.0001f, hi - lo) * bins), 0, bins - 1);
                minY[bi] = Mathf.Min(minY[bi], p.y); maxY[bi] = Mathf.Max(maxY[bi], p.y);
                minL[bi] = Mathf.Min(minL[bi], lat); maxL[bi] = Mathf.Max(maxL[bi], lat);
                cnt[bi]++;
            }

            System.Func<int, float> area = i => cnt[i] > 0 ? (maxY[i] - minY[i]) * (maxL[i] - minL[i]) : 0f;
            float lowEnd = area(0) + area(1);
            float highEnd = area(bins - 1) + area(bins - 2);
            bool headAtHigh = highEnd >= lowEnd;

            if (alongX) info.yaw = headAtHigh ? -90f : 90f;
            else info.yaw = headAtHigh ? 0f : 180f;

            info.analyzed = true;
            info.note = "badan memanjang di sumbu " + axisName + ", kepala ditebak di ujung " + (headAtHigh ? "+" : "-") + axisName + " (tebakan dari ketebalan, bisa salah)";
            return info;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    // ============================================================ PREFAB HIU
    static GameObject NewRoot(string name, Scene scene)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    static void BuildShark(string assetPath, string name, GameObject fbx, float length, float yaw, AnimationClip[] clips, bool boss)
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = NewRoot(name, scene);

            var wrapper = new GameObject("Visual");
            wrapper.transform.SetParent(root.transform, false);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, scene);
            model.transform.SetParent(wrapper.transform, false);
            model.name = "Model";
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;                  // cegah model menghilang saat animasi keluar dari bounds

            var sv = root.AddComponent<SharkVisual>();
            sv.wrapper = wrapper.transform;
            sv.targetLength = length;
            sv.yawOffset = yaw;
            sv.clips = clips;

            if (boss)
            {
                var bc = root.AddComponent<BossController>();
                bc.visual = sv;
                bc.hitRadius = 3.8f;
                bc.hoverRadius = 6.5f;
            }
            else
            {
                var mc = root.AddComponent<MiniShark>();
                mc.visual = sv;
                mc.visualLength = length;
                mc.hitRadius = 1.9f;
                mc.hoverRadius = 3.2f;
            }

            PrefabUtility.SaveAsPrefabAsset(root, assetPath);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    // ============================================================ PREFAB UI NYAWA BOSS
    static Sprite Spr(string file) { return AssetDatabase.LoadAssetAtPath<Sprite>(UIKit + file); }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static TextMeshProUGUI NewText(RectTransform parent, string name, float size, TextAlignmentOptions align, TMP_FontAsset font)
    {
        var rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.text = "";
        if (font != null) t.font = font;
        return t;
    }

    static void BuildHealthBar(string assetPath)
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var rootGO = new GameObject("BossHealthBar", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(rootGO, scene);
            var root = (RectTransform)rootGO.transform;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -108f);
            root.sizeDelta = new Vector2(640f, 112f);

            var group = rootGO.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Bungee-Regular SDF.asset");

            // papan nama
            var plate = NewRect("NamePlate", root);
            plate.anchorMin = plate.anchorMax = new Vector2(0.5f, 1f);
            plate.pivot = new Vector2(0.5f, 1f);
            plate.anchoredPosition = Vector2.zero;
            plate.sizeDelta = new Vector2(380f, 40f);
            var plateImg = plate.gameObject.AddComponent<Image>();
            plateImg.sprite = Spr("Panel_Nameplate.png");
            plateImg.type = plateImg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            plateImg.color = plateImg.sprite != null ? Color.white : new Color(0.05f, 0.06f, 0.1f, 0.85f);
            plateImg.raycastTarget = false;

            var nameText = NewText(plate, "NameText", 22f, TextAlignmentOptions.Center, font);
            nameText.rectTransform.anchorMin = Vector2.zero;
            nameText.rectTransform.anchorMax = Vector2.one;
            nameText.rectTransform.offsetMin = Vector2.zero;
            nameText.rectTransform.offsetMax = Vector2.zero;
            nameText.text = "SHARKBOT LIMBAH";

            // bingkai bar
            var frame = NewRect("Frame", root);
            frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 1f);
            frame.pivot = new Vector2(0.5f, 1f);
            frame.anchoredPosition = new Vector2(0f, -34f);
            frame.sizeDelta = new Vector2(640f, 50f);
            var frameImg = frame.gameObject.AddComponent<Image>();
            frameImg.sprite = Spr("HUD_Bar_Frame.png");
            frameImg.type = frameImg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            frameImg.color = frameImg.sprite != null ? Color.white : new Color(0.05f, 0.06f, 0.1f, 0.85f);
            frameImg.raycastTarget = false;

            Sprite fillSprite = Spr("HUD_Bar_Fill_Red.png");
            var ghost = MakeBarImage(frame, "Ghost", fillSprite, new Color(1f, 0.85f, 0.35f, 0.95f));
            var fill = MakeBarImage(frame, "Fill", fillSprite, Color.white);

            var hp = NewText(frame, "HpText", 20f, TextAlignmentOptions.Center, font);
            hp.rectTransform.anchorMin = Vector2.zero;
            hp.rectTransform.anchorMax = Vector2.one;
            hp.rectTransform.offsetMin = Vector2.zero;
            hp.rectTransform.offsetMax = Vector2.zero;
            hp.text = "20 / 20";

            var state = NewText(root, "StateText", 22f, TextAlignmentOptions.Center, font);
            state.rectTransform.anchorMin = state.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            state.rectTransform.pivot = new Vector2(0.5f, 1f);
            state.rectTransform.anchoredPosition = new Vector2(0f, -88f);
            state.rectTransform.sizeDelta = new Vector2(760f, 28f);

            var bar = rootGO.AddComponent<BossHealthBarUI>();
            bar.fill = fill;
            bar.ghost = ghost;
            bar.nameText = nameText;
            bar.hpText = hp;
            bar.stateText = state;
            bar.group = group;

            PrefabUtility.SaveAsPrefabAsset(rootGO, assetPath);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static Image MakeBarImage(RectTransform parent, string name, Sprite sprite, Color color)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(12f, 12f);
        rt.offsetMax = new Vector2(-12f, -12f);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = sprite != null ? color : (name == "Fill" ? new Color(0.9f, 0.15f, 0.15f, 1f) : color);
        img.raycastTarget = false;
        if (sprite != null)
        {
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
        }
        return img;
    }

    // ============================================================ PREFAB SISTEM
    static void BuildSystem(string sysPath, string bossPath, string miniPath, string barPath)
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var go = NewRoot("BossFightSystem", scene);
            var mgr = go.AddComponent<BossFightManager>();

            var bossGO = AssetDatabase.LoadAssetAtPath<GameObject>(bossPath);
            var miniGO = AssetDatabase.LoadAssetAtPath<GameObject>(miniPath);
            var barGO = AssetDatabase.LoadAssetAtPath<GameObject>(barPath);
            if (bossGO != null) mgr.bossPrefab = bossGO.GetComponent<BossController>();
            if (miniGO != null) mgr.miniPrefab = miniGO.GetComponent<MiniShark>();
            if (barGO != null) mgr.healthBarPrefab = barGO.GetComponent<BossHealthBarUI>();

            PrefabUtility.SaveAsPrefabAsset(go, sysPath);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
