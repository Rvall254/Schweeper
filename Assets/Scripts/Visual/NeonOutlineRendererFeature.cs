using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Full-screen URP Renderer Feature yang menambahkan neon edge-detection outline
/// (berbasis Depth + Normals opsional) ke seluruh objek 3D opaque di Schweeper.
/// </summary>
public class NeonOutlineRendererFeature : ScriptableRendererFeature
{
    [Serializable]
    public class Settings
    {
        [Tooltip("Shader Schweeper/NeonOutline. Disimpan di sini agar selalu ikut ter-build.")]
        public Shader outlineShader;

        [Tooltip("Titik injeksi pass. BeforeRenderingTransparents membuat objek transparan (OrbitRing, VFX) bebas outline, dan HDR tetap kena Bloom.")]
        public RenderPassEvent renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;

        [Tooltip("Tampilkan outline juga di Scene View editor.")]
        public bool renderInSceneView = true;

        [Header("Neon Appearance (Ice-Tech Cyan)")]
        [ColorUsage(true, true)]
        [Tooltip("Warna Ice-Tech Cyan yang kontras namun nyaman di mata pada latar angkasa gelap.")]
        public Color outlineColor = new Color(0.30f, 0.88f, 0.96f, 1.0f);

        [Range(0.5f, 6.0f)]
        [Tooltip("Pengali kecerahan HDR untuk efek neon/glow.")]
        public float glowIntensity = 1.45f;

        [Range(0.5f, 5.0f)]
        [Tooltip("Ketebalan garis outline dalam satuan piksel.")]
        public float thickness = 1.6f;

        [Range(0.0f, 1.0f)]
        [Tooltip("Transparansi keseluruhan outline.")]
        public float opacity = 0.82f;

        [Header("Edge Detection")]
        [Range(0.01f, 2.0f)]
        [Tooltip("Sensitivitas siluet luar (depth). Makin kecil = makin mudah muncul garis.")]
        public float depthThreshold = 0.14f;

        [Range(0.0f, 4.0f)]
        [Tooltip("Mengurangi garis palsu pada permukaan miring.")]
        public float grazingAngleBoost = 1.2f;

        [Range(0.05f, 2.0f)]
        [Tooltip("Sensitivitas sudut/lipatan permukaan (normals).")]
        public float normalThreshold = 0.45f;

        [Range(0.0f, 1.5f)]
        [Tooltip("Intensitas garis lipatan dalam (0 = hemat GPU, skip DepthNormals prepass).")]
        public float innerCreaseIntensity = 0.25f;

        [Range(0.01f, 0.5f)]
        [Tooltip("Kehalusan tepi garis (anti-aliasing).")]
        public float edgeSmoothness = 0.14f;

        [Header("Distance Fade (Opsional)")]
        [Range(0.0f, 500.0f)]
        [Tooltip("Jarak maksimum outline dari kamera. Isi 0 untuk tanpa batas jarak.")]
        public float maxDistance = 0.0f;

        [Range(1.0f, 200.0f)]
        [Tooltip("Rentang transisi pudar mendekati Max Distance.")]
        public float fadeRange = 50.0f;
    }

    public Settings settings = new Settings();

    private Material m_Material;
    private NeonOutlinePass m_Pass;

    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int GlowIntensityId = Shader.PropertyToID("_GlowIntensity");
    private static readonly int ThicknessId = Shader.PropertyToID("_Thickness");
    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
    private static readonly int DepthThresholdId = Shader.PropertyToID("_DepthThreshold");
    private static readonly int DepthNormalModId = Shader.PropertyToID("_DepthNormalMod");
    private static readonly int NormalThresholdId = Shader.PropertyToID("_NormalThreshold");
    private static readonly int CreaseIntensityId = Shader.PropertyToID("_CreaseIntensity");
    private static readonly int EdgeSmoothnessId = Shader.PropertyToID("_EdgeSmoothness");
    private static readonly int MaxDistanceId = Shader.PropertyToID("_MaxDistance");
    private static readonly int FadeRangeId = Shader.PropertyToID("_FadeRange");
    private static readonly int BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");

