Shader "DeadSignal/ContainmentGlass"
{
    Properties
    {
        _BaseColor ("Glass Tint", Color) = (0.08, 0.30, 0.34, 0.24)
        _RimColor ("Fresnel Rim Color", Color) = (0.28, 0.88, 0.96, 0.78)
        _RimPower ("Fresnel Power", Range(1.0, 6.0)) = 2.8
        _ScanSpeed ("Scanline Speed", Range(0.0, 2.0)) = 0.45
        _DirtyAmount ("Condensation Grain", Range(0.0, 0.4)) = 0.16
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ContainmentGlassForward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                float _RimPower;
                float _ScanSpeed;
                float _DirtyAmount;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vp = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = vp.positionCS;
                OUT.worldPos = vp.positionWS;
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.worldNormal);
                float3 V = normalize(GetWorldSpaceViewDir(IN.worldPos));
                float fresnel = pow(1.0 - saturate(abs(dot(N, V))), _RimPower);

                float scan = 0.85 + 0.15 * sin(IN.uv.y * 140.0 + _Time.y * _ScanSpeed * 6.0);
                float band = smoothstep(0.08, 0.0, abs(frac(IN.uv.y - _Time.y * _ScanSpeed * 0.12) - 0.5));
                float streaks = hash21(floor(float2(IN.uv.x * 48.0, IN.uv.y * 10.0))) * _DirtyAmount;
                float vertFade = smoothstep(0.0, 0.14, IN.uv.y) * smoothstep(1.0, 0.86, IN.uv.y);

                half3 col = lerp(_BaseColor.rgb, _RimColor.rgb, saturate(fresnel * 1.15 + band * 0.45)) * scan;
                half alpha = saturate((_BaseColor.a + fresnel * _RimColor.a + band * 0.22 + streaks * (1.0 - vertFade * 0.6)));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
