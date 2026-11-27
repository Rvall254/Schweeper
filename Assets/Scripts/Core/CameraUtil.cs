using UnityEngine;

public static class CameraUtil
{
    /// <summary>
    /// Posisi kamera yang menatap 'focus' dari 'offset', lalu digeser supaya subjek tampil di sisi KANAN layar.
    /// shiftFraction 0 = tengah, 0.4 = sekitar 70% lebar layar.
    /// </summary>
    public static void Pose(Camera cam, Vector3 focus, Vector3 offset, float shiftFraction,
                            out Vector3 pos, out Quaternion rot)
    {
        rot = Quaternion.LookRotation(-offset.normalized, Vector3.up);
        float dist = offset.magnitude;
        float halfH = dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfW = halfH * cam.aspect;
        pos = focus + offset - (rot * Vector3.right) * halfW * shiftFraction;
    }
}
