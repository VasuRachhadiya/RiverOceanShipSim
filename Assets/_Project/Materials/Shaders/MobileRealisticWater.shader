Shader "ShipSim/Water/MobileRealisticWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.08, 0.58, 0.62, 0.86)
        _DeepColor ("Deep Color", Color) = (0.02, 0.12, 0.28, 0.96)
        _FoamColor ("Foam Color", Color) = (0.92, 0.96, 0.99, 0.95)
        _DepthAbsorption ("Depth Absorption (m)", Float) = 6.5
        _ShoreFoamWidth ("Shoreline Foam Width (m)", Float) = 1.1
        _FresnelPower ("Fresnel Power", Range(1.0, 6.0)) = 3.2
        _NormalMap ("Micro Ripple Normal Map", 2D) = "bump" {}
        _NormalScale ("Normal Strength", Range(0.0, 1.5)) = 0.55
        _NormalTiling ("Normal Tiling", Float) = 0.08
        _RippleScroll ("Ripple Scroll (XY, ZW)", Vector) = (0.035, 0.022, -0.028, 0.019)
        _FlowDirection ("River Flow Dir (XZ)", Vector) = (0.0, 0.0, 0.0, 0.0)
        _SpecularPower ("Sun Specular Power", Range(16, 512)) = 180
        _SpecularIntensity ("Sun Specular Intensity", Range(0, 3)) = 1.1
        _SkyTint ("Horizon Sky Reflection Tint", Color) = (0.58, 0.78, 0.96, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-100"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _SHIPSIM_USE_DEPTH_TEX

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #if defined(_SHIPSIM_USE_DEPTH_TEX)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #endif

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _SkyTint;
                float _DepthAbsorption;
                float _ShoreFoamWidth;
                float _FresnelPower;
                float _NormalScale;
                float _NormalTiling;
                float4 _RippleScroll;
                float4 _FlowDirection;
                float _SpecularPower;
                float _SpecularIntensity;
            CBUFFER_END

            // Globals updated once per frame by OceanWaveSolver.PushShaderGlobals
            float _ShipSimWaterTime;
            int _WaveCount;
            float _SeaStateMultiplier;
            float _BaseWaterLevelY;
            float4 _WaveDirAmp[8];   // xy = dir, z = effective amp, w = steepness
            float4 _WaveParams[8];   // x = k, y = omega, z = wavelength, w = spare

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR; // r = normalized coastal depth (0 shore -> 1 deep), g = shoreline foam mask
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                half2 shoreData : TEXCOORD3;
                half crestFoam : TEXCOORD4;
                half fogFactor : TEXCOORD5;
            };

            void EvaluateGerstner(
                float2 xz,
                float t,
                out float3 offset,
                out float3 normal,
                out float crestFoam)
            {
                offset = float3(0.0, 0.0, 0.0);
                float3 tangent = float3(1.0, 0.0, 0.0);
                float3 binormal = float3(0.0, 0.0, 1.0);
                crestFoam = 0.0;

                int count = clamp(_WaveCount, 0, 8);
                for (int i = 0; i < count; i++)
                {
                    float4 da = _WaveDirAmp[i];
                    float4 pr = _WaveParams[i];
                    float2 dir = da.xy;
                    float amp = da.z;
                    float steepness = da.w;
                    float k = pr.x;
                    float omega = pr.y;

                    float q = (k * amp > 0.0001) ? min(steepness, 0.9 / max(1.0, (float)count)) / (k * amp) : 0.0;
                    float phase = k * dot(dir, xz) - omega * t;
                    float sinP = sin(phase);
                    float cosP = cos(phase);

                    float qa = q * amp;
                    float wa = k * amp;

                    offset.x += qa * dir.x * cosP;
                    offset.z += qa * dir.y * cosP;
                    offset.y += amp * sinP;

                    crestFoam = max(crestFoam, saturate((sinP - 0.55) / 0.45) * saturate(amp * 1.6));

                    tangent += float3(-q * dir.x * dir.x * wa * sinP, dir.x * wa * cosP, -q * dir.x * dir.y * wa * sinP);
                    binormal += float3(-q * dir.x * dir.y * wa * sinP, dir.y * wa * cosP, -q * dir.y * dir.y * wa * sinP);
                }

                normal = normalize(cross(binormal, tangent));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 baseWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 waveOffset;
                float3 waveNormal;
                float crest;

                // Attenuate ocean displacement smoothly right at shoreline (vertex color r -> 0)
                float shoreScale = saturate(IN.color.r * 3.0);
                EvaluateGerstner(baseWS.xz, _ShipSimWaterTime, waveOffset, waveNormal, crest);

                float3 displacedWS = baseWS + float3(waveOffset.x * shoreScale, waveOffset.y * shoreScale, waveOffset.z * shoreScale);
                OUT.positionWS = displacedWS;
                OUT.positionCS = TransformWorldToHClip(displacedWS);
                OUT.normalWS = normalize(lerp(float3(0, 1, 0), waveNormal, shoreScale));
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                OUT.shoreData = half2(IN.color.r, IN.color.g);
                OUT.crestFoam = (half)(crest * shoreScale);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _ShipSimWaterTime;
                float2 flowOffset = _FlowDirection.xy * (t * 0.25);

                // Dual rotated micro-ripple normals prevent repetitive grid scrolling
                float2 uv1 = IN.positionWS.xz * _NormalTiling + (_RippleScroll.xy * t) + flowOffset;
                float2 uv2 = IN.positionWS.xz * (_NormalTiling * 1.47) + (_RippleScroll.zw * t) + flowOffset * 0.7;

                half3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv1), _NormalScale);
                half3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv2), _NormalScale * 0.85);
                half3 microTS = normalize(half3(n1.xy + n2.xy, 1.0));
                float3 N = normalize(float3(IN.normalWS.x + microTS.x, IN.normalWS.y, IN.normalWS.z + microTS.y));

                float3 V = normalize(GetCameraPositionWS() - IN.positionWS);
                float ndotv = saturate(dot(N, V));
                half fresnel = pow(1.0 - ndotv, _FresnelPower);

                // Depth gradient: zero extra resolve pass on Low/Medium tiers; optional DepthTex on High/Ultra.
                float waterDepth = max(0.05, IN.shoreData.x * _DepthAbsorption * 2.0);
                #if defined(_SHIPSIM_USE_DEPTH_TEX)
                    float2 screenUV = IN.screenPos.xy / max(0.0001, IN.screenPos.w);
                    float sceneRawDepth = SampleSceneDepth(screenUV);
                    float sceneLinearDepth = LinearEyeDepth(sceneRawDepth, _ZBufferParams);
                    float surfaceLinearDepth = LinearEyeDepth(IN.positionCS.z, _ZBufferParams);
                    waterDepth = max(0.0, sceneLinearDepth - surfaceLinearDepth);
                #endif

                half depthT = saturate(waterDepth / max(0.1, _DepthAbsorption));
                half3 waterAlbedo = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);

                // Breaking shoreline foam + wave crest foam
                half shoreWave = 0.5 + 0.5 * sin(waterDepth * 6.5 - t * 2.8);
                half shoreFoam = saturate(1.0 - waterDepth / max(0.1, _ShoreFoamWidth)) * lerp(0.55h, 1.0h, shoreWave);
                shoreFoam = max(shoreFoam, IN.shoreData.y);
                half totalFoam = saturate(shoreFoam + IN.crestFoam * 0.72h);

                // Crisp sun specular + sky Fresnel reflection
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), _SpecularPower) * _SpecularIntensity;
                half ndotl = saturate(dot(N, L) * 0.55 + 0.45);

                half3 reflColor = _SkyTint.rgb * (0.45h + 0.55h * fresnel);
                half3 color = lerp(waterAlbedo * mainLight.color * ndotl, reflColor, fresnel * 0.68h);
                color += mainLight.color * spec;
                color = lerp(color, _FoamColor.rgb * mainLight.color * ndotl, totalFoam);

                half alpha = lerp(_ShallowColor.a, _DeepColor.a, depthT);
                alpha = max(alpha, totalFoam * 0.92h);

                color = MixFog(color, IN.fogFactor);
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
