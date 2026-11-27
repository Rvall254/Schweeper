using TMPro;
using UnityEngine;

namespace Schweeper.UI
{
    /// <summary>
    /// Menyembunyikan / memunculkan backing pill secara halus sesuai apakah TMP_Text memiliki isi teks.
    /// Mencegah kotak kosong melayang saat Toast / ChapterText / Stats sedang kosong.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class UITextBackdropSync : MonoBehaviour
    {
        public TMP_Text sourceText;
        public float fadeSpeed = 14f;

        CanvasGroup cg;

        void Awake()
        {
            cg = GetComponent<CanvasGroup>();
            bool show = ShouldShow();
            cg.alpha = show ? 1f : 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }

        bool ShouldShow()
        {
            return sourceText != null &&
                   sourceText.gameObject.activeInHierarchy &&
                   !string.IsNullOrWhiteSpace(sourceText.text);
        }

        void LateUpdate()
        {
            if (!cg) return;
            float target = ShouldShow() ? 1f : 0f;
            float t = 1f - Mathf.Exp(-fadeSpeed * Time.unscaledDeltaTime);
            cg.alpha = Mathf.Lerp(cg.alpha, target, t);
            if (Mathf.Abs(cg.alpha - target) < 0.005f) cg.alpha = target;
        }
    }
}
