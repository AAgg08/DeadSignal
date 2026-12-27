Shader "DeadSignal/WetFloorRipples"
{
    Properties
    {
        _Tint ("Wet Sheen Tint", Color) = (0.04, 0.06, 0.075, 0.42)
        _RippleColor ("Ripple Highlight", Color) = (0.34, 0.56, 0.62, 0.55)
        _RippleSpeed ("Drip Speed", Range(0.2, 3.0)) = 1.15
        _RippleDensity ("Ring Density", Range(2.0, 12.0)) = 6.5
        _EdgeFade ("Puddle Edge Softness", Range(0.1, 0.5)) = 0.34
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half4 _RippleColor;
                float _RippleSpeed;
                float _RippleDensity;
                float _EdgeFade;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            float ring(float2 uv, float2 center, float phase)
            {
                float d = length(uv - center);
                float t = frac(_Time.y * _RippleSpeed * 0.42 + phase);
                float radius = t * 0.42;
                float wave = sin((d - radius) * _RippleDensity * 6.28318);
                float band = smoothstep(0.028, 0.0, abs(d - radius));
                return saturate(wave * 0.5 + 0.5) * band * (1.0 - t) * 0.65;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float2 c = IN.uv - 0.5;
                float edge = 1.0 - smoothstep(0.5 - _EdgeFade, 0.49, length(c));
                float w = ring(IN.uv, float2(0.42, 0.46), 0.0);
                w += ring(IN.uv, float2(0.60, 0.54), 0.37);
                w += ring(IN.uv, float2(0.48, 0.32), 0.71);
                w = saturate(w * 1.45);
                half3 col = lerp(_Tint.rgb, _RippleColor.rgb, w);
                half alpha = saturate((_Tint.a + w * _RippleColor.a) * edge);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
