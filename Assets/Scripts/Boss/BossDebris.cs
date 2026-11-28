using UnityEngine;

/// <summary>Serpihan efek ledakan sederhana. Dibuat oleh BossFx.SpawnBurst.</summary>
public class BossDebris : MonoBehaviour
{
    Vector3 velocity, spin, baseScale;
    float life, age;

    public void Init(Vector3 v, Vector3 spinDegPerSec, float lifeSeconds)
    {
        velocity = v;
        spin = spinDegPerSec;
        life = Mathf.Max(0.1f, lifeSeconds);
        baseScale = transform.localScale;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age >= life) { Destroy(gameObject); return; }

        transform.position += velocity * dt;
        velocity *= Mathf.Exp(-1.6f * dt);
        transform.Rotate(spin * dt, Space.Self);
        float k = 1f - age / life;
        transform.localScale = baseScale * Mathf.Clamp01(k * 1.5f);
    }
}
