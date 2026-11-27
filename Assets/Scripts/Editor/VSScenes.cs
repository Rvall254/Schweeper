using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Membangun scene: MainMenu, Story, LevelSelect, Gameplay.</summary>
public static class VSScenes
{
    static readonly Color Accent = new Color(0.1f, 0.5f, 0.9f, 0.92f);
    static readonly Color Cyan = new Color(0.3f, 0.9f, 1f);
    static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
    static readonly Color PanelDark = new Color(0.03f, 0.05f, 0.12f, 0.92f);

    // ------------------------------------------------------------ COMMON
    static string ScenePath(string name) { return VSUtil.Root + "/Scenes/" + name + ".unity"; }

    static Scene NewScene()
    {
        VSUtil.EnsureFolder(VSUtil.Root + "/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.55f);
        if (VSAssets.GalaxySky != null) RenderSettings.skybox = VSAssets.GalaxySky;
        return scene;
    }

    static void SaveScene(Scene scene, string name) { EditorSceneManager.SaveScene(scene, ScenePath(name)); }

    static Camera MakeCamera(float fov)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = VSAssets.GalaxySky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.07f);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 1000f;
        go.AddComponent<AudioListener>();
        return cam;
    }

    static void MakeLight(float intensity, Vector3 euler)
    {
        var go = new GameObject("Directional Light");
        var l = go.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = intensity;
        go.transform.rotation = Quaternion.Euler(euler);
    }

    // ------------------------------------------------------------ TATA SURYA
    class Body
    {
        public string id, parent;
        public float radius, speed, size, start, focus;
        public Body(string id, string parent, float radius, float speed, float size, float start, float focus)
        { this.id = id; this.parent = parent; this.radius = radius; this.speed = speed; this.size = size; this.start = start; this.focus = focus; }
    }

    static readonly Body[] Bodies = new Body[]
    {
        new Body("mercury", null,    8f, 24f, 0.9f,  20f,  5f),
        new Body("venus",   null,   12f, 17f, 1.5f, 110f,  6f),
        new Body("earth",   null,   17f, 12f, 1.8f, 200f,  8f),
        new Body("moon",    "earth", 4.5f, 60f, 0.55f, 30f, 4f),
        new Body("mars",    null,   23f, 9.5f, 1.3f, 300f,  6f),
        new Body("jupiter", null,   31f, 6f,  4.2f,  60f, 14f),
        new Body("saturn",  null,   39f, 4.6f, 3.6f, 150f, 13f),
        new Body("uranus",  null,   45f, 3.3f, 2.4f, 250f,  9f),
        new Body("neptune", null,   50f, 2.7f, 2.3f, 330f,  9f),
    };

    static void BuildSolarSystem(bool selectable)
    {
        var root = new GameObject("SolarSystem").transform;

        var sun = new GameObject("sun");
        sun.transform.SetParent(root, false);
        var sunPV = sun.AddComponent<PlanetVisual>();
        sunPV.planetId = "sun"; sunPV.diameter = 7f; sunPV.spinDegreesPerSecond = 3f;

        Material ringMat = VSUtil.Mat("OrbitRing", new Color(0.3f, 0.4f, 0.65f), true);
        // Jadikan Transparent agar tidak menulis depth/normal dan tidak terkena full-screen outline
        ringMat.SetFloat("_Surface", 1f);
        ringMat.SetFloat("_ZWrite", 0f);
        ringMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        ringMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        ringMat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        ringMat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        ringMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        ringMat.SetOverrideTag("RenderType", "Transparent");
        ringMat.renderQueue = (int)RenderQueue.Transparent;
        var nodes = new Dictionary<string, Transform>();

        foreach (var b in Bodies)
        {
            Transform parent = b.parent == null ? root : nodes[b.parent];
            var go = new GameObject(b.id);
            go.transform.SetParent(parent, false);
            nodes[b.id] = go.transform;

            float a = b.start * Mathf.Deg2Rad;
            go.transform.localPosition = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * b.radius;

            var orbit = go.AddComponent<OrbitBody>();
            orbit.radius = b.radius; orbit.degreesPerSecond = b.speed; orbit.startAngle = b.start;

            var pv = go.AddComponent<PlanetVisual>();
            pv.planetId = b.id; pv.diameter = b.size; pv.spinDegreesPerSecond = 10f;

            MakeRing(parent, b.radius, ringMat, b.parent == null ? 0.25f : 0.08f);

            if (selectable)
            {
                var sc = go.AddComponent<SphereCollider>();
                sc.radius = b.id == "moon" ? 1.2f : Mathf.Max(b.size * 0.7f, 2.2f);

                var node = go.AddComponent<PlanetNode>();
                node.planetId = b.id;
                node.focusDistance = b.focus;

                var lg = new GameObject("Label");
                lg.transform.SetParent(go.transform, false);
                var tmp = lg.AddComponent<TextMeshPro>();
                tmp.text = b.id;
                tmp.fontSize = 10f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                var bb = lg.AddComponent<Billboard>();
                bb.baseOffset = b.size * 0.5f + 0.3f;
                node.label = tmp;
            }
        }
    }

    static void MakeRing(Transform parent, float radius, Material mat, float width)
    {
        var g = new GameObject("OrbitRing");
        g.transform.SetParent(parent, false);
        var lr = g.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        int n = 128;
        lr.positionCount = n;
        lr.widthMultiplier = width;
        lr.sharedMaterial = mat;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * radius);
        }
    }

    // ------------------------------------------------------------ MAIN MENU
    public static void BuildMainMenu()
    {
        var scene = NewScene();
        var cam = MakeCamera(45f);
        MakeLight(1.1f, new Vector3(50f, -30f, 0f));
        BuildSolarSystem(false);

        var ctrlGO = new GameObject("MainMenuController");
        var mc = ctrlGO.AddComponent<MainMenuController>();
        mc.cam = cam;
        mc.shiftFraction = 0.38f;

        var canvas = VSUtil.CreateCanvas();
        Transform c = canvas.transform;
        VSUtil.CreateEventSystem();

        // panel kiri (gradasi gelap)
        var left = VSUtil.UIImage(c, "LeftPanel", new Vector2(0, 0.5f), Vector2.zero, new Vector2(820, 0), Color.white, VSAssets.GradientH, false);
        left.rectTransform.anchorMin = new Vector2(0, 0);
        left.rectTransform.anchorMax = new Vector2(0, 1);
        left.rectTransform.sizeDelta = new Vector2(820, 0);

        VSUtil.UIText(c, "Title", new Vector2(0, 1), new Vector2(80, -110), new Vector2(740, 130), "SCHWEEPER", 100, TextAlignmentOptions.Left);
        VSUtil.UIText(c, "Subtitle", new Vector2(0, 1), new Vector2(84, -240), new Vector2(740, 50), "Bersihkan sampah di seluruh tata surya", 34, TextAlignmentOptions.Left, Cyan);

        var start = VSUtil.UIButton(c, "StartButton", "Start Game", new Vector2(0, 0.5f), new Vector2(80, 40), new Vector2(480, 90), 42f, Accent);
        var options = VSUtil.UIButton(c, "OptionsButton", "Options", new Vector2(0, 0.5f), new Vector2(80, -70), new Vector2(480, 90), 42f);
        var quit = VSUtil.UIButton(c, "QuitButton", "Quit Game", new Vector2(0, 0.5f), new Vector2(80, -180), new Vector2(480, 90), 42f, new Color(0.5f, 0.15f, 0.15f, 0.9f));
        VSUtil.UIText(c, "Version", new Vector2(0, 0), new Vector2(80, 30), new Vector2(600, 40), "Prototype v0.2", 26, TextAlignmentOptions.Left, new Color(1, 1, 1, 0.5f));

        // panel options
        var panel = VSUtil.UIImage(c, "OptionsPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 640), PanelDark);
        Transform pt = panel.transform;
        VSUtil.UIText(pt, "Title", new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(800, 80), "OPTIONS", 60, TextAlignmentOptions.Center);
        VSUtil.UIText(pt, "VolumeLabel", new Vector2(0.5f, 0.5f), new Vector2(-290, 130), new Vector2(300, 50), "Volume", 36, TextAlignmentOptions.Left);
        var vol = VSUtil.UISlider(pt, "VolumeSlider", new Vector2(0.5f, 0.5f), new Vector2(90, 130), new Vector2(480, 40));
        VSUtil.UIText(pt, "FullscreenLabel", new Vector2(0.5f, 0.5f), new Vector2(-290, 30), new Vector2(300, 50), "Fullscreen", 36, TextAlignmentOptions.Left);
        var fs = VSUtil.UIToggle(pt, "FullscreenToggle", new Vector2(0.5f, 0.5f), new Vector2(-90, 30), 48f);
        var reset = VSUtil.UIButton(pt, "ResetButton", "Reset Progress", new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(520, 80), 36f, new Color(0.5f, 0.2f, 0.15f, 0.9f));
        var back = VSUtil.UIButton(pt, "BackButton", "Kembali", new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(320, 80), 36f);

        mc.startButton = start; mc.optionsButton = options; mc.quitButton = quit;
        mc.optionsPanel = panel.gameObject;
        mc.volumeSlider = vol; mc.fullscreenToggle = fs;
        mc.resetButton = reset; mc.resetLabel = reset.GetComponentInChildren<TMP_Text>();
        mc.optionsBackButton = back;
        panel.gameObject.SetActive(false);

        SaveScene(scene, SceneNames.MainMenu);
    }

    // ------------------------------------------------------------ STORY
    public static void BuildStory()
    {
        var scene = NewScene();
        MakeCamera(45f);

        var ctrlGO = new GameObject("StoryController");
        var sc = ctrlGO.AddComponent<StoryController>();

        var canvas = VSUtil.CreateCanvas();
        Transform c = canvas.transform;
        VSUtil.CreateEventSystem();

        var bg = VSUtil.UIImage(c, "Background", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.1f), null, false);
        VSUtil.Stretch(bg.rectTransform, 0f);

        var chapter = VSUtil.UIText(c, "ChapterText", new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1500, 70), "", 46, TextAlignmentOptions.Center, Gold);

        var illus = VSUtil.UIImage(c, "Illustration", new Vector2(0.5f, 1), new Vector2(0, -115), new Vector2(1500, 590), Color.gray, null, false);
        var hint = VSUtil.UIText(illus.transform, "ArtHint", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 300), "[ ILUSTRASI ]", 40, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.55f));

        var box = VSUtil.UIImage(c, "TextBox", new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1500, 290), new Color(0, 0, 0, 0.78f), null, false);
        var body = VSUtil.UIText(box.transform, "BodyText", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, "", 40, TextAlignmentOptions.TopLeft);
        VSUtil.Stretch(body.rectTransform, 30f);
        body.rectTransform.offsetMin = new Vector2(30f, 55f);
        var indicator = VSUtil.UIText(box.transform, "Indicator", new Vector2(1, 0), new Vector2(-30, 15), new Vector2(900, 40), "Tekan SPASI / klik untuk lanjut", 26, TextAlignmentOptions.Right, Gold);

        var skip = VSUtil.UIButton(c, "SkipButton", "Lewati >>", new Vector2(1, 1), new Vector2(-40, -30), new Vector2(240, 64), 28f, new Color(0.1f, 0.1f, 0.15f, 0.85f));

        var fade = VSUtil.UIImage(c, "FadeOverlay", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.black, null, false);
        VSUtil.Stretch(fade.rectTransform, 0f);

        sc.background = bg; sc.illustration = illus; sc.artHintText = hint;
        sc.chapterText = chapter; sc.bodyText = body; sc.indicatorText = indicator;
        sc.skipButton = skip; sc.fadeOverlay = fade;

        SaveScene(scene, SceneNames.Story);
    }

    // ------------------------------------------------------------ LEVEL SELECT
    public static void BuildLevelSelect()
    {
        var scene = NewScene();
        var cam = MakeCamera(45f);
        MakeLight(1.1f, new Vector3(50f, -30f, 0f));
        BuildSolarSystem(true);

        var ctrlGO = new GameObject("LevelSelectController");
        var lc = ctrlGO.AddComponent<LevelSelectController>();
        lc.cam = cam;
        lc.overviewShift = 0.38f;

        var canvas = VSUtil.CreateCanvas();
        Transform c = canvas.transform;
        VSUtil.CreateEventSystem();

        var left = VSUtil.UIImage(c, "LeftPanel", new Vector2(0, 0.5f), Vector2.zero, new Vector2(820, 0), Color.white, VSAssets.GradientH, false);
        left.rectTransform.anchorMin = new Vector2(0, 0);
        left.rectTransform.anchorMax = new Vector2(0, 1);
        left.rectTransform.sizeDelta = new Vector2(820, 0);

        var title = VSUtil.UIText(c, "Title", new Vector2(0, 1), new Vector2(70, -50), new Vector2(700, 60), "PILIH PLANET", 40, TextAlignmentOptions.Left, Cyan);
        var nameT = VSUtil.UIText(c, "PlanetName", new Vector2(0, 1), new Vector2(70, -115), new Vector2(720, 90), "", 62, TextAlignmentOptions.Left);
        var status = VSUtil.UIText(c, "Status", new Vector2(0, 1), new Vector2(70, -210), new Vector2(700, 50), "", 32, TextAlignmentOptions.Left, Gold);

        var stars = new Image[3];
        for (int i = 0; i < 3; i++)
            stars[i] = VSUtil.UIImage(c, "Star" + i, new Vector2(0, 1), new Vector2(70 + i * 64, -270), new Vector2(56, 56), new Color(0.3f, 0.3f, 0.35f), VSAssets.StarIcon, false);

        var desc = VSUtil.UIText(c, "Description", new Vector2(0, 1), new Vector2(70, -350), new Vector2(640, 230), "", 30, TextAlignmentOptions.TopLeft);
        var stats = VSUtil.UIText(c, "Stats", new Vector2(0, 1), new Vector2(70, -600), new Vector2(640, 220), "", 30, TextAlignmentOptions.TopLeft, new Color(0.85f, 0.92f, 1f));

        var startBtn = VSUtil.UIButton(c, "StartButton", "MULAI PEMBERSIHAN", new Vector2(0, 0), new Vector2(70, 130), new Vector2(520, 90), 36f, Accent);
        var backBtn = VSUtil.UIButton(c, "BackButton", "< Menu Utama", new Vector2(0, 0), new Vector2(70, 40), new Vector2(300, 64), 28f);

        lc.titleText = title; lc.nameText = nameT; lc.statusText = status; lc.descText = desc; lc.statsText = stats;
        lc.starImages = stars; lc.startButton = startBtn; lc.startLabel = startBtn.GetComponentInChildren<TMP_Text>();
        lc.backButton = backBtn;

        SaveScene(scene, SceneNames.LevelSelect);
    }

    // ------------------------------------------------------------ GAMEPLAY
    static T LoadComp<T>(string prefabName) where T : Component
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(VSUtil.Root + "/Prefabs/" + prefabName + ".prefab");
        return go != null ? go.GetComponent<T>() : null;
    }

    public static bool BuildGameplay()
    {
        var shipAsset = AssetDatabase.LoadAssetAtPath<GameObject>(VSUtil.Root + "/Prefabs/Mothership.prefab");
        var clusters = new DebrisCluster[] {
            LoadComp<DebrisCluster>("DebrisCluster_1"), LoadComp<DebrisCluster>("DebrisCluster_2"), LoadComp<DebrisCluster>("DebrisCluster_3") };
        var asteroids = new Asteroid[] {
            LoadComp<Asteroid>("Asteroid_1"), LoadComp<Asteroid>("Asteroid_2"), LoadComp<Asteroid>("Asteroid_3") };

        bool missing = shipAsset == null;
        foreach (var c in clusters) if (c == null) missing = true;
        foreach (var a in asteroids) if (a == null) missing = true;
        if (missing)
        {
            EditorUtility.DisplayDialog("Prefab tidak ditemukan",
                "Scene Gameplay butuh prefab di Assets/Schweeper/Prefabs:\nMothership, DebrisCluster_1..3, Asteroid_1..3.\n\nScene Gameplay dilewati.", "OK");
            return false;
        }

        var scene = NewScene();
        var cam = MakeCamera(60f);
        MakeLight(1.2f, new Vector3(50f, -30f, 0f));

        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.playAreaRadius = 70f;

        // --- kapal
        var shipGO = (GameObject)PrefabUtility.InstantiatePrefab(shipAsset);
        shipGO.transform.position = Vector3.zero;
        var ship = shipGO.GetComponent<Mothership>();

        var trailGO = new GameObject("DashTrail");
        trailGO.transform.SetParent(shipGO.transform, false);
        trailGO.transform.localPosition = new Vector3(0f, 0f, -1.5f);
        var trail = trailGO.AddComponent<TrailRenderer>();
        trail.time = 0.35f;
        trail.startWidth = 1.4f; trail.endWidth = 0f;
        trail.sharedMaterial = VSUtil.Mat("DashTrail", Cyan, true);
        trail.startColor = Cyan; trail.endColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0f);
        trail.emitting = false;
        ship.dashTrail = trail;

        // --- kamera
        var follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.target = shipGO.transform;
        cam.transform.position = follow.offset;
        cam.transform.rotation = Quaternion.LookRotation(-follow.offset.normalized, Vector3.up);
        var input = cam.gameObject.AddComponent<PlayerInput>();
        input.cam = cam; input.mothership = ship;

        // --- level
        var sp = new GameObject("LevelSpawner").AddComponent<LevelSpawner>();
        sp.clusterPrefabs = clusters; sp.asteroidPrefabs = asteroids;

        new GameObject("PlanetBackdrop").AddComponent<PlanetBackdrop>();

        var starsGO = new GameObject("StarField");
        var sf = starsGO.AddComponent<StarField>();
        sf.material = VSUtil.Mat("Star", Color.white, true);

        var bound = new GameObject("PlayAreaBoundary");
        var lr = bound.AddComponent<LineRenderer>();
        int n = 120; lr.positionCount = n; lr.loop = true; lr.useWorldSpace = true; lr.widthMultiplier = 0.5f;
        lr.sharedMaterial = VSUtil.Mat("Boundary", new Color(1f, 0.25f, 0.25f), true);
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * 70f, 0f, Mathf.Sin(a) * 70f));
        }

        BuildGameplayUI(cam);

        SaveScene(scene, SceneNames.Gameplay);
        return true;
    }

    static void BuildGameplayUI(Camera cam)
    {
        var canvas = VSUtil.CreateCanvas();
        Transform c = canvas.transform;
        VSUtil.CreateEventSystem();

        var uiGO = new GameObject("UIManager");
        var ui = uiGO.AddComponent<UIManager>();
        var tut = new GameObject("TutorialManager").AddComponent<TutorialManager>();

        // efek kena damage (paling bawah)
        var flash = VSUtil.UIImage(c, "DamageFlash", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(1, 0, 0, 0), null, false);
        VSUtil.Stretch(flash.rectTransform, 0f);

        // heart
        var hearts = new Image[3];
        for (int i = 0; i < 3; i++)
            hearts[i] = VSUtil.UIImage(c, "Heart" + i, new Vector2(0, 1), new Vector2(40 + i * 76, -40), new Vector2(64, 64), Color.white, VSAssets.HeartFull, false);

        // dash bar
        var dashBg = VSUtil.UIImage(c, "DashBarBg", new Vector2(0, 1), new Vector2(40, -120), new Vector2(300, 22), new Color(0, 0, 0, 0.6f), null, false);
        var fillRT = VSUtil.UIRect("DashFill", dashBg.transform);
        fillRT.anchorMin = new Vector2(0, 0); fillRT.anchorMax = new Vector2(1, 1);
        fillRT.pivot = new Vector2(0f, 0.5f);
        fillRT.offsetMin = new Vector2(3, 3); fillRT.offsetMax = new Vector2(-3, -3);
        var fillImg = fillRT.gameObject.AddComponent<Image>();
        fillImg.color = Cyan; fillImg.raycastTarget = false;
        var dashText = VSUtil.UIText(c, "DashText", new Vector2(0, 1), new Vector2(40, -148), new Vector2(420, 34), "DASH [SHIFT] SIAP", 24, TextAlignmentOptions.Left, Cyan);

        var timer = VSUtil.UIText(c, "Timer", new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(300, 70), "00:00", 56, TextAlignmentOptions.Center);
        var trash = VSUtil.UIText(c, "Trash", new Vector2(1, 1), new Vector2(-40, -30), new Vector2(500, 50), "Sampah", 38, TextAlignmentOptions.Right);
        var drones = VSUtil.UIText(c, "Drones", new Vector2(1, 1), new Vector2(-40, -85), new Vector2(500, 50), "Drone", 34, TextAlignmentOptions.Right);
        var toast = VSUtil.UIText(c, "Toast", new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(1000, 60), "", 38, TextAlignmentOptions.Center, Gold);
        VSUtil.UIText(c, "Hint", new Vector2(0.5f, 0), new Vector2(0, 25), new Vector2(1500, 50),
            "WASD / Panah: gerak   |   SHIFT: dash   |   Klik tumpukan sampah: kirim drone   |   ESC: pause", 26, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.6f));

        // --- tutorial
        var tpanel = VSUtil.UIImage(c, "TutorialPanel", new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(1100, 250), new Color(0.02f, 0.05f, 0.12f, 0.9f), null, false);
        Transform tp = tpanel.transform;
        var tTitle = VSUtil.UIText(tp, "Title", new Vector2(0, 1), new Vector2(30, -20), new Vector2(800, 50), "", 40, TextAlignmentOptions.Left, Gold);
        var tBody = VSUtil.UIText(tp, "Body", new Vector2(0, 1), new Vector2(30, -75), new Vector2(1040, 110), "", 30, TextAlignmentOptions.TopLeft);
        var tStep = VSUtil.UIText(tp, "Step", new Vector2(1, 1), new Vector2(-30, -20), new Vector2(150, 40), "", 26, TextAlignmentOptions.Right, new Color(1, 1, 1, 0.6f));
        var tHint = VSUtil.UIText(tp, "Hint", new Vector2(0, 0), new Vector2(30, 18), new Vector2(700, 36), "", 24, TextAlignmentOptions.Left, Cyan);
        var tBtn = VSUtil.UIButton(tp, "ContinueButton", "Lanjut", new Vector2(1, 0), new Vector2(-30, 18), new Vector2(220, 60), 30f, Accent);
        var arrow = VSUtil.UIImage(c, "TutorialArrow", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80), Color.white, VSAssets.Arrow, false);
        arrow.gameObject.SetActive(false);

        tut.panel = tpanel.gameObject; tut.titleText = tTitle; tut.bodyText = tBody; tut.stepText = tStep;
        tut.hintText = tHint; tut.continueButton = tBtn; tut.arrow = arrow.rectTransform; tut.cam = cam;

        // --- layar hasil
        var end = VSUtil.UIImage(c, "EndPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 640), PanelDark);
        Transform et = end.transform;
        var eTitle = VSUtil.UIText(et, "Title", new Vector2(0.5f, 0.5f), new Vector2(0, 240), new Vector2(860, 100), "", 68, TextAlignmentOptions.Center, Gold);
        var eStars = new Image[3];
        for (int i = 0; i < 3; i++)
            eStars[i] = VSUtil.UIImage(et, "Star" + i, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 100, 130), new Vector2(84, 84), new Color(0.25f, 0.25f, 0.3f), VSAssets.StarIcon, false);
        var eInfo = VSUtil.UIText(et, "Info", new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(820, 140), "", 38, TextAlignmentOptions.Center);
        var bCont = VSUtil.UIButton(et, "ContinueButton", "Lanjut", new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(420, 80), 38f, Accent);
        var bRetry = VSUtil.UIButton(et, "RetryButton", "Coba Lagi", new Vector2(0.5f, 0.5f), new Vector2(-210, -215), new Vector2(380, 76), 34f);
        var bMenu = VSUtil.UIButton(et, "MenuButton", "Menu Utama", new Vector2(0.5f, 0.5f), new Vector2(210, -215), new Vector2(380, 76), 34f);
        end.gameObject.SetActive(false);

        // --- pause
        var pause = VSUtil.UIImage(c, "PausePanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 520), PanelDark);
        Transform pt = pause.transform;
        VSUtil.UIText(pt, "Title", new Vector2(0.5f, 0.5f), new Vector2(0, 190), new Vector2(600, 80), "PAUSE", 64, TextAlignmentOptions.Center);
        var pResume = VSUtil.UIButton(pt, "ResumeButton", "Lanjutkan", new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(420, 80), 36f, Accent);
        var pRetry = VSUtil.UIButton(pt, "RetryButton", "Ulangi Level", new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(420, 80), 36f);
        var pMenu = VSUtil.UIButton(pt, "MenuButton", "Menu Utama", new Vector2(0.5f, 0.5f), new Vector2(0, -160), new Vector2(420, 80), 36f);
        pause.gameObject.SetActive(false);

        // --- sambungkan ke UIManager
        ui.heartImages = hearts; ui.heartFull = VSAssets.HeartFull; ui.heartEmpty = VSAssets.HeartEmpty;
        ui.dashFill = fillRT; ui.dashFillImage = fillImg; ui.dashText = dashText;
        ui.timerText = timer; ui.trashText = trash; ui.dronesText = drones; ui.toastText = toast; ui.damageFlash = flash;
        ui.endPanel = end.gameObject; ui.endTitleText = eTitle; ui.endInfoText = eInfo; ui.endStars = eStars;
        ui.continueButton = bCont; ui.retryButton = bRetry; ui.menuButton = bMenu;
        ui.pausePanel = pause.gameObject; ui.resumeButton = pResume; ui.pauseRetryButton = pRetry; ui.pauseMenuButton = pMenu;
    }

    // ------------------------------------------------------------ BUILD SETTINGS
    public static void SetupBuildSettings()
    {
        string[] ours = { SceneNames.MainMenu, SceneNames.Story, SceneNames.LevelSelect, SceneNames.Gameplay };
        var list = new List<EditorBuildSettingsScene>();
        var used = new HashSet<string>();
        foreach (var n in ours)
        {
            string p = ScenePath(n);
            if (System.IO.File.Exists(VSUtil.DiskPath(p))) { list.Add(new EditorBuildSettingsScene(p, true)); used.Add(p); }
        }
        foreach (var s in EditorBuildSettings.scenes)
            if (!used.Contains(s.path)) list.Add(new EditorBuildSettingsScene(s.path, false));   // scene lama tetap ada tapi nonaktif
        EditorBuildSettings.scenes = list.ToArray();
    }

    public static void OpenMainMenu()
    {
        string p = ScenePath(SceneNames.MainMenu);
        if (System.IO.File.Exists(VSUtil.DiskPath(p))) EditorSceneManager.OpenScene(p);
    }
}
