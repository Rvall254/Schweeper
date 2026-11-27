Shader "Schweeper/NeonOutline"
{
    Properties
    {
        [HDR] _OutlineColor ("Outline Color", Color) = (0.30, 0.88, 0.96, 1.0)
        _GlowIntensity ("Glow Intensity", Range(0.5, 6.0)) = 1.45
        _Thickness ("Thickness (Pixels)", Range(0.5, 5.0)) = 1.6
        _Opacity ("Opacity", Range(0.0, 1.0)) = 0.82
        _DepthThreshold ("Depth Threshold", Range(0.01, 2.0)) = 0.14
        _DepthNormalMod ("Grazing Angle Boost", Range(0.0, 4.0)) = 1.2
        _NormalThreshold ("Normal Threshold", Range(0.05, 2.0)) = 0.45
        _CreaseIntensity ("Inner Crease Intensity", Range(0.0, 1.5)) = 0.25
        _EdgeSmoothness ("Edge Smoothness", Range(0.01, 0.5)) = 0.14
        _MaxDistance ("Max Distance (0 = Unlimited)", Range(0.0, 500.0)) = 0.0
        _FadeRange ("Distance Fade Range", Range(1.0, 200.0)) = 50.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "NeonOutlinePass"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _USE_INNER_CREASE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #if defined(_USE_INNER_CREASE)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #endif

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _GlowIntensity;
                float _Thickness;
                float _Opacity;
                float _DepthThreshold;
                float _DepthNormalMod;
                float _NormalThreshold;
                float _CreaseIntensity;
                float _EdgeSmoothness;
                float _MaxDistance;
                float _FadeRange;
            CBUFFER_END

            bool IsSkyDepth(float rawDepth)
            {
                #if UNITY_REVERSED_Z
                    return rawDepth <= 0.00001;
                #else
                    return rawDepth >= 0.99999;
                #endif
            }

            float GetLinearEyeDepth(float rawDepth)
            {
                if (unity_OrthoParams.w > 0.5)
                {
                    #if UNITY_REVERSED_Z
                        return lerp(_ProjectionParams.z, _ProjectionParams.y, rawDepth);
                    #else
                        return lerp(_ProjectionParams.y, _ProjectionParams.z, rawDepth);
                    #endif
                }
                return LinearEyeDepth(rawDepth, _ZBufferParams);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float2 texel = _CameraDepthTexture_TexelSize.xy;

                float halfFloor = floor(_Thickness * 0.5);
                float halfCeil  = ceil(_Thickness * 0.5);

                // Roberts Cross 4-tap diagonal kernel
                float2 uv0 = uv - texel * halfFloor;
                float2 uv1 = uv + texel * halfCeil;
                float2 uv2 = uv + float2(texel.x * halfCeil, -texel.y * halfFloor);
                float2 uv3 = uv + float2(-texel.x * halfFloor, texel.y * halfCeil);

                float raw0 = SampleSceneDepth(uv0);
                float raw1 = SampleSceneDepth(uv1);
                float raw2 = SampleSceneDepth(uv2);
                float raw3 = SampleSceneDepth(uv3);

                bool sky0 = IsSkyDepth(raw0);
                bool sky1 = IsSkyDepth(raw1);
                bool sky2 = IsSkyDepth(raw2);
                bool sky3 = IsSkyDepth(raw3);

                // Skip empty skybox space
                if (sky0 && sky1 && sky2 && sky3)
                    return half4(0.0, 0.0, 0.0, 0.0);

                float eye0 = sky0 ? _ProjectionParams.z : GetLinearEyeDepth(raw0);
                float eye1 = sky1 ? _ProjectionParams.z : GetLinearEyeDepth(raw1);
                float eye2 = sky2 ? _ProjectionParams.z : GetLinearEyeDepth(raw2);
                float eye3 = sky3 ? _ProjectionParams.z : GetLinearEyeDepth(raw3);

                float minDepth = min(min(eye0, eye1), min(eye2, eye3));

                // Optional distance fade
                float distFade = 1.0;
                if (_MaxDistance > 0.01)
                {
                    distFade = 1.0 - smoothstep(max(0.0, _MaxDistance - _FadeRange), _MaxDistance, minDepth);
                    if (distFade <= 0.001)
                        return half4(0.0, 0.0, 0.0, 0.0);
                }

                // Depth edge (silhouette)
                float dDiff0 = eye1 - eye0;
                float dDiff1 = eye3 - eye2;
                float depthGrad = sqrt(dDiff0 * dDiff0 + dDiff1 * dDiff1) / max(minDepth, 0.1);

                bool isSilhouetteSky = (sky0 || sky1 || sky2 || sky3);
                float depthThresh = _DepthThreshold * (isSilhouetteSky ? 0.5 : 1.0);

                float edgeNormal = 0.0;
                #if defined(_USE_INNER_CREASE)
                    if (!isSilhouetteSky)
                    {
                        float3 centerNormal = SampleSceneNormals(uv);
                        float3 worldPos = ComputeWorldSpacePosition(uv, raw0, UNITY_MATRIX_I_VP);
                        float3 viewDirWS = GetWorldSpaceNormalizeViewDir(worldPos);
                        float ndotv = saturate(abs(dot(centerNormal, viewDirWS)));
                        depthThresh = _DepthThreshold * (1.0 + (1.0 - ndotv) * _DepthNormalMod);
                    }

                    float3 n0 = SampleSceneNormals(uv0);
                    float3 n1 = SampleSceneNormals(uv1);
                    float3 n2 = SampleSceneNormals(uv2);
                    float3 n3 = SampleSceneNormals(uv3);
                    float3 nDiff0 = n1 - n0;
                    float3 nDiff1 = n3 - n2;
                    float normalGrad = sqrt(dot(nDiff0, nDiff0) + dot(nDiff1, nDiff1));
                    edgeNormal = smoothstep(_NormalThreshold, _NormalThreshold + _EdgeSmoothness, normalGrad);
                #endif

                float edgeDepth = smoothstep(depthThresh, depthThresh + _EdgeSmoothness, depthGrad);

                // Combine outer silhouette (full brightness) + inner crease (softer)
                float edge = max(edgeDepth, edgeNormal * _CreaseIntensity);
                float alpha = saturate(edge * _Opacity * _OutlineColor.a * distFade);

                if (alpha <= 0.001)
                    return half4(0.0, 0.0, 0.0, 0.0);

                // HDR neon color (feeds naturally into URP Bloom when rendered before PostProcessing)
                half3 finalColor = _OutlineColor.rgb * (half)_GlowIntensity;
                return half4(finalColor, (half)alpha);
            }
            ENDHLSL
        }
    }
}
