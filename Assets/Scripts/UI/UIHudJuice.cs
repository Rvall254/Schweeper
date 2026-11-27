using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Schweeper.UI
{
    /// <summary>
    /// Polish visual HUD gameplay: heart pulse saat terkena damage, dan staggered pop-in bintang di EndPanel.
    /// Tidak mengubah logika gameplay maupun game flow.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIHudJuice : MonoBehaviour
    {
        public UIManager uiManager;

        int lastHearts = -1;
        bool wasEndActive;
        Vector3[] heartBaseScales;
        float[] heartPunchTimers;

        void Start()
        {
            if (!uiManager) uiManager = FindAnyObjectByType<UIManager>();
            if (uiManager && uiManager.heartImages != null)
            {
                int n = uiManager.heartImages.Length;
                heartBaseScales = new Vector3[n];
                heartPunchTimers = new float[n];
                for (int i = 0; i < n; i++)
                    heartBaseScales[i] = uiManager.heartImages[i] ? uiManager.heartImages[i].transform.localScale : Vector3.one;
            }
        }

        void LateUpdate()
        {
            if (!uiManager) return;

            var ship = Mothership.Instance;
            if (ship != null && uiManager.heartImages != null)
            {
                if (lastHearts > 0 && ship.CurrentHearts < lastHearts)
                {
                    int idx = Mathf.Clamp(ship.CurrentHearts, 0, uiManager.heartImages.Length - 1);
                    if (heartPunchTimers != null && idx < heartPunchTimers.Length)
                        heartPunchTimers[idx] = 0.35f;
                }
                lastHearts = ship.CurrentHearts;

                if (heartPunchTimers != null)
                {
                    for (int i = 0; i < heartPunchTimers.Length; i++)
                    {
                        if (heartPunchTimers[i] <= 0f || !uiManager.heartImages[i]) continue;
                        heartPunchTimers[i] = Mathf.Max(0f, heartPunchTimers[i] - Time.unscaledDeltaTime);
                        float u = heartPunchTimers[i] / 0.35f;
                        float s = 1f + Mathf.Sin(u * Mathf.PI * 3f) * 0.22f * u;
                        uiManager.heartImages[i].transform.localScale = heartBaseScales[i] * s;
                        if (heartPunchTimers[i] <= 0f)
                            uiManager.heartImages[i].transform.localScale = heartBaseScales[i];
                    }
                }
            }

            // Staggered star pop-in saat EndPanel aktif
            bool endActive = uiManager.endPanel != null && uiManager.endPanel.activeInHierarchy;
            if (endActive && !wasEndActive && uiManager.endStars != null)
            {
                StartCoroutine(PopStarsRoutine());
            }
            wasEndActive = endActive;
        }

        IEnumerator PopStarsRoutine()
        {
            var stars = uiManager.endStars;
            int earned = GameManager.Instance != null ? GameManager.Instance.LastStars : stars.Length;

            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] && stars[i].gameObject.activeSelf)
                    stars[i].transform.localScale = i < earned ? Vector3.zero : Vector3.one;
            }

            yield return new WaitForSecondsRealtime(0.14f);

            for (int i = 0; i < stars.Length && i < earned; i++)
            {
                if (!stars[i] || !stars[i].gameObject.activeSelf) continue;
                StartCoroutine(PopOneStar(stars[i].transform));
                yield return new WaitForSecondsRealtime(0.12f);
            }
        }

        IEnumerator PopOneStar(Transform tr)
        {
            float t = 0f;
            float dur = 0.28f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float c1 = 1.70158f;
                float c3 = c1 + 1f;
                float s = 1f + c3 * Mathf.Pow(u - 1f, 3f) + c1 * Mathf.Pow(u - 1f, 2f);
                if (tr) tr.localScale = Vector3.one * s;
                yield return null;
            }
            if (tr) tr.localScale = Vector3.one;
        }
    }
}
