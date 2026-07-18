Shader "Custom/PortalStylizedEnvironment"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Base Map", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0, 1)) = 0.25
        _Metallic ("Metallic", Range(0, 1)) = 0
        [HDR]_EmissionColor ("Emission Color", Color) = (0, 0, 0, 0)
        _EmissionMap ("Emission Map", 2D) = "white" {}
        _ReconstructionInfluence ("Reconstruction Influence", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "StylizedForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Smoothness;
                half _Metallic;
                half4 _EmissionColor;
                half _ReconstructionInfluence;
                float4 _BaseMap_ST;
            CBUFFER_END

            float4 _ReconstructionCenter;
            float _WorldReconstructionProgress;
            float _WorldReconstructionRadius;
            float _WorldReconstructionFrontWidth;
            half4 _WorldReconstructionGridColor;
            half4 _WorldReconstructionGlowColor;
            float _WorldReconstructionGridScale;
            float _WorldReconstructionNoiseStrength;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                half fogFactor : TEXCOORD4;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionHCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.shadowCoord = GetShadowCoord(positionInputs);
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            half Hash(float3 p)
            {
                return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }

            half GridLine(float2 coordinates, float scale)
            {
                float2 grid = abs(frac(coordinates * scale) - 0.5);
                return saturate(1.0 - smoothstep(0.0, 0.045, min(grid.x, grid.y)));
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);
                half4 sampled = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;

                half3 lighting = SampleSH(normalWS) * 0.80h + 0.13h;
                Light mainLight = GetMainLight(input.shadowCoord);
                half mainNdotL = saturate(dot(normalWS, mainLight.direction));
                lighting += mainLight.color * mainNdotL * mainLight.distanceAttenuation * mainLight.shadowAttenuation;

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionHCS);
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    half ndotl = saturate(dot(normalWS, light.direction));
                    lighting += light.color * ndotl * light.distanceAttenuation * light.shadowAttenuation;
                LIGHT_LOOP_END
                #endif

                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;
                half3 litColor = sampled.rgb * lighting + emission;

                float frontWidth = max(_WorldReconstructionFrontWidth, 0.001);
                float radius = max(_WorldReconstructionRadius, 0.0);
                float distanceFromCenter = distance(input.positionWS, _ReconstructionCenter.xyz);
                float revealedByWave = 1.0 - smoothstep(radius - frontWidth, radius + frontWidth, distanceFromCenter);
                float finalReveal = smoothstep(0.96, 1.0, saturate(_WorldReconstructionProgress));
                float reveal = saturate(max(revealedByWave, finalReveal));
                float front = 1.0 - smoothstep(0.0, frontWidth, abs(distanceFromCenter - radius));

                float gridScale = max(_WorldReconstructionGridScale, 0.001);
                half gridA = GridLine(input.positionWS.xz, gridScale);
                half gridB = GridLine(input.positionWS.xy + input.positionWS.zy * 0.21, gridScale * 0.7);
                half digitalNoise = step(0.74, Hash(floor(input.positionWS * gridScale + _Time.y * 6.0)));
                half hologram = saturate(max(gridA, gridB) + digitalNoise * _WorldReconstructionNoiseStrength);

                half3 gridColor = max(_WorldReconstructionGridColor.rgb, half3(0.0h, 0.55h, 0.35h));
                half3 glowColor = max(_WorldReconstructionGlowColor.rgb, half3(0.15h, 0.7h, 1.0h));
                half3 unformedColor = sampled.rgb * 0.06h + gridColor * (0.22h + hologram * 1.05h);
                half influencedReveal = lerp(1.0h, (half)reveal, saturate(_ReconstructionInfluence));
                half3 color = lerp(unformedColor, litColor, influencedReveal);
                color += glowColor * front * 1.35h * _ReconstructionInfluence;
                color = MixFog(color, input.fogFactor);

                return half4(color, sampled.a);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }

    FallBack Off
}
