Shader "Custom/WorldReconstruction"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Base Map", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0, 1)) = 0.25
        _ReconstructionProgress ("Progress", Range(0, 1)) = 1
        _ReconstructionRadius ("Wave Radius", Float) = 0
        _ReconstructionFrontWidth ("Wave Front Width", Float) = 4
        [HDR]_ReconstructionGridColor ("Grid Color", Color) = (0.0, 1.0, 0.55, 1)
        [HDR]_ReconstructionGlowColor ("Glow Color", Color) = (0.2, 0.9, 1.0, 1)
        _ReconstructionGridScale ("Grid Scale", Float) = 7
        _ReconstructionNoiseStrength ("Noise Strength", Range(0, 1)) = 0.35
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
            Name "WorldReconstruction"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Smoothness;
                half _ReconstructionProgress;
                half _ReconstructionRadius;
                half _ReconstructionFrontWidth;
                half4 _ReconstructionGridColor;
                half4 _ReconstructionGlowColor;
                half _ReconstructionGridScale;
                half _ReconstructionNoiseStrength;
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
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionHCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.uv = input.uv;
                return output;
            }

            half Hash(float3 p)
            {
                return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }

            half GridLine(float2 coordinates, float scale)
            {
                float2 grid = abs(frac(coordinates * scale) - 0.5);
                float gridLine = 1.0 - smoothstep(0.0, 0.045, min(grid.x, grid.y));
                return saturate(gridLine);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float progress = saturate(min(_ReconstructionProgress, _WorldReconstructionProgress));
                float radius = max(_ReconstructionRadius, _WorldReconstructionRadius);
                float frontWidth = max(max(_ReconstructionFrontWidth, _WorldReconstructionFrontWidth), 0.001);
                float gridScale = max(max(_ReconstructionGridScale, _WorldReconstructionGridScale), 0.001);
                float noiseStrength = max(_ReconstructionNoiseStrength, _WorldReconstructionNoiseStrength);
                half4 gridColor = max(_ReconstructionGridColor, _WorldReconstructionGridColor);
                half4 glowColor = max(_ReconstructionGlowColor, _WorldReconstructionGlowColor);

                float distanceFromCenter = distance(input.positionWS, _ReconstructionCenter.xyz);
                float revealedByWave = 1.0 - smoothstep(radius - frontWidth, radius + frontWidth, distanceFromCenter);
                float finalReveal = smoothstep(0.96, 1.0, progress);
                float reveal = saturate(max(revealedByWave, finalReveal));
                float front = 1.0 - smoothstep(0.0, frontWidth, abs(distanceFromCenter - radius));

                half3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                half lightAmount = saturate(dot(normalWS, mainLight.direction)) * 0.7h + 0.3h;

                half4 textureColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half gridA = GridLine(input.positionWS.xz, gridScale);
                half gridB = GridLine(input.positionWS.xy + input.positionWS.zy * 0.21, gridScale * 0.7);
                half digitalNoise = step(0.72, Hash(floor(input.positionWS * gridScale + _Time.y * 7.0)));
                half hologram = saturate(max(gridA, gridB) + digitalNoise * noiseStrength);

                half3 unformedColor = textureColor.rgb * 0.08h + gridColor.rgb * (0.25h + hologram * 1.15h);
                half3 formedColor = textureColor.rgb * lightAmount;
                half3 waveGlow = glowColor.rgb * front * (1.6h + (1.0h - reveal) * 0.7h);
                half3 color = lerp(unformedColor, formedColor, reveal) + waveGlow;

                return half4(color, textureColor.a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
