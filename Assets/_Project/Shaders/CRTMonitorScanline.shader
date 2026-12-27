Shader "DeadSignal/CRTMonitorScanline"
{
    Properties
    {
        _MainTex ("Feed RenderTexture", 2D) = "black" {}
        _Tint ("Phosphor Tint", Color) = (0.52, 1.0, 0.72, 1.0)
        _Brightness ("Brightness", Range(0.5, 4.0)) = 2.0
        _ScanlineDensity ("Scanline Density", Range(80, 400)) = 180.0
        _ScanlineStrength ("Scanline Strength", Range(0, 1)) = 0.28
        _StaticAmount ("Static Interference", Range(0, 1)) = 0.14
        _VignetteStrength ("CRT Edge Vignette", Range(0, 2)) = 0.95
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100
        Pass
        {
            Name "CRTUnlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Tint;
                half _Brightness;
                half _ScanlineDensity;
                half _ScanlineStrength;
                half _StaticAmount;
                half _VignetteStrength;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            float hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Slight barrel warp for CRT glass feel
                float2 c = i.uv * 2.0 - 1.0;
                float r2 = dot(c, c);
                float2 uv = (c * (1.0 + 0.08 * r2)) * 0.5 + 0.5;
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                    return half4(0.01, 0.02, 0.015, 1.0);

                // Subtle horizontal tear when static spikes
                float tear = (hash12(float2(floor(uv.y * 40.0), floor(_Time.y * 20.0))) - 0.5) * _StaticAmount * 0.06;
                float3 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(saturate(uv.x + tear), uv.y)).rgb;
                float lum = dot(col, float3(0.299, 0.587, 0.114));
                float3 phosphor = pow(max(lum, 0.0001), 0.78) * _Tint.rgb * _Brightness;

                // Scanlines + slow rolling sync bar
                float scan = 1.0 - _ScanlineStrength * (0.5 + 0.5 * sin(uv.y * _ScanlineDensity * 6.28318));
                float roll = 1.0 + 0.24 * exp(-pow((frac(uv.y + _Time.y * 0.18) - 0.5) * 14.0, 2.0));

                // Micro-static noise
                float noise = (hash12(uv * 240.0 + _Time.y * 43.0) - 0.5) * 2.0 * _StaticAmount;

                // Vignette edge curvature darkening
                float vig = saturate(1.0 - r2 * 0.42 * _VignetteStrength);

                float3 finalCol = max(0.0, phosphor * scan * roll + noise * _Tint.rgb * 0.55) * vig;
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }
}
