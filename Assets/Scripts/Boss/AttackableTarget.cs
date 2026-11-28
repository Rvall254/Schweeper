using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Basis semua target yang bisa diserang drone (boss dan anakannya).
/// Tidak memakai fisika: drone mengenai target saat jarak datar (XZ) cukup dekat.
/// </summary>
public abstract class AttackableTarget : MonoBehaviour
{
    public static readonly List<AttackableTarget> All = new List<AttackableTarget>();

    [Header("Targeting")]
    public float hitRadius = 3f;       // drone menyerang saat jaraknya <= hitRadius + jangkauan drone
    public float hoverRadius = 4f;     // toleransi kursor saat hover / klik

    int reservedHits;
    bool hovered;
    Transform ringT;
    MeshRenderer ringR;

    public Vector3 Position { get { return transform.position; } }

    public abstract bool CanBeAttacked { get; }
    public abstract int HitPointsLeft { get; }
    public virtual bool IsAlive { get { return true; } }
    public virtual string CannotAttackMessage { get { return "Target tidak bisa diserang sekarang."; } }
    protected abstract void OnDroneHit(int damage, Vector3 from);

    protected virtual void OnEnable()  { All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    protected virtual void OnDestroy()
    {
        if (ringT != null) Destroy(ringT.gameObject);
    }

    // ------------------------------------------------------------ reservasi serangan drone
    /// <summary>Dipanggil saat drone diluncurkan; false jika target sudah "penuh" dikejar drone.</summary>
    public bool TryReserveHit()
    {
        if (!CanBeAttacked) return false;
        if (HitPointsLeft - reservedHits <= 0) return false;
        reservedHits++;
        return true;
    }

    /// <summary>Drone batal / hancur sebelum sampai.</summary>
    public void ReleaseHit() { reservedHits = Mathf.Max(0, reservedHits - 1); }

    /// <summary>Drone tiba dan menyerang.</summary>
    public void ApplyDroneHit(int damage, Vector3 from)
    {
        reservedHits = Mathf.Max(0, reservedHits - 1);
        OnDroneHit(damage, from);
    }

    // ------------------------------------------------------------ hover ring
    public void SetHighlighted(bool on) { hovered = on; }

    protected virtual void LateUpdate()
    {
        bool show = hovered && IsAlive;
        if (!show)
        {
            if (ringT != null && ringT.gameObject.activeSelf) ringT.gameObject.SetActive(false);
            return;
        }

        if (ringT == null)
        {
            ringT = BossFx.CreateFlat("TargetRing", BossFx.DiscMesh, out ringR);
            if (ringT == null) return;
        }

        if (!ringT.gameObject.activeSelf) ringT.gameObject.SetActive(true);
        Vector3 p = transform.position; p.y = 0.12f;
        ringT.position = p;
        float r = hoverRadius * 0.7f;
        ringT.localScale = new Vector3(r, 1f, r);
        Color c = CanBeAttacked ? new Color(1f, 0.9f, 0.3f, 0.55f) : new Color(1f, 0.3f, 0.25f, 0.45f);
        BossFx.SetColor(ringR, c);
    }
}
