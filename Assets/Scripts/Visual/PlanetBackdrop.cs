using UnityEngine;

/// <summary>Planet raksasa di bawah bidang permainan sebagai latar (Bumi/Bulan/Mars sesuai level).</summary>
public class PlanetBackdrop : MonoBehaviour
{
    public float diameter = 300f;
    public float centerY = -200f;       // puncak planet berada di centerY + diameter/2
    public float spin = 1.5f;

    void Start()
    {
        var pv = gameObject.AddComponent<PlanetVisual>();
        pv.planetId = GameManager.Instance != null ? GameManager.Instance.Level.id : "earth";
        pv.diameter = diameter;
        pv.spinDegreesPerSecond = spin;
        transform.position = new Vector3(0f, centerY, 0f);
    }
}
