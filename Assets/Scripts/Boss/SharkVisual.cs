using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// Visual hiu (boss & anakan): menyesuaikan ukuran model FBX, memutarnya agar KEPALA menghadap +Z root,
/// memutar animasi dari klip FBX (tanpa AnimatorController), dan memberi efek tint/flash.
///
/// Jika kepala menghadap arah yang salah: ubah "Yaw Offset" (coba 0 / 90 / 180 / -90).
/// </summary>
public class SharkVisual : MonoBehaviour
{
    [Header("Model")]
    public Transform wrapper;              // child yang membungkus model FBX (menerima yaw, skala, dan penempatan)
    public float targetLength = 15f;        // panjang hiu (unit dunia) setelah disesuaikan
    public float yawOffset = 0f;           // putar model agar kepala menghadap +Z (panah biru) root
    public bool autoFit = true;

    [Header("Animasi (klip dari FBX)")]
    public AnimationClip[] clips;
    public float animSpeed = 1f;

    [Header("Goyangan (hanya jika tidak ada animasi)")]
    public float wobbleDegrees = 7f;
    public float wobbleSpeed = 3f;

    [HideInInspector] public float scaleMul = 1f;     // dipakai untuk efek "mengembang"
    [HideInInspector] public float speedMul = 1f;     // pengali kecepatan animasi

    readonly List<Renderer> renderers = new List<Renderer>();
    PlayableGraph graph;
    AnimationClipPlayable clipPlayable;
    AnimationClip clip;
    bool hasGraph;
    float animTime;
    Quaternion baseRot = Quaternion.identity;
    Vector3 baseScale = Vector3.one;

    MaterialPropertyBlock block;
    bool tinted, applied;
    Color tintColor, flashColor, lastApplied;
    float flashTimer;

