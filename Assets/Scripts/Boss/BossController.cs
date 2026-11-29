using UnityEngine;

/// <summary>
/// Boss "Sharkbot Limbah".
///
/// Siklus serangan:
///   (Summon anakan) -> [Reposition -> Telegraph -> Lunge -> Recover] x N -> Exhausted (RENTAN, bisa diserang drone) -> ulang
/// Boss hanya bisa diserang drone saat Exhausted. Fase 2/3 aktif saat nyawa turun (lebih cepat, anakan muncul).
/// Semua deteksi tabrakan memakai jarak (tanpa fisika) sehingga tidak bergantung pada Layer Collision Matrix.
/// </summary>
public class BossController : AttackableTarget
{
    public enum BossState { Inactive, Intro, Summon, Reposition, Telegraph, Lunge, Recover, Exhausted, Dying, Dead }

    [System.Serializable]
    public class PhaseSettings
    {
        public int lunges = 3;
        public float telegraphTime = 1.15f;
        public float lungeSpeed = 34f;
        public float exhaustTime = 8f;
        public bool summonMinis = false;

        public PhaseSettings() { }
        public PhaseSettings(int lunges, float telegraphTime, float lungeSpeed, float exhaustTime, bool summonMinis)
        {
            this.lunges = lunges;
            this.telegraphTime = telegraphTime;
            this.lungeSpeed = lungeSpeed;
            this.exhaustTime = exhaustTime;
            this.summonMinis = summonMinis;
        }
    }

    [Header("Identitas")]
    public string bossName = "SHARKBOT LIMBAH";

    [Header("Nyawa (1 serangan drone = 1 damage)")]
    public int maxHealth = 20;
    [Range(0.1f, 0.95f)] public float phase2Threshold = 0.66f;
    [Range(0.05f, 0.9f)] public float phase3Threshold = 0.33f;
    public bool healShipOnPhaseChange = true;      // bantuan: +1 heart saat boss masuk fase baru

    [Header("Pola per Fase (1, 2, 3)")]
    public PhaseSettings[] phases = new PhaseSettings[]
    {
        new PhaseSettings(3, 1.15f, 34f, 9.0f, false),
        new PhaseSettings(3, 1.00f, 38f, 8.5f, true),
        new PhaseSettings(4, 0.85f, 42f, 8.0f, true),
    };

    [Header("Gerak")]
    public float introTime = 3f;
    public float introStartDistance = 62f;
    public float introEndDistance = 27f;
    public float orbitDistance = 27f;
    public float orbitAngularSpeed = 110f;
    public float lungeOvershoot = 16f;
    public float maxLungeDistance = 95f;
    public float lungeRampTime = 0.12f;
    public float recoverTime = 0.7f;
    public float arenaLimit = 95f;

    [Header("Serangan")]
    public float contactRadius = 2.6f;          // setengah lebar tubuh boss yang melukai
    public float shipRadius = 1.2f;
    public float lungeKnockback = 20f;
    public float aimLockTime = 0.45f;           // arah terjangan dikunci sekian detik sebelum menerjang
    public float minLungeAngleGap = 70f;        // minimal beda sudut antar terjangan beruntun
    public float summonTime = 1.4f;
    public int miniCount = 2;

    [Header("Kelelahan (saat bisa diserang)")]
    public float slumpSpeed = 16f;
    public float slumpDistance = 16f;
    public float driftSpeed = 3.5f;

    [Header("Visual")]
    public SharkVisual visual;

    // ------------------------------------------------------------ status publik
    public BossState State { get; private set; }
    public int Health { get; private set; }
    public int Phase { get; private set; }
    public float Health01 { get { return maxHealth > 0 ? Mathf.Clamp01((float)Health / maxHealth) : 0f; } }
    public float IntroProgress { get { return State == BossState.Intro ? Mathf.Clamp01(stateTimer / Mathf.Max(0.1f, introTime)) : 1f; } }

    public override bool CanBeAttacked { get { return State == BossState.Exhausted && Health > 0; } }
    public override int HitPointsLeft { get { return Health; } }
    public override bool IsAlive { get { return State != BossState.Dying && State != BossState.Dead; } }
    public override string CannotAttackMessage
    {
        get { return IsAlive ? "Boss kebal saat menyerang! Tunggu sampai dia kelelahan." : ""; }
    }

