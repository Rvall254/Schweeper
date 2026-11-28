using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kapal induk: bergerak (WASD/Panah), DASH (Shift), punya 3 heart, dan meluncurkan drone.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Mothership : MonoBehaviour
{
    public static Mothership Instance { get; private set; }

    [Header("Movement")]
    public float maxSpeed = 10f;
    public float acceleration = 8f;
    public float rotationSpeed = 6f;

    [Header("Hearts")]
    public int maxHearts = 3;
    public float invulnerableTime = 1.5f;
    public bool droneLossCostsHeart = false;     // true = drone hancur juga mengurangi 1 heart

    [Header("Dash / Boost (tekan Shift)")]
    public float dashSpeed = 34f;
    public float dashDuration = 0.22f;
    public int maxDashCharges = 3;               // jumlah dash yang bisa disimpan (bar terbagi sebanyak ini)
    public float dashRechargeTime = 2.5f;        // detik untuk mengisi ulang 1 dash
    public float dashRechargeDelay = 0.6f;       // jeda setelah dash sebelum isi ulang dimulai
    public float dashDelay = 0.25f;              // jeda minimum antar dash berturut-turut

    [Header("Glide (meluncur setelah dash)")]
    [Range(0.3f, 1f)] public float dashExitSpeedFactor = 0.85f;   // kecepatan saat dash selesai = dashSpeed x angka ini
    public float glideDrag = 1.6f;               // makin kecil = makin jauh meluncur
    public float glideTurnRate = 120f;           // derajat/detik, kemampuan membelok saat meluncur (kecil = berat)
    public bool dashInvulnerable = true;         // kebal selama dash (untuk menghindar)
    public TrailRenderer dashTrail;              // opsional

    [Header("Drones")]
    public DroneController dronePrefab;
    public Transform dockPoint;
    public int totalDrones = 4;
    public int dronesPerLaunch = 1;
    public float launchRange = 25f;
    public float droneRespawnTime = 6f;

    public int CurrentHearts { get; private set; }
    public int DronesReady { get; private set; }
    public bool IsDashing { get { return dashTimer > 0f; } }
    /// <summary>0 = kecepatan normal, 1 = kecepatan dash penuh (dipakai untuk efek kamera & trail).</summary>
    public float BoostAmount01
    {
        get
        {
            if (dashTimer > 0f) return 1f;
            return Mathf.Clamp01((velocity.magnitude - maxSpeed) / Mathf.Max(0.01f, dashSpeed - maxSpeed));
        }
    }
    /// <summary>Jumlah dash penuh yang siap dipakai (0..maxDashCharges).</summary>
    public int DashCharges { get { return Mathf.FloorToInt(dashCharge + 0.0001f); } }
    /// <summary>Isi bar dash 0..1 (termasuk bagian yang sedang diisi ulang).</summary>
    public float DashFraction { get { return Mathf.Clamp01(dashCharge / Mathf.Max(1, maxDashCharges)); } }
    public bool IsInvulnerable { get { return invTimer > 0f || (dashInvulnerable && dashTimer > 0f); } }

    public event Action OnDash;
    public event Action OnDronesLaunched;
    public event Action OnDamaged;

    Rigidbody rb;
    Vector3 moveInput;
    bool dashQueued;
    Vector3 velocity;
    Vector3 dashDir;
    float invTimer;
    float dashTimer;
    float dashCharge;
    float rechargeHold;
    float dashDelayTimer;
    readonly List<Renderer> bodyRenderers = new List<Renderer>();

    void Awake()
    {
        Instance = this;
        CurrentHearts = maxHearts;
        DronesReady = totalDrones;
        dashCharge = maxDashCharges;

        int layer = LayerMask.NameToLayer("Mothership");
        if (layer >= 0) gameObject.layer = layer;

        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.sleepThreshold = 0f;                           // tidak pernah tidur, supaya OnTriggerStay tetap jalan

        foreach (var r in GetComponentsInChildren<Renderer>())
            if (r is MeshRenderer || r is SkinnedMeshRenderer) bodyRenderers.Add(r);

        if (!dashTrail) dashTrail = GetComponentInChildren<TrailRenderer>();
        if (dashTrail) dashTrail.emitting = false;
    }

    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || GameManager.Paused)
        {
            dashQueued = false;
            SetBodyVisible(true);                         // jangan pernah terjebak tak terlihat saat pause/end
            return;
        }

        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        if (input.sqrMagnitude > 1f) input.Normalize();
        moveInput = input;

        if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
            dashQueued = true;

        if (dashTrail) dashTrail.emitting = BoostAmount01 > 0.35f;     // trail tetap ada selama meluncur
        UpdateBlink();
    }

    void FixedUpdate()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || GameManager.Paused)
            return;

        float dt = Time.fixedDeltaTime;
        invTimer = Mathf.Max(0f, invTimer - dt);
        dashDelayTimer = Mathf.Max(0f, dashDelayTimer - dt);
        if (rechargeHold > 0f) rechargeHold = Mathf.Max(0f, rechargeHold - dt);
        else if (dashCharge < maxDashCharges)
            dashCharge = Mathf.Min(maxDashCharges, dashCharge + dt / Mathf.Max(0.01f, dashRechargeTime));

        if (dashTimer > 0f)
        {
            dashTimer -= dt;
            StepPhysics(dashDir * dashSpeed, dt);
            FaceDirectionPhysics(dashDir, 30f, dt);
            if (dashTimer <= 0f)
                velocity = dashDir * (dashSpeed * dashExitSpeedFactor);   // lanjut meluncur, tidak langsung melambat
            dashQueued = false;
        }
        else
        {
            float speed = velocity.magnitude;
            if (speed > maxSpeed * 1.05f)
            {
                // GLIDE: kelebihan kecepatan menyusut halus (eksponensial), kontrol belok dibatasi
                Vector3 dir = velocity / speed;
                if (moveInput.sqrMagnitude > 0.01f)
                    dir = Vector3.RotateTowards(dir, moveInput.normalized, glideTurnRate * Mathf.Deg2Rad * dt, 0f);
                float newSpeed = Mathf.Lerp(speed, maxSpeed, 1f - Mathf.Exp(-glideDrag * dt));
                velocity = dir * newSpeed;
            }
            else
            {
                velocity = Vector3.MoveTowards(velocity, moveInput * maxSpeed, acceleration * dt);
            }
            StepPhysics(velocity, dt);
            if (velocity.sqrMagnitude > 0.2f) FaceDirectionPhysics(velocity.normalized, rotationSpeed, dt);

            if (dashQueued)
            {
                dashQueued = false;
                if (dashCharge >= 1f && dashDelayTimer <= 0f) StartDash(moveInput);
            }
        }
    }

    void StepPhysics(Vector3 vel, float dt)
    {
        Vector3 pos = rb.position + vel * dt;
        pos.y = 0f;
        float radius = GameManager.Instance ? GameManager.Instance.playAreaRadius : 70f;
        rb.MovePosition(Vector3.ClampMagnitude(pos, radius));
    }

    void FaceDirectionPhysics(Vector3 dir, float speed, float dt)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
        float t = 1f - Mathf.Exp(-speed * dt);
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, target, t));
    }

    void StartDash(Vector3 input)
    {
        if (input.sqrMagnitude > 0.01f) dashDir = input.normalized;
        else if (velocity.sqrMagnitude > 0.5f) dashDir = velocity.normalized;
        else { dashDir = transform.forward; dashDir.y = 0f; if (dashDir.sqrMagnitude < 0.001f) dashDir = Vector3.forward; dashDir.Normalize(); }

        dashTimer = dashDuration;
        dashCharge -= 1f;
        dashDelayTimer = dashDelay;
        rechargeHold = dashRechargeDelay;
        if (dashTrail) dashTrail.Clear();
        if (OnDash != null) OnDash();
    }

    void UpdateBlink()
    {
        bool visible = true;
        if (invTimer > 0f && dashTimer <= 0f) visible = ((int)(Time.time * 14f) % 2) == 0;
        SetBodyVisible(visible);
    }

    void SetBodyVisible(bool visible)
    {
        for (int i = 0; i < bodyRenderers.Count; i++)
            if (bodyRenderers[i] && bodyRenderers[i].enabled != visible)
                bodyRenderers[i].enabled = visible;
    }

    // ------------------------------------------------------------ DRONES
    public bool LaunchDrones(DebrisCluster cluster)
    {
        if (cluster == null || cluster.Available <= 0 || dronePrefab == null) return false;

        Vector3 flat = cluster.transform.position - transform.position; flat.y = 0;
        if (flat.magnitude > launchRange)
        {
            if (UIManager.Instance) UIManager.Instance.ShowToast("Terlalu jauh! Dekati tumpukan sampah.");
            return false;
        }
        if (DronesReady <= 0)
        {
            if (UIManager.Instance) UIManager.Instance.ShowToast("Semua drone sedang bertugas!");
            return false;
        }

        int launched = 0;
        while (launched < dronesPerLaunch && DronesReady > 0)
        {
            int amount = cluster.Reserve(dronePrefab.capacity);
            if (amount <= 0) break;

            Vector3 spawn = dockPoint ? dockPoint.position : transform.position;
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * 1.5f;
            spawn += new Vector3(jitter.x, 0, jitter.y);
            spawn.y = 0f;

            DroneController d = Instantiate(dronePrefab, spawn, transform.rotation);
            d.Init(this, cluster, amount);
            DronesReady--;
            launched++;
        }
        if (launched > 0 && OnDronesLaunched != null) OnDronesLaunched();
        return launched > 0;
    }

    /// <summary>Kirim drone untuk menyerang target (boss / anakan). Mengembalikan true jika ada drone yang diluncurkan.</summary>
    public bool LaunchAttackDrones(AttackableTarget target)
    {
        if (target == null || dronePrefab == null) return false;

        if (!target.CanBeAttacked)
        {
            string msg = target.CannotAttackMessage;
            if (!string.IsNullOrEmpty(msg) && UIManager.Instance) UIManager.Instance.ShowToast(msg);
            return false;
        }

        Vector3 flat = target.Position - transform.position; flat.y = 0;
        if (flat.magnitude - target.hitRadius > launchRange)
        {
            if (UIManager.Instance) UIManager.Instance.ShowToast("Terlalu jauh! Dekati target.");
            return false;
        }
        if (DronesReady <= 0)
        {
            if (UIManager.Instance) UIManager.Instance.ShowToast("Semua drone sedang bertugas!");
            return false;
        }

        int launched = 0;
        while (launched < dronesPerLaunch && DronesReady > 0)
        {
            if (!target.TryReserveHit()) break;

            Vector3 spawn = dockPoint ? dockPoint.position : transform.position;
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * 1.5f;
            spawn += new Vector3(jitter.x, 0, jitter.y);
            spawn.y = 0f;

            DroneController d = Instantiate(dronePrefab, spawn, transform.rotation);
            d.InitAttack(this, target);
            DronesReady--;
            launched++;
        }

        if (launched > 0)
        {
            if (OnDronesLaunched != null) OnDronesLaunched();
        }
        else if (UIManager.Instance)
        {
            UIManager.Instance.ShowToast("Target sudah dikejar drone lain.");
        }
        return launched > 0;
    }

    public void ReceiveDrone(int cargo)
    {
        if (GameManager.Instance) GameManager.Instance.Deposit(cargo);
        DronesReady = Mathf.Min(totalDrones, DronesReady + 1);
    }

    public void OnDroneLost()
    {
        if (droneLossCostsHeart) TakeDamage(1);
        StartCoroutine(RebuildDrone());
    }

    IEnumerator RebuildDrone()
    {
        yield return new WaitForSeconds(droneRespawnTime);
        DronesReady = Mathf.Min(totalDrones, DronesReady + 1);
    }

    // ------------------------------------------------------------ HEARTS
    public void TakeDamage(int hearts = 1)
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;
        if (IsInvulnerable) return;

        CurrentHearts = Mathf.Max(0, CurrentHearts - hearts);
        invTimer = invulnerableTime;
        if (OnDamaged != null) OnDamaged();
        if (CurrentHearts <= 0)
        {
            SetBodyVisible(true);
            GameManager.Instance.Lose();
        }
    }

    /// <summary>Seperti TakeDamage, tetapi mengembalikan true hanya jika heart benar-benar berkurang (tidak kebal).</summary>
    public bool TryTakeHit(int hearts = 1)
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return false;
        if (IsInvulnerable) return false;
        TakeDamage(hearts);
        return true;
    }

    /// <summary>Tambah heart (maksimal maxHearts). True jika berhasil menambah.</summary>
    public bool Heal(int amount = 1)
    {
        if (CurrentHearts <= 0 || CurrentHearts >= maxHearts) return false;
        CurrentHearts = Mathf.Min(maxHearts, CurrentHearts + Mathf.Max(1, amount));
        return true;
    }

    /// <summary>Dorongan setelah terkena serangan (meluncur lalu melambat, sama seperti glide dash).</summary>
    public void Knockback(Vector3 direction, float speed)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;
        velocity = direction.normalized * speed;
    }

    void OnTriggerEnter(Collider other) { HandleHit(other); }
    void OnTriggerStay(Collider other)  { HandleHit(other); }

    void HandleHit(Collider other)
    {
        if (!Asteroid.HazardsEnabled || IsInvulnerable) return;
        Asteroid a = other.GetComponentInParent<Asteroid>();
        if (a == null) return;

        TakeDamage(1);
        Vector3 away = transform.position - a.transform.position; away.y = 0;
        if (away.sqrMagnitude < 0.01f) away = -transform.forward;
        velocity = away.normalized * maxSpeed;      // knockback kecil
    }
}
