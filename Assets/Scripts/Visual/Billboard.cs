using UnityEngine;

/// <summary>Label 3D yang selalu menghadap kamera, ukurannya konstan di layar, dan diletakkan di atas induknya.</summary>
public class Billboard : MonoBehaviour
{
    public float screenScale = 0.025f;   // ukuran relatif terhadap jarak kamera
    public float baseOffset = 1f;        // jarak di atas pusat induk (unit dunia)

    Camera cam;

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || transform.parent == null) return;

        float dist = Vector3.Distance(cam.transform.position, transform.parent.position);
        float scale = dist * screenScale;
        transform.localScale = Vector3.one * scale;
        transform.rotation = cam.transform.rotation;
        transform.position = transform.parent.position + cam.transform.up * (baseOffset + scale * 1.2f);
    }
}
