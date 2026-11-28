using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 34f, -20f);
    public float smooth = 5f;
    public float dashFovBoost = 10f;      // FOV melebar sesaat saat dash

    Camera cam;
    float baseFov;
    Vector3 basePos;
    bool basePosReady;

    // Getar kamera (dipakai boss fight). Aman dipanggil walau tidak ada CameraFollow di scene.
    static float shakeAmplitude, shakeTime, shakeDuration;

    public static void Shake(float amplitude, float duration)
    {
        if (amplitude < shakeAmplitude * Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDuration))) return;   // jangan melemahkan getaran yang sedang berjalan
        shakeAmplitude = amplitude;
        shakeDuration = Mathf.Max(0.05f, duration);
        shakeTime = shakeDuration;
    }

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam) baseFov = cam.fieldOfView;
        shakeAmplitude = 0f;
        shakeTime = 0f;
    }

    void LateUpdate()
    {
        if (!target) return;
        float dt = Time.deltaTime;
        if (!basePosReady) { basePos = transform.position; basePosReady = true; }
        basePos = Vector3.Lerp(basePos, target.position + offset, 1f - Mathf.Exp(-smooth * dt));

        Vector3 shake = Vector3.zero;
        if (shakeTime > 0f)
        {
            shakeTime -= dt;
            float k = Mathf.Clamp01(shakeTime / shakeDuration);
            shake = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * (shakeAmplitude * k);
        }
        transform.position = basePos + shake;
        transform.rotation = Quaternion.LookRotation(-offset.normalized, Vector3.up);

        if (cam && Mothership.Instance)
        {
            float goal = baseFov + dashFovBoost * Mothership.Instance.BoostAmount01;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, goal, 1f - Mathf.Exp(-10f * dt));
        }
    }
}
