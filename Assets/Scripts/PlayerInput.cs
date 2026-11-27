using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Hover + klik pada tumpukan sampah untuk meluncurkan drone.</summary>
public class PlayerInput : MonoBehaviour
{
    public static bool LaunchLocked { get; set; }

    public Camera cam;
    public Mothership mothership;

    DebrisCluster hovered;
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
        }

        if (found != hovered)
        {
            if (hovered != null) hovered.SetHighlighted(false);
            hovered = found;
            if (hovered != null) hovered.SetHighlighted(true);
        }

        if (hovered != null && !LaunchLocked && Input.GetMouseButtonDown(0))
            mothership.LaunchDrones(hovered);
    }

    void ClearHover()
    {
        if (hovered != null)
        {
            hovered.SetHighlighted(false);
            hovered = null;
        }
    }
}
