using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Hover + klik pada tumpukan sampah untuk meluncurkan drone.</summary>
public class PlayerInput : MonoBehaviour
{
    public static bool LaunchLocked { get; set; }

    public Camera cam;
    public Mothership mothership;

    DebrisCluster hovered;
    AttackableTarget hoveredTarget;
    readonly RaycastHit[] hitBuffer = new RaycastHit[16];
    int debrisLayerMask;

    void Start()
    {
        if (!cam) cam = Camera.main;
        if (!mothership) mothership = Mothership.Instance;
        int mask = LayerMask.GetMask("Debris");
        debrisLayerMask = mask != 0 ? mask : ~0;
    }

    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || GameManager.Paused)
        {
            ClearHover();
            return;
        }

        if (!cam || !mothership) return;

        DebrisCluster found = null;
        AttackableTarget foundTarget = null;
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (!overUI)
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            int count = Physics.RaycastNonAlloc(ray, hitBuffer, 500f, debrisLayerMask, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var c = hitBuffer[i].collider.GetComponentInParent<DebrisCluster>();
                if (c != null && hitBuffer[i].distance < best) { best = hitBuffer[i].distance; found = c; }
            }

            // Boss / anakan: dicari lewat titik kursor di bidang tanah (tanpa collider)
            if (found == null && AttackableTarget.All.Count > 0) foundTarget = PickAttackTarget(ray);
        }

        if (found != hovered)
        {
            if (hovered != null) hovered.SetHighlighted(false);
            hovered = found;
            if (hovered != null) hovered.SetHighlighted(true);
        }

        if (foundTarget != hoveredTarget)
        {
            if (hoveredTarget != null) hoveredTarget.SetHighlighted(false);
            hoveredTarget = foundTarget;
            if (hoveredTarget != null) hoveredTarget.SetHighlighted(true);
        }

        if (!LaunchLocked && Input.GetMouseButtonDown(0))
        {
            if (hovered != null) mothership.LaunchDrones(hovered);
            else if (hoveredTarget != null) mothership.LaunchAttackDrones(hoveredTarget);
        }
    }

    AttackableTarget PickAttackTarget(Ray ray)
    {
        Plane ground = new Plane(Vector3.up, Vector3.zero);
        float enter;
        if (!ground.Raycast(ray, out enter)) return null;
        Vector3 p = ray.GetPoint(enter);

        AttackableTarget best = null;
        float bestDist = float.MaxValue;
        var list = AttackableTarget.All;
        for (int i = 0; i < list.Count; i++)
        {
            var t = list[i];
            if (t == null || !t.IsAlive) continue;
            Vector3 d = t.Position - p; d.y = 0f;
            float dist = d.magnitude;
            if (dist <= t.hoverRadius && dist < bestDist) { bestDist = dist; best = t; }
        }
        return best;
    }

    void ClearHover()
    {
        if (hovered != null)
        {
            hovered.SetHighlighted(false);
            hovered = null;
        }
        if (hoveredTarget != null)
        {
            hoveredTarget.SetHighlighted(false);
            hoveredTarget = null;
        }
    }
}
