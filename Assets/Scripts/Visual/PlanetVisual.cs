using UnityEngine;

/// <summary>
/// Memuat model planet dari Resources/Planets/{planetId}.prefab dan otomatis menyesuaikan ukurannya.
/// GANTI MODEL: timpa/edit prefab di Assets/Resources/Planets (mis. Earth.prefab, Moon.prefab, Mars.prefab).
/// Ukuran asli model tidak masalah, akan dinormalkan ke 'diameter'.
/// </summary>
public class PlanetVisual : MonoBehaviour
{
    public string planetId = "earth";
    public float diameter = 2f;
    public float spinDegreesPerSecond = 8f;

    Transform holder;

    public Transform Holder { get { return holder; } }

    void Start()
    {
        var prefab = Resources.Load<GameObject>("Planets/" + planetId);
        if (prefab == null)
        {
            Debug.LogWarning("PlanetVisual: Resources/Planets/" + planetId + ".prefab tidak ditemukan. Jalankan menu Schweeper > Build ALL.");
            return;
        }

        holder = new GameObject("ModelHolder").transform;
        holder.SetParent(transform, false);

        GameObject model = Instantiate(prefab, holder);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Bounds b = default(Bounds);
        bool has = false;
        foreach (var r in model.GetComponentsInChildren<Renderer>())
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        if (!has) return;

        float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (size < 0.0001f) return;

        model.transform.position += holder.position - b.center;   // pusatkan model
        holder.localScale = Vector3.one * (diameter / size);        // normalkan ukuran
    }

    void Update()
    {
        if (holder != null && spinDegreesPerSecond != 0f)
            holder.Rotate(0f, spinDegreesPerSecond * Time.deltaTime, 0f, Space.Self);
    }
}
