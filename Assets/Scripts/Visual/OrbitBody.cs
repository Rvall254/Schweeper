using UnityEngine;

/// <summary>Mengorbit titik asal parent (localPosition). Untuk bulan: jadikan child dari node planetnya.</summary>
public class OrbitBody : MonoBehaviour
{
    public float radius = 10f;
    public float degreesPerSecond = 10f;
    public float startAngle = 0f;
    public bool paused;

    float angle;

    void Start() { angle = startAngle; Apply(); }

    void Update()
    {
        if (paused) return;
        angle += degreesPerSecond * Time.deltaTime;
        Apply();
    }

    void Apply()
    {
        float r = angle * Mathf.Deg2Rad;
        transform.localPosition = new Vector3(Mathf.Cos(r), 0f, Mathf.Sin(r)) * radius;
    }
}
