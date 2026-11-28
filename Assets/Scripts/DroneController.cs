using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drone kecil: menuju sampah -> menghindari rintangan -> mengambil sampah -> pulang ke kapal induk.
/// Prefab drone butuh Collider (Is Trigger) + Rigidbody.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    enum Phase { ToTarget, Collecting, Returning, Attacking }

    [Header("Stats")]
    public int capacity = 5;
    public float speed = 14f;
    public float turnSpeed = 10f;
    public float collectTime = 0.8f;
    public float dockDistance = 2.5f;

    [Header("Obstacle Avoidance")]
    public float avoidDistance = 5f;
    public float avoidStrength = 2.5f;

    [Header("Serangan (boss fight)")]
    public int attackDamage = 1;
    public float attackReach = 0.8f;         // tambahan jarak di luar hitRadius target

    [Header("FX (opsional)")]
    public GameObject destroyEffect;

    /// <summary>Semua drone yang sedang aktif (dipakai boss untuk memeriksa drone di jalur terjangan).</summary>
    public static readonly List<DroneController> Active = new List<DroneController>();

    Rigidbody rb;
    Mothership home;
    DebrisCluster target;
    AttackableTarget attackTarget;
    bool attackReserved;
    int reserved;
    int cargo;
    bool hasCargo;
    bool isDead;
    Phase phase = Phase.ToTarget;
    float timer;

    void Awake()
    {
        int layer = LayerMask.NameToLayer("Drone");
        if (layer >= 0) gameObject.layer = layer;

        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.sleepThreshold = 0f;
    }

    void OnEnable()  { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    public void Init(Mothership ship, DebrisCluster cluster, int reservedAmount)
    {
        home = ship;
        target = cluster;
        reserved = reservedAmount;
    }

    /// <summary>Mode serang: terbang ke target (boss / anakan), menyerang sekali, lalu pulang.</summary>
    public void InitAttack(Mothership ship, AttackableTarget victim)
    {
        home = ship;
        attackTarget = victim;
        attackReserved = true;
        phase = Phase.Attacking;
    }

    /// <summary>Dihancurkan musuh (terjangan boss).</summary>
    public void KillByEnemy() { Die(); }

    void ReleaseAttackReservation()
    {
        if (attackReserved && attackTarget != null) attackTarget.ReleaseHit();
        attackReserved = false;
    }

    void FixedUpdate()
    {
        if (isDead || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || GameManager.Paused)
            return;

        if (home == null)
        {
            Destroy(gameObject);
            return;
        }

        float dt = Time.fixedDeltaTime;

        switch (phase)
        {
            case Phase.ToTarget:
                if (target == null) { phase = Phase.Returning; break; }
                MoveToward(target.transform.position, dt);
                if (FlatDistance(target.transform.position) <= target.approachRadius)
                {
                    phase = Phase.Collecting;
                    timer = collectTime;
                }
                break;

            case Phase.Collecting:
                timer -= dt;
                if (timer <= 0f)
                {
                    cargo = target != null ? target.Take(reserved) : 0;
                    reserved = 0;
                    hasCargo = cargo > 0;
                    phase = Phase.Returning;
                }
                break;

            case Phase.Attacking:
                if (attackTarget == null || !attackTarget.CanBeAttacked)
                {
                    ReleaseAttackReservation();
                    phase = Phase.Returning;
                    break;
                }
                MoveToward(attackTarget.Position, dt);
                if (FlatDistance(attackTarget.Position) <= attackTarget.hitRadius + attackReach)
                {
                    attackReserved = false;
                    attackTarget.ApplyDroneHit(attackDamage, rb.position);
                    phase = Phase.Returning;
                }
                break;

            case Phase.Returning:
                MoveToward(home.transform.position, dt);   // kapal induk boleh bergerak, drone tetap mengejar
                if (FlatDistance(home.transform.position) <= dockDistance)
                {
                    isDead = true;
                    home.ReceiveDrone(cargo);
                    Destroy(gameObject);
                }
                break;
        }
    }

    float FlatDistance(Vector3 p)
    {
        Vector3 d = p - rb.position; d.y = 0;
        return d.magnitude;
    }

    void MoveToward(Vector3 destination, float dt)
    {
        Vector3 pos = rb.position;
        Vector3 toDest = destination - pos; toDest.y = 0;
        Vector3 dir = toDest.sqrMagnitude > 0.0001f ? toDest.normalized : transform.forward;

        Vector3 avoid = Vector3.zero;
        var all = Asteroid.All;
        for (int i = 0; i < all.Count; i++)
        {
            Asteroid a = all[i];
            if (a == null) continue;
            Vector3 off = pos - a.transform.position; off.y = 0;
            float offMag = off.magnitude;
            float dist = offMag - a.radius;
            if (dist >= avoidDistance) continue;

            float weight = 1f - Mathf.Max(dist, 0f) / avoidDistance;
            Vector3 away = offMag > 0.001f ? (off / offMag) : Vector3.Cross(Vector3.up, dir);
            if (away.sqrMagnitude < 0.001f) away = Vector3.right;
            Vector3 tangent = Vector3.Cross(Vector3.up, away);
            if (Vector3.Dot(tangent, dir) < 0f) tangent = -tangent;     // selalu belok ke sisi yang searah tujuan
            avoid += (away * 0.6f + tangent * 0.8f) * weight;
        }

        Vector3 steer = dir + avoid * avoidStrength;
        steer = steer.sqrMagnitude > 0.001f ? steer.normalized : dir;

        pos += steer * speed * dt;
        pos.y = 0f;
        float maxRadius = GameManager.Instance ? GameManager.Instance.playAreaRadius : 70f;
        rb.MovePosition(Vector3.ClampMagnitude(pos, maxRadius));

        if (steer.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(steer, Vector3.up);
            float t = 1f - Mathf.Exp(-turnSpeed * dt);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, look, t));
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isDead || !Asteroid.HazardsEnabled) return;
        if (other.GetComponentInParent<Asteroid>() != null) Die();
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        ReleaseAttackReservation();
        if (target != null)
        {
            if (hasCargo) target.Restore(cargo);       // sampah jatuh kembali ke tumpukan
            else if (reserved > 0) target.Release(reserved);
        }

        if (home != null) home.OnDroneLost();
        if (destroyEffect) Instantiate(destroyEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
