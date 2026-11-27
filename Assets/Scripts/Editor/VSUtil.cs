using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Helper umum untuk builder scene.</summary>
public static class VSUtil
{
    public const string Root = "Assets/Schweeper";

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    public static string DiskPath(string assetPath)
    {
        return Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
    }

    // ------------------------------------------------------------ MATERIAL / PRIMITIVE
    public static Material Mat(string name, Color color, bool unlit = false)
    {
        EnsureFolder(Root + "/Materials");
        string path = Root + "/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
        Shader sh = unlit
            ? Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Color")
            : Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
        if (sh == null) sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != sh) m.shader = sh;
        m.color = color;
        EditorUtility.SetDirty(m);
        return m;
    }

    public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
                                  Material mat, Vector3 euler = default(Vector3))
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.transform.localEulerAngles = euler;
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return g;
    }

    public static GameObject SavePrefab(GameObject root, string assetPath)
    {
        EnsureFolder(Path.GetDirectoryName(assetPath).Replace('\\', '/'));
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, assetPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ------------------------------------------------------------ UI
    public static Canvas CreateCanvas()
    {
        var go = new GameObject("Canvas", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static void CreateEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    public static RectTransform UIRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    public static Image UIImage(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size,
                                Color color, Sprite sprite = null, bool raycast = true)
    {
        var rt = UIRect(name, parent);
        Place(rt, anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    public static TextMeshProUGUI UIText(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size,
                                         string text, float fontSize, TextAlignmentOptions align, Color? color = null)
    {
        var rt = UIRect(name, parent);
        Place(rt, anchor, pos, size);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = color.HasValue ? color.Value : Color.white;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    public static Button UIButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size,
                                  float fontSize = 36f, Color? baseColor = null)
    {
        var rt = UIRect(name, parent);
        Place(rt, anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = Color.white;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        Color c = baseColor.HasValue ? baseColor.Value : new Color(0.12f, 0.25f, 0.5f, 0.9f);
        var cb = btn.colors;
        cb.normalColor = c;
        cb.highlightedColor = Color.Lerp(c, Color.white, 0.3f);
        cb.pressedColor = Color.Lerp(c, Color.black, 0.3f);
        cb.selectedColor = c;
        cb.disabledColor = new Color(0.25f, 0.25f, 0.28f, 0.7f);
        cb.colorMultiplier = 1f;
        btn.colors = cb;

        var txt = UIText(rt, "Label", new Vector2(0.5f, 0.5f), Vector2.zero, size, label, fontSize, TextAlignmentOptions.Center);
        txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
        txt.rectTransform.offsetMin = Vector2.zero; txt.rectTransform.offsetMax = Vector2.zero;
        return btn;
    }

    public static Slider UISlider(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = UIRect(name, parent);
        Place(rt, anchor, pos, size);
        var slider = rt.gameObject.AddComponent<Slider>();

        var bg = UIRect("Background", rt);
        bg.anchorMin = new Vector2(0, 0.3f); bg.anchorMax = new Vector2(1, 0.7f);
        bg.offsetMin = bg.offsetMax = Vector2.zero;
        bg.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.6f);

        var fa = UIRect("Fill Area", rt);
        fa.anchorMin = new Vector2(0, 0.3f); fa.anchorMax = new Vector2(1, 0.7f);
        fa.offsetMin = new Vector2(0, 0); fa.offsetMax = new Vector2(-10, 0);
        var fill = UIRect("Fill", fa);
        fill.sizeDelta = Vector2.zero;
        var fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.color = new Color(0.3f, 0.8f, 1f);

        var ha = UIRect("Handle Slide Area", rt);
        Stretch(ha, 0);
        ha.offsetMin = new Vector2(10, 0); ha.offsetMax = new Vector2(-10, 0);
        var handle = UIRect("Handle", ha);
        handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1);
        handle.sizeDelta = new Vector2(26, 0);
        var hImg = handle.gameObject.AddComponent<Image>();
        hImg.color = Color.white;

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = hImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0; slider.maxValue = 1; slider.value = 0.8f;
        return slider;
    }

    public static Toggle UIToggle(Transform parent, string name, Vector2 anchor, Vector2 pos, float size)
    {
        var rt = UIRect(name, parent);
        Place(rt, anchor, pos, new Vector2(size, size));
        var toggle = rt.gameObject.AddComponent<Toggle>();
        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = new Color(0, 0, 0, 0.6f);
        var check = UIRect("Checkmark", rt);
        Stretch(check, 8);
        var cImg = check.gameObject.AddComponent<Image>();
        cImg.color = new Color(0.3f, 0.8f, 1f);
        toggle.targetGraphic = bg;
        toggle.graphic = cImg;
        toggle.isOn = true;
        return toggle;
    }
}
