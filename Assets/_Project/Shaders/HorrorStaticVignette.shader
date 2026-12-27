Shader "DeadSignal/HorrorStaticVignette"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Tint ("Edge Tint", Color) = (0.55, 0.08, 0.08, 1.0)
        _StaticIntensity ("Static Intensity", Range(0.0, 1.0)) = 0.0
        _VignettePower ("Vignette Tightness", Range(1.0, 5.0)) = 2.4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Tint;
                float _StaticIntensity;
                float _VignettePower;
            CBUFFER_END

            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = IN.uv - 0.5;
                float dist = length(centered) * 1.45;
                // Keep central 70% crystal clear; subtle analog static creeps only on outer edges
                float vig = smoothstep(0.55, 0.98, dist);
                vig = pow(vig, max(1.0, _VignettePower * 0.65));

                float rowNoise = hash(float2(floor(IN.uv.y * 210.0), floor(_Time.y * 24.0)));
                float jitter = (rowNoise - 0.5) * 0.03 * _StaticIntensity;
                float grain = hash(floor((IN.uv + float2(jitter, _Time.y * 0.13)) * float2(320.0, 180.0)));
                float scan = step(0.62, frac(IN.uv.y * 120.0 + _Time.y * 4.0));

                half3 staticCol = half3(grain, grain, grain) * 0.45 + _Tint.rgb * 0.72;
                half3 col = lerp(_Tint.rgb, staticCol, saturate(_StaticIntensity * 0.65));
                half alpha = saturate(vig * _StaticIntensity * (0.55 + scan * 0.12) * IN.color.a);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
