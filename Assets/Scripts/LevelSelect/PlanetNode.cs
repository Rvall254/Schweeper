using TMPro;
using UnityEngine;

/// <summary>Planet yang bisa diklik di scene Pilih Planet. Butuh Collider.</summary>
public class PlanetNode : MonoBehaviour
{
    public string planetId = "earth";
    public float focusDistance = 8f;          // jarak kamera saat planet dipilih
    public TMP_Text label;                    // label 3D (opsional)

    public PlanetData Data { get { return PlanetDatabase.Get(planetId); } }
    public OrbitBody Orbit { get { return GetComponent<OrbitBody>(); } }
}
