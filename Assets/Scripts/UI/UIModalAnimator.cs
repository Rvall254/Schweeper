using UnityEngine;

namespace Schweeper.UI
{
    /// <summary>
    /// Animasi masuk modal yang halus (fade-in + easeOutBack scale pop) menggunakan Time.unscaledDeltaTime
    /// sehingga tetap mulus saat Pause (Time.timeScale == 0).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class UIModalAnimator : MonoBehaviour
    {
        public float duration = 0.22f;
        public float startScale = 0.90f;
        public CanvasGroup backdropScrim;

        CanvasGroup cg;
        Vector3 baseScale;
        float elapsed;
        bool animating;
        bool initialized;

        void Awake()
        {
            cg = GetComponent<CanvasGroup>();
            baseScale = transform.localScale;
            initialized = true;
        }

        void OnEnable()
        {
            if (!initialized)
            {
                cg = GetComponent<CanvasGroup>();
                baseScale = transform.localScale;
                initialized = true;
            }
            elapsed = 0f;
            animating = true;
            cg.alpha = 0f;
            transform.localScale = baseScale * startScale;
            if (backdropScrim)
            {
                backdropScrim.gameObject.SetActive(true);
                backdropScrim.alpha = 0f;
            }
        }

        void OnDisable()
        {
            if (backdropScrim) backdropScrim.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!animating) return;
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

            // EaseOutBack untuk scale pop profesional
            float c1 = 1.45f;
            float c3 = c1 + 1f;
            float back = 1f + c3 * Mathf.Pow(u - 1f, 3f) + c1 * Mathf.Pow(u - 1f, 2f);
            float fade = 1f - Mathf.Pow(1f - u, 3f);

            cg.alpha = fade;
            transform.localScale = Vector3.LerpUnclamped(baseScale * startScale, baseScale, back);
            if (backdropScrim) backdropScrim.alpha = fade;

            if (u >= 1f)
            {
                cg.alpha = 1f;
                transform.localScale = baseScale;
                if (backdropScrim) backdropScrim.alpha = 1f;
                animating = false;
            }
        }
    }
}
