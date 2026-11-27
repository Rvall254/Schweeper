Shader "Schweeper/UIVideoTransparentKey"
{
    Properties
    {
        [PerRendererData] _MainTex ("Video Texture", 2D) = "black" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Cutoff ("Black Key Cutoff", Range(0.0, 0.25)) = 0.018
        _Smoothness ("Edge Smoothness", Range(0.001, 0.2)) = 0.035
        _Zoom ("Icon Zoom", Range(1.0, 3.5)) = 2.0
        _Offset ("Icon UV Offset", Vector) = (0, 0, 0, 0)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "UIVideoTransparentKey"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Cutoff;
            float _Smoothness;
            float _Zoom;
            float4 _Offset;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Zoom di pusat agar icon radio mengisi kotak dengan proporsional
                float2 uv = (i.texcoord - 0.5) / max(0.01, _Zoom) + 0.5 + _Offset.xy;
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                    return fixed4(0, 0, 0, 0);

                fixed4 tex = tex2D(_MainTex, uv);
                // Pakai max(R,G,B) agar warna gelap pada body radio (speaker/knob) tetap solid
                float maxChannel = max(tex.r, max(tex.g, tex.b));
                float keyAlpha = smoothstep(_Cutoff, _Cutoff + _Smoothness, maxChannel);

                fixed4 col = tex * i.color;
                col.a *= keyAlpha;
                return col;
            }
            ENDCG
        }
    }
}
