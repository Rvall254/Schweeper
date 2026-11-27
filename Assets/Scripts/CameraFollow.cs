using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 34f, -20f);
    public float smooth = 5f;
    public float dashFovBoost = 10f;      // FOV melebar sesaat saat dash

    Camera cam;
    float baseFov;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam) baseFov = cam.fieldOfView;
    }

    void LateUpdate()
    {
        if (!target) return;
        float dt = Time.deltaTime;
        transform.position = Vector3.Lerp(transform.position, target.position + offset, 1f - Mathf.Exp(-smooth * dt));
        transform.rotation = Quaternion.LookRotation(-offset.normalized, Vector3.up);

        if (cam && Mothership.Instance)
        {
            float goal = baseFov + dashFovBoost * Mothership.Instance.BoostAmount01;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, goal, 1f - Mathf.Exp(-10f * dt));
        }
    }
}