    public event System.Action<int, int> OnHealthChanged;
    public event System.Action<int> OnPhaseChanged;

    // ------------------------------------------------------------ internal
    Mothership ship;
    BossFightManager manager;
    MiniShark miniPrefabRef;

    float stateTimer;
    int cycle, lungesLeft;
    Vector3 introStartRel, introEndRel;

    float repoAngle, repoDist, targetAngle, lastLungeAngle;
    bool hasLastAngle;

    Vector3 aimDir = Vector3.forward, lungeDir = Vector3.forward;
    bool aimLocked;
    float aimDistance, lungeLength, traveled, lungeSpeedCur;

    float exhaustDuration;
    bool slumping;
    Vector3 slumpTarget;
    bool summoned;

    float dyingBurstTimer;
    Vector3 dyingBase;
    const float DyingDuration = 2.4f;

    Transform stripT, ringT;
    MeshRenderer stripR, ringR;
    Light stateLight;

    Vector3 ShipPos { get { return ship != null ? ship.transform.position : Vector3.zero; } }
    Vector3 Pos { get { return transform.position; } }
    PhaseSettings CurrentPhase { get { return phases[Mathf.Clamp(Phase - 1, 0, phases.Length - 1)]; } }

    // ------------------------------------------------------------ lifecycle
    void Awake()
    {
        if (phases == null || phases.Length == 0)
            phases = new PhaseSettings[] { new PhaseSettings(3, 1.15f, 34f, 9f, false) };

        State = BossState.Inactive;
        Phase = 1;
        Health = maxHealth;

        if (visual == null) visual = GetComponentInChildren<SharkVisual>();
        if (visual == null)
        {
            // dibuat lewat kode (tanpa prefab): model langsung dari Sharkbot+Animation.fbx
            visual = SharkVisual.CreateDefault(transform, 9f, new Color(0.55f, 0.6f, 0.66f));
            hitRadius = 3.8f;
            hoverRadius = 6.5f;
        }

        var lg = new GameObject("BossStateLight");
        lg.transform.SetParent(transform, false);
        lg.transform.localPosition = new Vector3(0f, 3f, 0f);
        stateLight = lg.AddComponent<Light>();
        stateLight.type = LightType.Point;
        stateLight.range = 16f;
        stateLight.intensity = 0f;
        stateLight.shadows = LightShadows.None;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (stripT != null) Destroy(stripT.gameObject);
        if (ringT != null) Destroy(ringT.gameObject);
    }

    /// <summary>Dipanggil BossFightManager setelah boss dibuat.</summary>
    public void Begin(Mothership s, BossFightManager m, MiniShark miniPrefab)
    {
        ship = s;
        manager = m;
        miniPrefabRef = miniPrefab;
        Health = maxHealth;
        Phase = 1;

        Vector3 dir = DirFromAngle(Random.Range(-40f, 40f));      // masuk dari depan (area yang terlihat kamera)
        introStartRel = dir * introStartDistance;
        introEndRel = dir * introEndDistance;
        SetPos(ShipPos + introStartRel);
        FaceTowards(ShipPos, 100f, 1f);

        EnterState(BossState.Intro);
        if (OnHealthChanged != null) OnHealthChanged(Health, maxHealth);
    }