    // ------------------------------------------------------------ setup
    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (wrapper == null && transform.childCount > 0) wrapper = transform.GetChild(0);
        if (wrapper != null) Build();
    }

    /// <summary>Kumpulkan renderer, sesuaikan ukuran/arah, dan siapkan animasi. Dipanggil otomatis, atau manual setelah model dipasang lewat kode.</summary>
    public void Build()
    {
        if (block == null) block = new MaterialPropertyBlock();
        if (hasGraph && graph.IsValid()) graph.Destroy();
        hasGraph = false;
        Refresh();
        if (autoFit) Fit();
        CaptureBase();
        SetupAnimation();
    }

    /// <summary>Ubah yaw model lalu sesuaikan ulang (dipakai tombol Y di Editor).</summary>
    public void SetYaw(float yaw)
    {
        yawOffset = yaw;
        if (wrapper == null) return;
        Fit();
        CaptureBase();
    }

    /// <summary>Kumpulkan ulang renderer (dipakai juga oleh model fallback).</summary>
    public void Refresh()
    {
        renderers.Clear();
        if (wrapper == null) return;
        foreach (var r in wrapper.GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
            renderers.Add(r);
            var smr = r as SkinnedMeshRenderer;
            if (smr != null) smr.updateWhenOffscreen = true;      // cegah model menghilang saat animasi keluar dari bounds
        }
    }

    void CaptureBase()
    {
        if (wrapper == null) return;
        baseRot = wrapper.localRotation;
        baseScale = wrapper.localScale;
    }

    Bounds GetBounds()
    {
        bool has = false;
        Bounds b = new Bounds(transform.position, Vector3.zero);
        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] == null) continue;
            if (!has) { b = renderers[i].bounds; has = true; }
            else b.Encapsulate(renderers[i].bounds);
        }
        return b;
    }

    void Fit()
    {
        if (wrapper == null || renderers.Count == 0) return;

        wrapper.localPosition = Vector3.zero;
        wrapper.localRotation = Quaternion.Euler(0f, yawOffset, 0f);
        wrapper.localScale = Vector3.one;

        Bounds b = GetBounds();
        float longest = Mathf.Max(b.size.x, b.size.z);
        if (longest < 0.0001f) return;

        wrapper.localScale = Vector3.one * (targetLength / longest);
        b = GetBounds();
        wrapper.position += transform.position - b.center;      // pusatkan model pada pivot root
    }

    void SetupAnimation()
    {
        clip = PickClip();
        if (clip == null || wrapper == null) return;

        try
        {
            Animator animator = GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                GameObject host = wrapper.childCount > 0 ? wrapper.GetChild(0).gameObject : wrapper.gameObject;
                animator = host.AddComponent<Animator>();
            }
            animator.applyRootMotion = false;
            animator.enabled = true;

            graph = PlayableGraph.Create("SharkVisual_" + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Anim", animator);
            clipPlayable = AnimationClipPlayable.Create(graph, clip);
            clipPlayable.SetSpeed(0.0);               // waktu klip diatur manual (loop aman)
            output.SetSourcePlayable(clipPlayable);
            graph.Play();
            hasGraph = true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("SharkVisual: animasi gagal disiapkan (" + e.Message + "). Memakai goyangan sederhana.");
            hasGraph = false;
            if (graph.IsValid()) graph.Destroy();
        }
    }

    AnimationClip PickClip()
    {
        if (clips == null || clips.Length == 0) return null;
        AnimationClip best = null;
        for (int i = 0; i < clips.Length; i++)
        {
            var c = clips[i];
            if (c == null) continue;
            string n = c.name.ToLowerInvariant();
            if (n.Contains("swim") || n.Contains("idle") || n.Contains("loop") || n.Contains("move")) return c;
            if (best == null || c.length > best.length) best = c;
        }
        return best;
    }

    void OnDestroy()
    {
        if (hasGraph && graph.IsValid()) graph.Destroy();
        hasGraph = false;
    }

    // ------------------------------------------------------------ update
    void Update()
    {
        if (!hasGraph) return;
        if (Time.timeScale > 0f && !GameManager.Paused) animTime += Time.deltaTime * animSpeed * speedMul;
        if (clip != null && clip.length > 0.001f && clipPlayable.IsValid())
            clipPlayable.SetTime(animTime % clip.length);
    }

    void LateUpdate()
    {
        if (wrapper == null) return;

        if (!hasGraph && wobbleDegrees > 0f)
        {
            float t = Time.time * wobbleSpeed * speedMul;
            wrapper.localRotation = baseRot * Quaternion.Euler(
                Mathf.Sin(t * 0.7f) * wobbleDegrees * 0.4f,
                Mathf.Sin(t) * wobbleDegrees,
                Mathf.Sin(t * 1.3f) * wobbleDegrees * 0.5f);
        }
        wrapper.localScale = baseScale * scaleMul;
        UpdateTint();
    }

    // ------------------------------------------------------------ tint / flash
    public void SetTint(Color c) { tinted = true; tintColor = c; }
    public void ClearTint() { tinted = false; }
    public void Flash(Color c, float seconds) { flashColor = c; flashTimer = seconds; }

    public void SetVisible(bool visible)
    {
        for (int i = 0; i < renderers.Count; i++)
            if (renderers[i] != null) renderers[i].enabled = visible;
    }

    void UpdateTint()
    {
        bool want = false;
        Color c = Color.white;
        if (flashTimer > 0f) { flashTimer -= Time.deltaTime; want = true; c = flashColor; }
        else if (tinted) { want = true; c = tintColor; }

        if (want)
        {
            if (!applied || c != lastApplied)
            {
                for (int i = 0; i < renderers.Count; i++)
                {
                    var r = renderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(block);
                    block.SetColor("_BaseColor", c);
                    block.SetColor("_Color", c);
                    r.SetPropertyBlock(block);
                }
                lastApplied = c;
                applied = true;
            }
        }
        else if (applied)
        {
            for (int i = 0; i < renderers.Count; i++)
                if (renderers[i] != null) renderers[i].SetPropertyBlock(null);
            applied = false;
        }
    }

    // ------------------------------------------------------------ model langsung dari FBX
    /// <summary>Buat visual dari model FBX (tanpa prefab). Model diinstansiasi langsung dari file FBX.</summary>
    public static SharkVisual CreateFromModel(Transform parent, GameObject modelAsset, AnimationClip[] clipList, float length, float yaw)
    {
        var holder = new GameObject("Visual");
        holder.transform.SetParent(parent, false);
        var sv = holder.AddComponent<SharkVisual>();      // Awake: belum ada model, tidak melakukan apa-apa

        var wrapperGO = new GameObject("ModelWrapper");
        wrapperGO.transform.SetParent(holder.transform, false);

        GameObject model = Instantiate(modelAsset, wrapperGO.transform);
        model.name = "Model";

        sv.wrapper = wrapperGO.transform;
        sv.targetLength = length;
        sv.yawOffset = yaw;
        sv.clips = clipList;
        sv.autoFit = true;
        sv.Build();
        return sv;
    }

    /// <summary>Pakai FBX Sharkbot jika ada; jika tidak, model cadangan dari primitive.</summary>
    public static SharkVisual CreateDefault(Transform parent, float length, Color fallbackColor)
    {
        GameObject model;
        AnimationClip[] clipList;
        if (BossModelProvider.TryGet(out model, out clipList))
            return CreateFromModel(parent, model, clipList, length, BossModelProvider.YawOffset);

        Debug.LogWarning("SharkVisual: model Sharkbot+Animation.fbx tidak ditemukan (" + BossModelProvider.EditorModelPath +
                         "). Memakai model cadangan dari primitive.");
        return CreateFallback(parent, length, fallbackColor);
    }

    // ------------------------------------------------------------ model cadangan (tanpa FBX)
    /// <summary>Hiu sederhana dari primitive, dipakai jika prefab boss belum dibuat lewat menu Setup.</summary>
    public static SharkVisual CreateFallback(Transform parent, float length, Color body)
    {
        var holder = new GameObject("Visual");
        holder.transform.SetParent(parent, false);
        var sv = holder.AddComponent<SharkVisual>();
        sv.autoFit = false;

        var model = new GameObject("Model").transform;
        model.SetParent(holder.transform, false);
        sv.wrapper = model;

        float L = length;
        Color dark = Color.Lerp(body, Color.black, 0.35f);
        Part(model, PrimitiveType.Sphere, "Body", new Vector3(0f, 0f, 0.02f * L), new Vector3(0.30f * L, 0.26f * L, 0.72f * L), Vector3.zero, body);
        Part(model, PrimitiveType.Sphere, "Snout", new Vector3(0f, -0.01f * L, 0.38f * L), new Vector3(0.2f * L, 0.17f * L, 0.3f * L), Vector3.zero, body);
        Part(model, PrimitiveType.Cube, "Tail", new Vector3(0f, 0.04f * L, -0.42f * L), new Vector3(0.05f * L, 0.26f * L, 0.18f * L), new Vector3(20f, 0f, 0f), dark);
        Part(model, PrimitiveType.Cube, "DorsalFin", new Vector3(0f, 0.2f * L, 0.02f * L), new Vector3(0.04f * L, 0.22f * L, 0.16f * L), new Vector3(-20f, 0f, 0f), dark);
        Part(model, PrimitiveType.Cube, "FinL", new Vector3(-0.2f * L, -0.05f * L, 0.1f * L), new Vector3(0.28f * L, 0.03f * L, 0.12f * L), new Vector3(0f, 25f, -15f), dark);
        Part(model, PrimitiveType.Cube, "FinR", new Vector3(0.2f * L, -0.05f * L, 0.1f * L), new Vector3(0.28f * L, 0.03f * L, 0.12f * L), new Vector3(0f, -25f, 15f), dark);

        sv.Refresh();
        sv.CaptureBase();
        return sv;
    }

    static void Part(Transform parent, PrimitiveType type, string n, Vector3 pos, Vector3 scale, Vector3 euler, Color c)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = n;
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localEulerAngles = euler;
        var r = go.GetComponent<MeshRenderer>();
        if (r != null) r.material.color = c;
    }
}
