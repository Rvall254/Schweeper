using System.Collections.Generic;
using UnityEngine;

/// <summary>Rintangan yang melayang. Prefab butuh Collider (Is Trigger) + kinematic Rigidbody.</summary>
[RequireComponent(typeof(Rigidbody))]
public class Asteroid : MonoBehaviour
{
    public static readonly List<Asteroid> All = new List<Asteroid>();
    public static bool HazardsEnabled = true;     // dimatikan sementara saat tutorial
    public static float SpeedMultiplier = 1f;     // diatur per-planet

    public float radius = 2f;                // dipakai drone untuk menghindar
    public float minSpeed = 1f;
    public float maxSpeed = 4f;
    public float spinSpeed = 20f;

    Rigidbody rb;
    Vector3 velocity;
    Vector3 spinAxis;

    void Awake()
    {
        int layer = LayerMask.NameToLayer("Asteroid");
        if (layer >= 0) gameObject.layer = layer;

        rb = GetComponent<Rigidbody>();
        if (!rb) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezePositionY;
    }

    void OnEnable()  { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        Vector2 d = Random.insideUnitCircle;
        if (d.sqrMagnitude < 0.0001f) d = Vector2.right;
        d.Normalize();
        velocity = new Vector3(d.x, 0f, d.y) * Random.Range(minSpeed, maxSpeed) * SpeedMultiplier;
        spinAxis = Random.onUnitSphere;
        if (spinAxis.sqrMagnitude < 0.0001f) spinAxis = Vector3.up;
    }

    void FixedUpdate()
    {
        if (GameManager.Instance != null && (GameManager.Instance.State != GameState.Playing || GameManager.Paused))
            return;

        float dt = Time.fixedDeltaTime;
        Vector3 p = rb.position + velocity * dt;
        p.y = 0f;

        float R = GameManager.Instance ? GameManager.Instance.playAreaRadius : 70f;
        if (p.magnitude > R)
        {
            Vector3 normal = -p.normalized;
            if (Vector3.Dot(velocity, p) > 0f) velocity = Vector3.Reflect(velocity, normal);
            p = p.normalized * R;
        }

        rb.MovePosition(p);
        rb.MoveRotation(Quaternion.AngleAxis(spinSpeed * dt, spinAxis) * rb.rotation);
    }
}
