using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Schweeper.UI
{
    /// <summary>
    /// Memutar VideoClip sebagai icon UI transparan (tanpa latar hitam) yang looping halus di dalam RawImage.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    [RequireComponent(typeof(VideoPlayer))]
    public class LoopingVideoIcon : MonoBehaviour
    {
        [Header("Video")]
        public VideoClip videoClip;
        public bool muteAudio = true;

        [Header("Transparent Background (Black Key)")]
        public Shader transparentKeyShader;
        [Range(0f, 0.25f)] public float keyCutoff = 0.018f;
        [Range(0.001f, 0.2f)] public float keySmoothness = 0.035f;
        [Range(1f, 3.5f)] public float iconZoom = 2.0f;
        public Vector2 uvOffset = Vector2.zero;

        RawImage rawImage;
        VideoPlayer player;
        RenderTexture rt;
        Material runtimeMat;

        static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
        static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        static readonly int ZoomId = Shader.PropertyToID("_Zoom");
        static readonly int OffsetId = Shader.PropertyToID("_Offset");

        void Awake()
        {
            rawImage = GetComponent<RawImage>();
            player = GetComponent<VideoPlayer>();
        }

        void OnEnable()
        {
            SetupAndPlay();
        }

        void Update()
        {
            // Sinkronkan parameter agar bisa di-tweak live di Inspector saat Play Mode
            if (runtimeMat != null)
            {
                runtimeMat.SetFloat(CutoffId, keyCutoff);
                runtimeMat.SetFloat(SmoothnessId, keySmoothness);
                runtimeMat.SetFloat(ZoomId, iconZoom);
                runtimeMat.SetVector(OffsetId, new Vector4(uvOffset.x, uvOffset.y, 0f, 0f));
            }
        }

        void SetupAndPlay()
        {
            if (!player || !rawImage) return;
            if (videoClip != null) player.clip = videoClip;
            if (player.clip == null) return;

            int w = Mathf.Max(64, (int)player.clip.width);
            int h = Mathf.Max(64, (int)player.clip.height);
            if (rt == null || rt.width != w || rt.height != h)
            {
                ReleaseRT();
                rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
                {
                    name = "LoopingVideoIcon_RT",
                    filterMode = FilterMode.Bilinear
                };
                rt.Create();
            }

            if (runtimeMat == null)
            {
                Shader sh = transparentKeyShader != null
                    ? transparentKeyShader
                    : Shader.Find("Schweeper/UIVideoTransparentKey");
                if (sh != null)
                {
                    runtimeMat = new Material(sh) { name = "LoopingVideoIcon_Mat" };
                    runtimeMat.SetFloat(CutoffId, keyCutoff);
                    runtimeMat.SetFloat(SmoothnessId, keySmoothness);
                    runtimeMat.SetFloat(ZoomId, iconZoom);
                    runtimeMat.SetVector(OffsetId, new Vector4(uvOffset.x, uvOffset.y, 0f, 0f));
                }
            }

            rawImage.texture = rt;
            if (runtimeMat != null) rawImage.material = runtimeMat;
            rawImage.color = Color.white;
            rawImage.raycastTarget = false;

            player.playOnAwake = true;
            player.isLooping = true;
            player.waitForFirstFrame = true;
            player.skipOnDrop = true;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = rt;
            player.audioOutputMode = muteAudio ? VideoAudioOutputMode.None : VideoAudioOutputMode.Direct;
            player.Play();
        }

        void OnDestroy()
        {
            if (player) player.targetTexture = null;
            if (rawImage)
            {
                rawImage.texture = null;
                if (rawImage.material == runtimeMat) rawImage.material = null;
            }
            if (runtimeMat != null) { Destroy(runtimeMat); runtimeMat = null; }
            ReleaseRT();
        }

        void ReleaseRT()
        {
            if (rt != null)
            {
                rt.Release();
                Destroy(rt);
                rt = null;
            }
        }
    }
}