    // ------------------------------------------------------------ util
    static Vector3 DirFromAngle(float deg)
    {
        float r = deg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r));
    }

    static float AngleOf(Vector3 rel) { return Mathf.Atan2(rel.x, rel.z) * Mathf.Rad2Deg; }

    void SetPos(Vector3 p)
    {
        p.y = 0f;
        transform.position = Vector3.ClampMagnitude(p, arenaLimit);
    }

    void FaceTowards(Vector3 target, float speed, float dt)
    {
        Vector3 d = target - Pos;
        d.y = 0f;
        FaceDirection(d, speed, dt);
    }

    void FaceDirection(Vector3 dir, float speed, float dt)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion want = Quaternion.LookRotation(dir.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-speed * dt));
    }

    static void Toast(string msg)
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowToast(msg);
    }

    // ------------------------------------------------------------ state machine
    void EnterState(BossState next)
    {
        ExitState(State);
        State = next;
        stateTimer = 0f;

        switch (next)
        {
            case BossState.Summon:
                summoned = false;
                Toast("Sharkbot memanggil anakan!");
                break;

            case BossState.Reposition:
                {
                    Vector3 rel = Pos - ShipPos; rel.y = 0f;
                    if (rel.sqrMagnitude < 0.01f) rel = Vector3.forward;
                    repoAngle = AngleOf(rel);
                    repoDist = rel.magnitude;
                    targetAngle = PickLungeAngle();
                    break;
                }

            case BossState.Telegraph:
                {
                    aimLocked = false;
                    Vector3 d = ShipPos - Pos; d.y = 0f;
                    aimDir = d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
                    break;
                }

            case BossState.Lunge:
                lungeDir = aimDir;
                lungeSpeedCur = 0f;
                traveled = 0f;
                lungeLength = Mathf.Min((aimLocked ? aimDistance : ShipDistance()) + lungeOvershoot, maxLungeDistance);
                HideStrip();
                CameraFollow.Shake(0.35f, 0.25f);
                break;

            case BossState.Exhausted:
                {
                    exhaustDuration = CurrentPhase.exhaustTime;
                    slumping = true;
                    Vector3 rel = Pos - ShipPos; rel.y = 0f;
                    if (rel.sqrMagnitude < 0.01f) rel = Vector3.forward;
                    Vector3 d = rel.normalized;
                    if (d.z < -0.25f) d.z = -0.25f;               // pastikan boss meluncur ke area yang terlihat kamera
                    d.Normalize();
                    slumpTarget = ShipPos + d * slumpDistance;
                    if (visual != null) { visual.SetTint(new Color(0.55f, 0.9f, 1f)); visual.speedMul = 0.35f; }
                    Toast("Boss kelelahan! Klik dia untuk kirim drone!");
                    break;
                }

            case BossState.Dying:
                dyingBase = Pos;
                dyingBurstTimer = 0f;
                if (visual != null) { visual.ClearTint(); visual.speedMul = 2f; }
                CameraFollow.Shake(0.8f, DyingDuration);
                break;
        }
    }

    void ExitState(BossState old)
    {
        if (old == BossState.Telegraph) { HideStrip(); if (visual != null) visual.scaleMul = 1f; }
        if (old == BossState.Exhausted)
        {
            HideRing();
            if (visual != null) { visual.ClearTint(); visual.speedMul = 1f; }
        }
        if (old == BossState.Summon && visual != null) visual.scaleMul = 1f;
    }

    void Update()
    {
        if (State == BossState.Inactive || State == BossState.Dead) return;
        var gm = GameManager.Instance;
        if (gm == null || ship == null) return;
        if (gm.State == GameState.Lost) return;          // kapal hancur -> boss berhenti
        if (GameManager.Paused) return;

        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;
        stateTimer += dt;

        switch (State)
        {
            case BossState.Intro: UpdateIntro(dt); break;
            case BossState.Summon: UpdateSummon(dt); break;
            case BossState.Reposition: UpdateReposition(dt); break;
            case BossState.Telegraph: UpdateTelegraph(dt); break;
            case BossState.Lunge: UpdateLunge(dt); break;
            case BossState.Recover: UpdateRecover(dt); break;
            case BossState.Exhausted: UpdateExhausted(dt); break;
            case BossState.Dying: UpdateDying(dt); break;
        }
        UpdateLight(dt);
    }

    // ------------------------------------------------------------ siklus
    void BeginCycle()
    {
        cycle++;
        lungesLeft = CurrentPhase.lunges;
        if (CurrentPhase.summonMinis && manager != null && manager.MinisAlive == 0) EnterState(BossState.Summon);
        else EnterState(BossState.Reposition);
    }

    void UpdateIntro(float dt)
    {
        float u = Mathf.Clamp01(stateTimer / Mathf.Max(0.1f, introTime));
        float e = u * u * (3f - 2f * u);
        SetPos(ShipPos + Vector3.Lerp(introStartRel, introEndRel, e));
        FaceTowards(ShipPos, 10f, dt);
        if (stateTimer >= introTime) BeginCycle();
    }

    void UpdateSummon(float dt)
    {
        FaceTowards(ShipPos, 6f, dt);
        float u = Mathf.Clamp01(stateTimer / summonTime);
        if (visual != null) visual.scaleMul = 1f + 0.14f * Mathf.Sin(u * Mathf.PI);

        if (!summoned && stateTimer >= summonTime * 0.45f)
        {
            summoned = true;
            if (manager != null) manager.SpawnMinis(this, miniCount);
            CameraFollow.Shake(0.4f, 0.3f);
        }
        if (stateTimer >= summonTime) EnterState(BossState.Reposition);
    }

    float PickLungeAngle()
    {
        float a = 0f;
        for (int i = 0; i < 12; i++)
        {
            a = Random.Range(-125f, 125f);       // hanya arah yang terlihat kamera (depan / samping)
            if (!hasLastAngle || Mathf.Abs(Mathf.DeltaAngle(a, lastLungeAngle)) >= minLungeAngleGap) break;
        }
        lastLungeAngle = a;
        hasLastAngle = true;
        return a;
    }

    void UpdateReposition(float dt)
    {
        repoAngle = Mathf.MoveTowardsAngle(repoAngle, targetAngle, orbitAngularSpeed * dt);
        repoDist = Mathf.MoveTowards(repoDist, orbitDistance, 18f * dt);
        Vector3 want = ShipPos + DirFromAngle(repoAngle) * repoDist;
        SetPos(Vector3.Lerp(Pos, want, 1f - Mathf.Exp(-10f * dt)));
        FaceTowards(ShipPos, 8f, dt);

        bool arrived = Mathf.Abs(Mathf.DeltaAngle(repoAngle, targetAngle)) < 1.5f && Mathf.Abs(repoDist - orbitDistance) < 1f;
        if (arrived || stateTimer > 3.5f) EnterState(BossState.Telegraph);
    }

    float ShipDistance()
    {
        Vector3 d = ShipPos - Pos; d.y = 0f;
        return d.magnitude;
    }

    float StripLength()
    {
        float d = aimLocked ? aimDistance : ShipDistance();
        return Mathf.Min(d + lungeOvershoot, maxLungeDistance);
    }

    void UpdateTelegraph(float dt)
    {
        float total = CurrentPhase.telegraphTime;
        float remaining = total - stateTimer;

        if (!aimLocked)
        {
            Vector3 d = ShipPos - Pos; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) aimDir = d.normalized;
            if (remaining <= aimLockTime) { aimLocked = true; aimDistance = d.magnitude; }
        }

        FaceDirection(aimDir, 14f, dt);
        ShowStrip(Pos, aimDir, StripLength(), aimLocked);
        if (visual != null) visual.scaleMul = 1f + 0.05f * Mathf.Sin(stateTimer * 18f);

        if (stateTimer >= total) EnterState(BossState.Lunge);
    }

    void UpdateLunge(float dt)
    {
        float spd = CurrentPhase.lungeSpeed;
        lungeSpeedCur = Mathf.MoveTowards(lungeSpeedCur, spd, spd / Mathf.Max(0.02f, lungeRampTime) * dt);
        float step = lungeSpeedCur * dt;

        Vector3 from = Pos;
        SetPos(from + lungeDir * step);
        Vector3 to = Pos;
        traveled += step;
        transform.rotation = Quaternion.LookRotation(lungeDir, Vector3.up);

        CheckContacts(from, to);

        bool atLimit = to.magnitude >= arenaLimit - 0.05f;
        if (traveled >= lungeLength || stateTimer > 3f || atLimit) EnterState(BossState.Recover);
    }

    void UpdateRecover(float dt)
    {
        lungeSpeedCur = Mathf.MoveTowards(lungeSpeedCur, 0f, CurrentPhase.lungeSpeed * 2.5f * dt);
        if (lungeSpeedCur > 0.01f)
        {
            Vector3 from = Pos;
            SetPos(from + lungeDir * lungeSpeedCur * dt);
            if (lungeSpeedCur > 12f) CheckContacts(from, Pos);
        }

        if (stateTimer >= recoverTime)
        {
            lungesLeft--;
            if (lungesLeft > 0) EnterState(BossState.Reposition);
            else EnterState(BossState.Exhausted);
        }
    }

    void UpdateExhausted(float dt)
    {
        if (slumping)
        {
            Vector3 d = slumpTarget - Pos; d.y = 0f;
            float m = d.magnitude;
            if (m > 0.4f) SetPos(Pos + d.normalized * Mathf.Min(m, slumpSpeed * dt));
            else slumping = false;
        }
        else if (ShipDistance() > slumpDistance + 6f)
        {
            Vector3 d = ShipPos - Pos; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) SetPos(Pos + d.normalized * driftSpeed * dt);
        }

        FaceTowards(ShipPos, 3f, dt);
        ShowRing();

        if (stateTimer >= exhaustDuration) BeginCycle();
    }

    // ------------------------------------------------------------ kontak
    void CheckContacts(Vector3 from, Vector3 to)
    {
        // kapal
        Vector3 sp = ShipPos;
        Vector3 closest;
        float d = BossFx.DistPointSegmentFlat(sp, from, to, out closest);
        if (d <= contactRadius + shipRadius && ship.TryTakeHit(1))
        {
            Vector3 side = sp - closest; side.y = 0f;
            if (side.sqrMagnitude < 0.01f) side = Vector3.Cross(Vector3.up, lungeDir);
            ship.Knockback(side, lungeKnockback);
            CameraFollow.Shake(0.7f, 0.4f);
            BossFx.SpawnBurst(sp + Vector3.up * 0.5f, new Color(1f, 0.4f, 0.2f), Color.white, 10, 10f, 0.35f, 0.6f);
        }

        // drone di jalur terjangan ikut hancur
        var drones = DroneController.Active;
        for (int i = drones.Count - 1; i >= 0; i--)
        {
            var dr = drones[i];
            if (dr == null) continue;
            Vector3 c2;
            float dd = BossFx.DistPointSegmentFlat(dr.transform.position, from, to, out c2);
            if (dd <= contactRadius + 0.8f) dr.KillByEnemy();
        }
    }

    // ------------------------------------------------------------ damage
    protected override void OnDroneHit(int damage, Vector3 from)
    {
        if (!CanBeAttacked) return;

        Health = Mathf.Max(0, Health - Mathf.Max(1, damage));
        if (visual != null) visual.Flash(new Color(1f, 0.4f, 0.35f), 0.12f);

        Vector3 hitPos = Pos + new Vector3(Random.Range(-1.5f, 1.5f), 0.6f, Random.Range(-1.5f, 1.5f));
        BossFx.SpawnBurst(hitPos, new Color(1f, 0.75f, 0.2f), Color.white, 9, 9f, 0.35f, 0.7f);
        CameraFollow.Shake(0.25f, 0.18f);
        if (OnHealthChanged != null) OnHealthChanged(Health, maxHealth);

        int np = ComputePhase();
        if (np > Phase)
        {
            Phase = np;
            if (OnPhaseChanged != null) OnPhaseChanged(Phase);
            Toast(Phase >= 3 ? "Sharkbot mengamuk! (Fase 3)" : "Sharkbot semakin agresif! (Fase 2)");
            if (healShipOnPhaseChange && ship != null && ship.Heal(1)) Toast("Bantuan darurat: +1 heart!");
        }

        if (Health <= 0) Defeat();
    }

    int ComputePhase()
    {
        float h = Health01;
        if (h <= phase3Threshold) return 3;
        if (h <= phase2Threshold) return 2;
        return 1;
    }

    void Defeat()
    {
        if (State == BossState.Dying || State == BossState.Dead) return;
        EnterState(BossState.Dying);
        if (manager != null) manager.KillAllMinis();
        Toast("Sharkbot hancur!");
    }

    void UpdateDying(float dt)
    {
        Vector3 shake = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * 0.3f;
        SetPos(dyingBase + shake);
        transform.Rotate(0f, 40f * dt, 0f, Space.World);

        dyingBurstTimer -= dt;
        if (dyingBurstTimer <= 0f)
        {
            dyingBurstTimer = 0.2f;
            Vector3 p = Pos + new Vector3(Random.Range(-3f, 3f), 0.6f, Random.Range(-3f, 3f));
            BossFx.SpawnBurst(p, new Color(1f, 0.55f, 0.15f), new Color(0.75f, 0.78f, 0.82f), 10, 10f, 0.5f, 1f);
            if (Random.value < 0.4f) BossFx.SpawnShockwave(p, new Color(1f, 0.7f, 0.3f, 0.5f), 5f, 0.5f);
        }
        if (visual != null && Mathf.FloorToInt(stateTimer * 12f) % 2 == 0) visual.Flash(new Color(1f, 0.5f, 0.3f), 0.05f);

        if (stateTimer >= DyingDuration)
        {
            BossFx.SpawnBurst(Pos + Vector3.up * 0.6f, new Color(1f, 0.6f, 0.2f), Color.white, 40, 16f, 0.7f, 1.6f);
            BossFx.SpawnShockwave(Pos, new Color(1f, 0.8f, 0.4f, 0.7f), 14f, 0.9f);
            if (visual != null) visual.SetVisible(false);
            HideStrip();
            HideRing();
            if (stateLight != null) stateLight.intensity = 0f;
            State = BossState.Dead;
            if (manager != null) manager.NotifyBossDefeated();
        }
    }

    // ------------------------------------------------------------ efek: strip peringatan, ring, cahaya
    void ShowStrip(Vector3 origin, Vector3 dir, float length, bool locked)
    {
        if (stripT == null)
        {
            stripT = BossFx.CreateFlat("BossTelegraph", BossFx.QuadMesh, out stripR);
            if (stripT == null) return;
        }
        if (!stripT.gameObject.activeSelf) stripT.gameObject.SetActive(true);

        float width = (contactRadius + shipRadius) * 2f;
        Vector3 p = origin; p.y = 0.2f;
        stripT.position = p;
        stripT.rotation = Quaternion.LookRotation(dir, Vector3.up);
        stripT.localScale = new Vector3(width, 1f, length);

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (locked ? 22f : 10f));
        Color c = locked ? new Color(1f, 0.12f, 0.08f, 0.42f + 0.25f * pulse) : new Color(1f, 0.55f, 0.1f, 0.22f + 0.15f * pulse);
        BossFx.SetColor(stripR, c);
    }

    void HideStrip()
    {
        if (stripT != null && stripT.gameObject.activeSelf) stripT.gameObject.SetActive(false);
    }

    void ShowRing()
    {
        if (ringT == null)
        {
            ringT = BossFx.CreateFlat("BossExhaustRing", BossFx.DiscMesh, out ringR);
            if (ringT == null) return;
        }
        if (!ringT.gameObject.activeSelf) ringT.gameObject.SetActive(true);

        Vector3 p = Pos; p.y = 0.1f;
        ringT.position = p;
        float r = hitRadius * 1.5f;
        ringT.localScale = new Vector3(r, 1f, r);
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
        BossFx.SetColor(ringR, new Color(0.3f, 0.9f, 1f, 0.18f + 0.18f * pulse));
    }

    void HideRing()
    {
        if (ringT != null && ringT.gameObject.activeSelf) ringT.gameObject.SetActive(false);
    }

    void UpdateLight(float dt)
    {
        if (stateLight == null) return;
        Color col = Color.white;
        float goal = 0f;
        if (State == BossState.Telegraph)
        {
            col = new Color(1f, 0.15f, 0.1f);
            goal = aimLocked ? 5f : 2.5f;
        }
        else if (State == BossState.Exhausted)
        {
            col = new Color(0.3f, 0.9f, 1f);
            goal = 3.5f + Mathf.Sin(Time.time * 6f);
        }
        else if (State == BossState.Summon)
        {
            col = new Color(1f, 0.6f, 0.2f);
            goal = 3f;
        }
        stateLight.color = col;
        stateLight.intensity = Mathf.Lerp(stateLight.intensity, goal, 1f - Mathf.Exp(-10f * dt));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 6f);
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, contactRadius);
        Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
}
