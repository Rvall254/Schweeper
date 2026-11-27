using UnityEngine;

/// <summary>Debu bintang kecil di bawah bidang permainan (efek parallax). Satu mesh, satu draw call.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class StarField : MonoBehaviour
{
    public Material material;
    public int count = 250;
    public float radius = 170f;
    public Vector2 heightRange = new Vector2(-45f, -12f);
    public Vector2 sizeRange = new Vector2(0.25f, 0.8f);
    public int seed = 42;

    Mesh runtimeMesh;

    void Start()
    {
        var rng = new System.Random(seed);
        var verts = new Vector3[count * 4];
        var tris = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            float rad = Mathf.Sqrt((float)rng.NextDouble()) * radius;
            float y = Mathf.Lerp(heightRange.x, heightRange.y, (float)rng.NextDouble());
            float s = Mathf.Lerp(sizeRange.x, sizeRange.y, (float)rng.NextDouble()) * 0.5f;
            Vector3 c = new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);
            int v = i * 4;
            verts[v] = c + new Vector3(-s, 0, -s);
            verts[v + 1] = c + new Vector3(-s, 0, s);
            verts[v + 2] = c + new Vector3(s, 0, s);
            verts[v + 3] = c + new Vector3(s, 0, -s);
            int t = i * 6;
            tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
            tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
        }
        runtimeMesh = new Mesh { name = "StarFieldMesh" };
        runtimeMesh.vertices = verts;
        runtimeMesh.triangles = tris;
        runtimeMesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = runtimeMesh;
        var mr = GetComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    void OnDestroy()
    {
        if (runtimeMesh != null)
        {
            Destroy(runtimeMesh);
            runtimeMesh = null;
        }
    }
}
