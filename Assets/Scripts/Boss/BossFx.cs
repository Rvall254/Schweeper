using UnityEngine;

/// <summary>
/// Helper efek visual prosedural (strip peringatan, ring, serpihan, gelombang kejut).
/// Memakai material Resources/Boss/BossFx (dibuat oleh menu Schweeper > Boss > Setup) atau shader Sprites/Default.
/// Jika material tidak ada, efek dilewati tanpa error.
/// </summary>
public static class BossFx
{
    static Material fxMat;
    static Mesh discMesh, quadMesh, cubeMesh;
    static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

    public static Material FxMaterial
    {
        get
        {
            if (fxMat == null)
            {
                fxMat = Resources.Load<Material>("Boss/BossFx");
                if (fxMat == null)
                {
                    Shader sh = Shader.Find("Sprites/Default");
                    if (sh != null) fxMat = new Material(sh);
                }
            }
            return fxMat;
        }
    }

    // ------------------------------------------------------------ mesh
    /// <summary>Cakram datar (radius 1) menghadap atas.</summary>
    public static Mesh DiscMesh
    {
        get
        {
            if (discMesh == null)
            {
                const int seg = 40;
                var verts = new Vector3[seg + 1];
                var tris = new int[seg * 3];
                verts[0] = Vector3.zero;
                for (int i = 0; i < seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    verts[i + 1] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                }
                for (int i = 0; i < seg; i++)
                {
                    tris[i * 3] = 0;
                    tris[i * 3 + 1] = ((i + 1) % seg) + 1;
                    tris[i * 3 + 2] = i + 1;
                }
                discMesh = new Mesh { name = "BossDisc" };
                discMesh.vertices = verts;
                discMesh.triangles = tris;
                discMesh.RecalculateBounds();
            }
            return discMesh;
        }
    }

    /// <summary>Strip datar: lebar 1 (X), panjang 1 (Z), titik awal di z = 0.</summary>
    public static Mesh QuadMesh
    {
        get
        {
            if (quadMesh == null)
            {
                quadMesh = new Mesh { name = "BossStrip" };
                quadMesh.vertices = new Vector3[]
                {
                    new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f),
                    new Vector3(0.5f, 0f, 1f),  new Vector3(-0.5f, 0f, 1f)
                };
                quadMesh.triangles = new int[] { 0, 3, 2, 0, 2, 1 };
                quadMesh.RecalculateBounds();
            }
            return quadMesh;
        }
    }

    public static Mesh CubeMesh
    {
        get
        {
            if (cubeMesh == null)
            {
                cubeMesh = new Mesh { name = "BossCube" };
                cubeMesh.vertices = new Vector3[]
                {
                    new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(0.5f,-0.5f,-0.5f), new Vector3(0.5f,0.5f,-0.5f), new Vector3(-0.5f,0.5f,-0.5f),
                    new Vector3(-0.5f,-0.5f, 0.5f), new Vector3(0.5f,-0.5f, 0.5f), new Vector3(0.5f,0.5f, 0.5f), new Vector3(-0.5f,0.5f, 0.5f)
                };
                cubeMesh.triangles = new int[]
                {
                    0,2,1, 0,3,2,   // belakang
                    4,5,6, 4,6,7,   // depan
                    0,1,5, 0,5,4,   // bawah
                    3,6,2, 3,7,6,   // atas
                    0,4,7, 0,7,3,   // kiri
                    1,2,6, 1,6,5    // kanan
                };
                cubeMesh.RecalculateBounds();
            }
            return cubeMesh;
        }
    }

    // ------------------------------------------------------------ pembuat objek
    /// <summary>Objek lepas (tanpa parent) dengan mesh + material FX. Mengembalikan null jika material tidak tersedia.</summary>
    public static Transform CreateFlat(string name, Mesh mesh, out MeshRenderer renderer)
    {
        renderer = null;
        Material m = FxMaterial;
        if (m == null) return null;

        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = m;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go.transform;
    }

    public static void SetColor(MeshRenderer r, Color c)
    {
        if (r == null) return;
        r.GetPropertyBlock(mpb);
        mpb.SetColor("_Color", c);
        r.SetPropertyBlock(mpb);
    }

    // ------------------------------------------------------------ efek
    public static void SpawnBurst(Vector3 pos, Color colorA, Color colorB, int count, float speed, float size, float life)
    {
        if (FxMaterial == null) return;
        for (int i = 0; i < count; i++)
        {
            MeshRenderer mr;
            Transform t = CreateFlat("BossDebris", CubeMesh, out mr);
            if (t == null) return;

            t.position = pos;
            t.rotation = Random.rotation;
            t.localScale = Vector3.one * size * Random.Range(0.5f, 1.3f);
            SetColor(mr, Color.Lerp(colorA, colorB, Random.value));

            Vector3 dir = new Vector3(Random.Range(-1f, 1f), Random.Range(0f, 0.6f), Random.Range(-1f, 1f));
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.right;
            dir.Normalize();

            var d = t.gameObject.AddComponent<BossDebris>();
            d.Init(dir * speed * Random.Range(0.4f, 1f), Random.insideUnitSphere * 360f, life * Random.Range(0.7f, 1.1f));
        }
    }

    public static void SpawnShockwave(Vector3 pos, Color color, float maxRadius, float duration)
    {
        MeshRenderer mr;
        Transform t = CreateFlat("BossShockwave", DiscMesh, out mr);
        if (t == null) return;
        pos.y = 0.15f;
        t.position = pos;
        var s = t.gameObject.AddComponent<BossShockwave>();
        s.Init(mr, color, maxRadius, duration);
    }

    // ------------------------------------------------------------ geometri
    /// <summary>Jarak datar (XZ) titik p ke segmen a-b.</summary>
    public static float DistPointSegmentFlat(Vector3 p, Vector3 a, Vector3 b, out Vector3 closest)
    {
        float abx = b.x - a.x, abz = b.z - a.z;
        float len2 = abx * abx + abz * abz;
        float t = len2 > 1e-6f ? ((p.x - a.x) * abx + (p.z - a.z) * abz) / len2 : 0f;
        t = Mathf.Clamp01(t);
        closest = new Vector3(a.x + abx * t, 0f, a.z + abz * t);
        float dx = p.x - closest.x, dz = p.z - closest.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}
