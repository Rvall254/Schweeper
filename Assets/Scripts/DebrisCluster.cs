using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Tumpukan sampah. Butuh Collider agar bisa diklik.</summary>
public class DebrisCluster : MonoBehaviour
{
    [Header("Trash")]
    public int remaining = 30;
    public float approachRadius = 3f;        // jarak drone mulai mengambil

    [Header("Visual (opsional)")]
    public GameObject highlightIndicator;    // mis. ring/outline yang diaktifkan saat hover
    public TMP_Text amountLabel;             // TextMeshPro 3D di atas tumpukan

    public static readonly List<DebrisCluster> All = new List<DebrisCluster>();

    int initial;
    bool hover;
    bool pinned;
    int reserved;
    readonly List<Transform> visualChildren = new List<Transform>();
    readonly List<Vector3> visualBaseScales = new List<Vector3>();
    readonly List<Vector3> visualBasePositions = new List<Vector3>();
    Renderer[] renderers;
    Collider col;
    Camera cam;

    public int Available => remaining - reserved;

    void Awake()
    {
        int layer = LayerMask.NameToLayer("Debris");
        if (layer >= 0) gameObject.layer = layer;
    }

    void OnEnable()  { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void Setup(int amount)
    {
        remaining = amount;
        initial = amount;
    }

    void Start()
    {
        if (initial == 0) initial = remaining;

        // Kumpulkan hanya child visual sampah agar collider, label 3D, dan highlightIndicator tidak ikut menyusut
        Transform hiT = highlightIndicator ? highlightIndicator.transform : null;
        Transform lblT = amountLabel ? amountLabel.transform : null;
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child == hiT || child == lblT) continue;
            if (child.GetComponentInChildren<TMP_Text>(true) != null) continue;
            visualChildren.Add(child);
            visualBaseScales.Add(child.localScale);
            visualBasePositions.Add(child.localPosition);
        }

        renderers = GetComponentsInChildren<Renderer>();
        col = GetComponent<Collider>();
        cam = Camera.main;
        if (highlightIndicator) highlightIndicator.SetActive(false);
        if (GameManager.Instance) GameManager.Instance.RegisterTrash(remaining);
        Refresh();
    }

    void LateUpdate()
    {
        if (amountLabel && cam) amountLabel.transform.rotation = cam.transform.rotation;
    }

    public int Reserve(int amount)
    {
        int a = Mathf.Min(amount, Available);
        if (a <= 0) return 0;
        reserved += a;
        return a;
    }

    public void Release(int amount) { reserved = Mathf.Max(0, reserved - amount); }

    public int Take(int amount)
    {
        int t = Mathf.Min(amount, remaining);
        remaining -= t;
        reserved = Mathf.Max(0, reserved - amount);
        Refresh();
        return t;
    }

    public void Restore(int amount)
    {
        remaining += amount;
        Refresh();
    }

    public void SetHighlighted(bool on) { hover = on; RefreshHighlight(); }

    /// <summary>Dipakai tutorial agar ring tetap menyala.</summary>
    public void SetPinned(bool on) { pinned = on; RefreshHighlight(); }

    void RefreshHighlight()
    {
        if (highlightIndicator) highlightIndicator.SetActive((hover || pinned) && remaining > 0);
    }

    void Refresh()
    {
        bool alive = remaining > 0;
        if (col) col.enabled = alive;
        if (renderers != null)
        {
            foreach (var r in renderers)
                if (r) r.enabled = alive;
        }
        if (amountLabel) { amountLabel.text = alive ? remaining.ToString() : ""; }

        float frac = initial > 0 ? (float)remaining / initial : 0f;
        float scaleMul = Mathf.Lerp(0.5f, 1f, frac);
        for (int i = 0; i < visualChildren.Count; i++)
        {
            if (!visualChildren[i]) continue;
            visualChildren[i].localScale = visualBaseScales[i] * scaleMul;
            visualChildren[i].localPosition = visualBasePositions[i] * scaleMul;
        }

        if (!alive && highlightIndicator) highlightIndicator.SetActive(false);
    }
}
