using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Schweeper.UI
{
    /// <summary>
    /// Memberikan rasa tombol taktil & responsif (smooth scale, micro-nudge, dan procedural SFX klik/hover).
    /// Menggunakan Time.unscaledDeltaTime sehingga tetap mulus saat game di-pause.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIButtonJuice : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        public float hoverScale = 1.045f;
        public float pressScale = 0.955f;
        public float smoothSpeed = 16f;
        public bool playSfx = true;

        Selectable selectable;
        Vector3 baseScale;
        Vector3 targetScale;
        bool hovered;
        bool pressed;
        bool initialized;

        static AudioSource sfxSource;
        static AudioClip hoverClip;
        static AudioClip clickClip;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
            targetScale = baseScale;
            initialized = true;
        }

        void OnEnable()
        {
            if (!initialized)
            {
                baseScale = transform.localScale;
                initialized = true;
            }
            hovered = false;
            pressed = false;
            targetScale = baseScale;
            transform.localScale = baseScale;
        }

        void Update()
        {
            if (!initialized) return;
            float t = 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, t);
        }

        bool IsInteractable() => selectable == null || selectable.IsInteractable();

        void UpdateTarget()
        {
            if (!IsInteractable())
            {
                targetScale = baseScale;
                return;
            }
            if (pressed) targetScale = baseScale * pressScale;
            else if (hovered) targetScale = baseScale * hoverScale;
            else targetScale = baseScale;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            hovered = true;
            UpdateTarget();
            if (playSfx) PlayHoverSfx();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
            UpdateTarget();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            pressed = true;
            UpdateTarget();
            if (playSfx) PlayClickSfx();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
            UpdateTarget();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!IsInteractable()) return;
            hovered = true;
            UpdateTarget();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            hovered = false;
            pressed = false;
            UpdateTarget();
        }

        static void EnsureAudio()
        {
            if (sfxSource == null)
            {
                var go = new GameObject("UIJuice_Audio");
                DontDestroyOnLoad(go);
                sfxSource = go.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f;
            }
            if (hoverClip == null) hoverClip = CreateToneClip("UI_Hover", 0.032f, 680f, 920f, 0.08f);
            if (clickClip == null) clickClip = CreateToneClip("UI_Click", 0.055f, 520f, 240f, 0.14f);
        }

        static AudioClip CreateToneClip(string name, float duration, float startFreq, float endFreq, float gain)
        {
            int sr = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            var data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float freq = Mathf.Lerp(startFreq, endFreq, u);
                phase += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Sin(u * Mathf.PI) * (1f - u * 0.6f);
                data[i] = Mathf.Sin(phase) * env * gain;
            }
            var clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void PlayHoverSfx()
        {
            EnsureAudio();
            if (sfxSource && hoverClip) sfxSource.PlayOneShot(hoverClip);
        }

        static void PlayClickSfx()
        {
            EnsureAudio();
            if (sfxSource && clickClip) sfxSource.PlayOneShot(clickClip);
        }
    }
}
