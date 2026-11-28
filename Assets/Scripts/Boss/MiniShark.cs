using UnityEngine;

/// <summary>
/// Anakan boss (versi kecil hiu): mengejar kapal, meledak saat menabrak (-1 heart),
/// bisa dihancurkan dengan drone (2 serangan). Menghilang sendiri setelah beberapa detik.
/// </summary>
public class MiniShark : AttackableTarget
{
    [Header("Stats")]
    public int maxHealth = 2;
    public float moveSpeed = 7f;            // kapal 10 -> anakan lebih lambat dari kapal
    public float turnRate = 150f;           // derajat/detik
    public float lifetime = 22f;            // hilang sendiri setelah ini
    public float spawnGrace = 1.2f;         // tidak berbahaya & melambat di awal agar pemain sempat melihat
    public float contactRadius = 1.4f;
    public float shipRadius = 1.2f;
    public float knockback = 15f;

    [Header("Visual")]
    public SharkVisual visual;
    public float visualLength = 3.4f;

    Mothership ship;
    BossFightManager manager;
    int health;
    float age;
    float speedScale = 1f;
    bool dead;

    public override bool CanBeAttacked { get { return !dead && health > 0; } }
    public override int HitPointsLeft { get { return health; } }
    public override bool IsAlive { get { return !dead; } }
    public override string CannotAttackMessage { get { return ""; } }

    void Awake()
    {
        health = maxHealth;
        if (visual == null) visual = GetComponentInChildren<SharkVisual>();
        if (visual == null)
        {
            visual = SharkVisual.CreateFallback(transform, visualLength, new Color(0.8f, 0.5f, 0.4f));
            hitRadius = 1.9f;
            hoverRadius = 3.2f;
        }
    }

    public void Begin(Mothership s, BossFightManager m, float speedMultiplier)
    {
        ship = s;
        manager = m;
        speedScale = speedMultiplier;
        age = 0f;
        if (visual != null) visual.Flash(new Color(1f, 0.6f, 0.2f), spawnGrace);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (dead || ship == null || gm == null) return;
        if (gm.State != GameState.Playing || GameManager.Paused) return;

        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;
        age += dt;

        if (age >= lifetime) { Die(false); return; }

        Vector3 pos = transform.position;
        Vector3 toShip = ship.transform.position - pos;
        toShip.y = 0f;
        float dist = toShip.magnitude;
        Vector3 wantDir = dist > 0.01f ? toShip / dist : transform.forward;

        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = wantDir;
        fwd.Normalize();

        float ramp = Mathf.Clamp01(age / Mathf.Max(0.01f, spawnGrace));
        Vector3 newFwd = Vector3.RotateTowards(fwd, wantDir, turnRate * Mathf.Deg2Rad * dt * Mathf.Max(0.2f, ramp), 0f);
        newFwd.y = 0f;
        if (newFwd.sqrMagnitude < 0.001f) newFwd = wantDir;
        newFwd.Normalize();

        Vector3 move = newFwd * (moveSpeed * speedScale * ramp * dt);

        // saling menjauh agar anakan tidak menumpuk
        if (manager != null)
        {
            var list = manager.Minis;
            for (int i = 0; i < list.Count; i++)
            {
                var other = list[i];
                if (other == null || other == this || other.dead) continue;
                Vector3 off = pos - other.transform.position;
                off.y = 0f;
                float d = off.magnitude;
                if (d < 2.6f && d > 0.001f) move += (off / d) * ((2.6f - d) * 2.2f * dt);
            }
        }

        pos += move;
        pos.y = 0f;
        transform.position = pos;
        transform.rotation = Quaternion.LookRotation(newFwd, Vector3.up);

        // kontak dengan kapal
        if (age >= spawnGrace && dist <= contactRadius + shipRadius)
        {
            if (ship.TryTakeHit(1))
            {
                ship.Knockback(-toShip, knockback);
                CameraFollow.Shake(0.5f, 0.3f);
                Die(false);
            }
        }
    }

    protected override void OnDroneHit(int damage, Vector3 from)
    {
        if (dead) return;
        health -= damage;
        if (visual != null) visual.Flash(new Color(1f, 0.35f, 0.3f), 0.12f);
        BossFx.SpawnBurst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.7f, 0.2f), Color.white, 6, 8f, 0.3f, 0.6f);

        Vector3 away = transform.position - from;
        away.y = 0f;
        if (away.sqrMagnitude > 0.01f) transform.position += away.normalized * 0.8f;

        if (health <= 0) Die(true);
    }

    /// <summary>Hancurkan anakan. byPlayer = true jika dikalahkan drone (efek lebih besar).</summary>
    public void Die(bool byPlayer)
    {
        if (dead) return;
        dead = true;
        Vector3 p = transform.position + Vector3.up * 0.5f;
        BossFx.SpawnBurst(p, new Color(1f, 0.55f, 0.15f), new Color(0.8f, 0.8f, 0.85f), byPlayer ? 16 : 10, 11f, 0.4f, 0.9f);
        BossFx.SpawnShockwave(transform.position, new Color(1f, 0.6f, 0.2f, 0.5f), 4f, 0.4f);
        if (manager != null) manager.NotifyMiniDied(this);
        Destroy(gameObject);
    }
}