    public override void Create()
    {
        m_Pass = new NeonOutlinePass(name);
        EnsureMaterial();
    }

    private bool EnsureMaterial()
    {
        if (m_Material != null)
            return true;

        Shader shader = settings.outlineShader != null
            ? settings.outlineShader
            : Shader.Find("Schweeper/NeonOutline");

        if (shader == null)
            return false;

        m_Material = CoreUtils.CreateEngineMaterial(shader);
        return m_Material != null;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        CameraType camType = renderingData.cameraData.cameraType;
        if (camType == CameraType.Preview || camType == CameraType.Reflection)
            return;
        if (camType == CameraType.SceneView && !settings.renderInSceneView)
            return;

        if (!EnsureMaterial())
            return;

        bool useNormals = settings.innerCreaseIntensity > 0.001f;
        if (useNormals) m_Material.EnableKeyword("_USE_INNER_CREASE");
        else m_Material.DisableKeyword("_USE_INNER_CREASE");

        m_Material.SetColor(OutlineColorId, settings.outlineColor);
        m_Material.SetFloat(GlowIntensityId, settings.glowIntensity);
        m_Material.SetFloat(ThicknessId, settings.thickness);
        m_Material.SetFloat(OpacityId, settings.opacity);
        m_Material.SetFloat(DepthThresholdId, settings.depthThreshold);
        m_Material.SetFloat(DepthNormalModId, settings.grazingAngleBoost);
        m_Material.SetFloat(NormalThresholdId, settings.normalThreshold);
        m_Material.SetFloat(CreaseIntensityId, settings.innerCreaseIntensity);
        m_Material.SetFloat(EdgeSmoothnessId, settings.edgeSmoothness);
        m_Material.SetFloat(MaxDistanceId, settings.maxDistance);
        m_Material.SetFloat(FadeRangeId, settings.fadeRange);

        m_Pass.renderPassEvent = settings.renderPassEvent;
        m_Pass.ConfigureInput(useNormals
            ? (ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal)
            : ScriptableRenderPassInput.Depth);
        m_Pass.Setup(m_Material, useNormals);

        renderer.EnqueuePass(m_Pass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(m_Material);
        m_Material = null;
    }

    private sealed class NeonOutlinePass : ScriptableRenderPass
    {
        private Material m_Material;
        private bool m_UseNormals;
        private readonly MaterialPropertyBlock m_PropertyBlock = new MaterialPropertyBlock();

        public NeonOutlinePass(string passName)
        {
            profilingSampler = new ProfilingSampler(string.IsNullOrEmpty(passName) ? "NeonOutline" : passName);
        }

        public void Setup(Material material, bool useNormals)
        {
            m_Material = material;
            m_UseNormals = useNormals;
        }

        private sealed class PassData
        {
            internal Material material;
            internal MaterialPropertyBlock propertyBlock;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (m_Material == null)
                return;

            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            if (!resourceData.activeColorTexture.IsValid())
                return;

            using (var builder = renderGraph.AddRasterRenderPass<PassData>(passName, out var passData, profilingSampler))
            {
                passData.material = m_Material;
                passData.propertyBlock = m_PropertyBlock;

                if (resourceData.cameraDepthTexture.IsValid())
                    builder.UseTexture(resourceData.cameraDepthTexture, AccessFlags.Read);

                if (m_UseNormals && resourceData.cameraNormalsTexture.IsValid())
                    builder.UseTexture(resourceData.cameraNormalsTexture, AccessFlags.Read);

                builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);

                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                {
                    data.propertyBlock.Clear();
                    data.propertyBlock.SetVector(BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
                    context.cmd.DrawProcedural(Matrix4x4.identity, data.material, 0, MeshTopology.Triangles, 3, 1, data.propertyBlock);
                });
            }
        }
    }
}
