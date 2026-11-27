using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Membuat aset dummy (sprite UI, skybox galaksi, prefab planet).
/// Aset yang SUDAH ADA tidak ditimpa, jadi aman kalau kamu sudah menggantinya dengan aset sendiri.
/// </summary>
public static class VSAssets
{
    public static Sprite HeartFull, HeartEmpty, StarIcon, Arrow, GradientH;
    public static Material GalaxySky;

    public static void EnsureAll()
    {
        VSUtil.EnsureFolder(VSUtil.Root + "/UI");
        VSUtil.EnsureFolder(VSUtil.Root + "/Textures");
        VSUtil.EnsureFolder("Assets/Resources/Planets");
        VSUtil.EnsureFolder("Assets/Resources/Story");

        HeartFull = MakeSprite("Heart_Full", 128, 128, (u, v) => HeartPixel(u, v, true));
        HeartEmpty = MakeSprite("Heart_Empty", 128, 128, (u, v) => HeartPixel(u, v, false));
        StarIcon = MakeSprite("Star", 128, 128, StarPixel);
        Arrow = MakeSprite("Arrow", 128, 128, ArrowPixel);
        GradientH = MakeSprite("Gradient_Left", 256, 4, (u, v) => new Color(0f, 0f, 0.02f, 0.92f * Mathf.Pow(1f - u, 0.8f)));

        GalaxySky = MakeSkybox();
        MakePlanetPrefabs();
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------ SPRITES
    static Sprite MakeSprite(string fileName, int w, int h, Func<float, float, Color> pixel)
    {
        string assetPath = VSUtil.Root + "/UI/" + fileName + ".png";
        if (!File.Exists(VSUtil.DiskPath(assetPath)))
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int sy = 0; sy < 3; sy++)
                    {
                        for (int sx = 0; sx < 3; sx++)
                        {
                            Color c = pixel((x + (sx + 0.5f) / 3f) / w, (y + (sy + 0.5f) / 3f) / h);
                            r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a;
                        }
                    }
                    Color px = a > 0.0001f ? new Color(r / a, g / a, b / a, a / 9f) : new Color(0, 0, 0, 0);
                    tex.SetPixel(x, y, px);
                }
            }
            File.WriteAllBytes(VSUtil.DiskPath(assetPath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    static Color HeartPixel(float u, float v, bool full)
    {
        float x = (u - 0.5f) * 2.7f, y = (v - 0.5f) * 2.7f;
        float t = x * x + y * y - 1f;
        bool inside = t * t * t - x * x * y * y * y <= 0f;
        if (!inside) return new Color(0, 0, 0, 0);
        if (full) return Color.Lerp(new Color(0.8f, 0.1f, 0.2f), new Color(1f, 0.4f, 0.45f), v);
        return new Color(0.2f, 0.2f, 0.26f, 0.9f);
    }

    static Color StarPixel(float u, float v)
    {
        var pts = new Vector2[10];
        for (int k = 0; k < 10; k++)
        {
            float ang = (90f + k * 36f) * Mathf.Deg2Rad;
            float r = (k % 2 == 0) ? 0.47f : 0.19f;
            pts[k] = new Vector2(0.5f + r * Mathf.Cos(ang), 0.52f + r * Mathf.Sin(ang));
        }
        return InPoly(pts, new Vector2(u, v)) ? Color.white : new Color(0, 0, 0, 0);
    }

    static Color ArrowPixel(float u, float v)
    {
        var pts = new Vector2[] { new Vector2(0.5f, 0.95f), new Vector2(0.1f, 0.08f), new Vector2(0.5f, 0.3f), new Vector2(0.9f, 0.08f) };
        return InPoly(pts, new Vector2(u, v)) ? new Color(1f, 0.9f, 0.2f) : new Color(0, 0, 0, 0);
    }

    static bool InPoly(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                inside = !inside;
        }
        return inside;
    }

    // ------------------------------------------------------------ SKYBOX GALAKSI
    static Material MakeSkybox()
    {
        string texPath = VSUtil.Root + "/Textures/Galaxy.png";
        string matPath = VSUtil.Root + "/Materials/Galaxy_Skybox.mat";
        VSUtil.EnsureFolder(VSUtil.Root + "/Materials");

        if (!File.Exists(VSUtil.DiskPath(texPath)))
        {
            int w = 1024, h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Vector3 bandAxis = new Vector3(0.3f, 1f, 0.2f).normalized;
            for (int y = 0; y < h; y++)
            {
                float lat = (y / (float)(h - 1) - 0.5f) * Mathf.PI;
                for (int x = 0; x < w; x++)
                {
                    float lon = (x / (float)w) * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));

                    float n = Fbm(d, 0f), n2 = Fbm(d, 7f);
                    float band = Mathf.Exp(-Mathf.Pow(Vector3.Dot(d, bandAxis), 2f) * 7f);
                    float neb = Mathf.Pow(Mathf.Clamp01((n - 0.38f) * 2.4f), 2f) * (0.2f + band * 1.0f);

                    Color purple = new Color(0.55f, 0.2f, 0.75f);
                    Color blue = new Color(0.15f, 0.4f, 0.95f);
                    Color col = new Color(0.008f, 0.01f, 0.03f) + Color.Lerp(purple, blue, n2) * neb * 0.75f;

                    float h1 = Hash(x, y);
                    if (h1 > 0.9972f) { float s = Mathf.Lerp(0.5f, 1f, Hash(y, x)); col += new Color(s, s, s); }
                    else if (h1 > 0.992f) { col += new Color(0.25f, 0.25f, 0.3f); }
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(col.r), Mathf.Clamp01(col.g), Mathf.Clamp01(col.b)));
                }
            }
            File.WriteAllBytes(VSUtil.DiskPath(texPath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
        }

        var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m == null)
        {
            Shader sh = Shader.Find("Skybox/Panoramic");
            if (sh == null) return null;
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, matPath);
        }
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        m.SetFloat("_Exposure", 1.1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static float Fbm(Vector3 d, float seed)
    {
        float v = 0f, amp = 0.5f, sum = 0f, s = 1.5f;
        for (int o = 0; o < 4; o++)
        {
            float a = Mathf.PerlinNoise(d.x * s + 20f + seed, d.y * s + 20f);
            float b = Mathf.PerlinNoise(d.y * s + 30f, d.z * s + 30f + seed);
            float c = Mathf.PerlinNoise(d.z * s + 40f + seed, d.x * s + 40f);
            v += amp * (a + b + c) / 3f;
            sum += amp; amp *= 0.5f; s *= 2f;
        }
        return v / sum;
    }

    static float Hash(int x, int y)
    {
        float f = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
        return f - Mathf.Floor(f);
    }

    // ------------------------------------------------------------ PLANET PREFAB DUMMY
    // Nama file = id planet (huruf kecil). Ganti prefab ini dengan modelmu (Bumi/Bulan/Mars).
    static void MakePlanetPrefabs()
    {
        PlanetPrefab("sun", new Color(1f, 0.85f, 0.25f), true, false);
        PlanetPrefab("mercury", new Color(0.6f, 0.58f, 0.55f), false, false);
        PlanetPrefab("venus", new Color(0.9f, 0.7f, 0.4f), false, false);
        PlanetPrefab("earth", new Color(0.2f, 0.5f, 0.85f), false, false);
        PlanetPrefab("moon", new Color(0.72f, 0.72f, 0.75f), false, false);
        PlanetPrefab("mars", new Color(0.8f, 0.35f, 0.2f), false, false);
        PlanetPrefab("jupiter", new Color(0.8f, 0.6f, 0.45f), false, false);
        PlanetPrefab("saturn", new Color(0.85f, 0.75f, 0.5f), false, true);
        PlanetPrefab("uranus", new Color(0.55f, 0.85f, 0.9f), false, false);
        PlanetPrefab("neptune", new Color(0.25f, 0.35f, 0.9f), false, false);
    }

    static void PlanetPrefab(string id, Color color, bool unlit, bool ring)
    {
        string path = "Assets/Resources/Planets/" + id + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;   // jangan timpa aset buatan user

        var root = new GameObject(id);
        Material m = VSUtil.Mat("Planet_" + id, color, unlit);
        VSUtil.Prim(PrimitiveType.Sphere, "Model", root.transform, Vector3.zero, Vector3.one, m);
        if (ring)
        {
            Material rm = VSUtil.Mat("Planet_saturn_ring", new Color(0.75f, 0.68f, 0.5f), true);
            VSUtil.Prim(PrimitiveType.Cylinder, "Ring", root.transform, Vector3.zero, new Vector3(2.2f, 0.01f, 2.2f), rm);
        }
        VSUtil.SavePrefab(root, path);
    }
}
