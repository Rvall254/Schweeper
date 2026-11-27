using UnityEngine;
using UnityEngine.UI;

namespace Schweeper.UI
{
    /// <summary>
    /// Transisi fade-in halus dari gelap saat scene baru dibuka.
    /// </summary>
    [DisallowMultipleComponent]
    public class UISceneFadeIn : MonoBehaviour
    {
        public float duration = 0.35f;
        Image img;
        float elapsed;

        void Awake()
        {
            img = GetComponent<Image>();
            if (img)
            {
                img.color = new Color(0.03f, 0.06f, 0.10f, 1f);
                img.raycastTarget = false;
            }
        }

        void Update()
        {
            if (!img) { enabled = false; return; }
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float a = 1f - (u * u * (3f - 2f * u)); // smoothstep fade out
            var c = img.color;
            c.a = a;
            img.color = c;
            if (u >= 1f)
            {
                gameObject.SetActive(false);
                enabled = false;
            }
        }
    }
}
