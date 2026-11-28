using UnityEngine;

/// <summary>Cincin gelombang kejut yang membesar dan memudar. Dibuat oleh BossFx.SpawnShockwave.</summary>
public class BossShockwave : MonoBehaviour
{
    MeshRenderer mr;
    Color color;
    float maxRadius, duration, age;

    public void Init(MeshRenderer renderer, Color c, float radius, float seconds)
    {
        mr = renderer;
        color = c;
        maxRadius = Mathf.Max(0.5f, radius);
        duration = Mathf.Max(0.1f, seconds);
        Apply(0f);
    }

    void Update()
    {
        age += Time.deltaTime;
        float u = Mathf.Clamp01(age / duration);
        Apply(u);
        if (u >= 1f) Destroy(gameObject);
    }

    void Apply(float u)
    {
        float eased = 1f - (1f - u) * (1f - u);
        float r = Mathf.Lerp(0.3f, maxRadius, eased);
        transform.localScale = new Vector3(r, 1f, r);
        BossFx.SetColor(mr, new Color(color.r, color.g, color.b, color.a * (1f - u)));
    }
}
