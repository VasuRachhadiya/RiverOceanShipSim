Shader "ShipSim/Water/WakeFoamRibbon"
{
    Properties
    {
        _FoamTex ("Foam Pattern (RGBA)", 2D) = "white" {}
        _FoamColor ("Foam Color", Color) = (0.94, 0.98, 1.0, 0.90)
        _ScrollSpeed ("Foam Boil Scroll Speed", Float) = 0.85
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-90"
        }

        Pass
        {
            Name "WakeForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            // Strict Anti-Flicker rule: polygon depth bias prevents Z-fighting with underlying Gerstner waves.
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_FoamTex);
            SAMPLER(sampler_FoamTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _FoamTex_ST;
                half4 _FoamColor;
                float _ScrollSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR; // a = intensity * lifetime fade
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                half fogFactor : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _FoamTex);
                OUT.color = IN.color;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 scrollUv1 = IN.uv + float2(0.0, _Time.y * _ScrollSpeed * 0.45);
                float2 scrollUv2 = IN.uv * float2(1.4, 1.8) - float2(_Time.y * 0.08, _Time.y * _ScrollSpeed * 0.28);

                half f1 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, scrollUv1).a;
                half f2 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, scrollUv2).a;
                half edgeSoft = saturate(sin(IN.uv.x * 3.14159265));
                half foamMask = saturate((f1 * 0.65h + f2 * 0.55h) * edgeSoft);

                half alpha = foamMask * IN.color.a * _FoamColor.a;
                half3 color = MixFog(_FoamColor.rgb * IN.color.rgb, IN.fogFactor);
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
