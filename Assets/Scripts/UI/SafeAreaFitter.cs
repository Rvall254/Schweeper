using UnityEngine;

namespace Schweeper.UI
{
    /// <summary>
    /// Menyesuaikan RectTransform agar selalu berada di dalam Screen.safeArea
    /// (aman untuk notch, rounded corners, dan layar ultrawide).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        RectTransform rt;
        Rect lastSafeArea;
        Vector2Int lastScreenSize;

        void Awake()
        {
            rt = GetComponent<RectTransform>();
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
                Apply();
        }

        void Apply()
        {
            if (!rt || Screen.width <= 0 || Screen.height <= 0) return;
            Rect sa = Screen.safeArea;
            lastSafeArea = sa;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 min = sa.position;
            Vector2 max = sa.position + sa.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
