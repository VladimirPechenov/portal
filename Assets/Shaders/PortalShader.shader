Shader "Custom/PortalEnergyURP"
{
    Properties
    {
        [HDR]_MainColor ("Main Color", Color) = (0.0, 0.75, 1.0, 1.0)
        [HDR]_SecondaryColor ("Secondary Color", Color) = (1.0, 0.25, 0.9, 1.0)
        _EmissionIntensity ("Emission Intensity", Range(0, 10)) = 3.0
        _DistortionStrength ("Distortion Strength", Range(0, 2)) = 0.55
        _Speed ("Speed", Range(0, 8)) = 1.6
        _PulseStrength ("Pulse Strength", Range(0, 2)) = 0.35
        _Opacity ("Opacity", Range(0, 1)) = 0.85
        _EdgeSoftness ("Edge Softness", Range(0.01, 1)) = 0.32
        _ActivationProgress ("Activation Progress", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "PortalEnergy"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _MainColor;
                half4 _SecondaryColor;
                half _EmissionIntensity;
                half _DistortionStrength;
                half _Speed;
                half _PulseStrength;
                half _Opacity;
                half _EdgeSoftness;
                half _ActivationProgress;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            half Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                half a = Hash(i);
                half b = Hash(i + float2(1.0, 0.0));
                half c = Hash(i + float2(0.0, 1.0));
                half d = Hash(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 centeredUv = input.uv * 2.0 - 1.0;
                float radius = length(centeredUv);
                float angle = atan2(centeredUv.y, centeredUv.x);
                half activation = saturate(_ActivationProgress);
                float time = _Time.y * (_Speed + activation * 3.0);

                float swirl = angle + radius * 7.0 - time * 1.8;
                float2 warpedUv = centeredUv;
                warpedUv += float2(cos(swirl), sin(swirl)) * _DistortionStrength * (0.12 + activation * 0.08) * (1.0 - saturate(radius));

                float ringA = sin(swirl * 4.0 + time * 3.0);
                float ringB = sin((warpedUv.x - warpedUv.y) * 12.0 - time * 2.4);
                half energyNoise = Noise(warpedUv * 4.5 + time * 0.25);
                half energy = saturate((ringA + ringB) * 0.25 + energyNoise);

                half edge = 1.0 - smoothstep(1.0 - _EdgeSoftness, 1.0, radius);
                half core = 1.0 - smoothstep(0.0, 0.92, radius);
                half activationWave = activation * smoothstep(activation - 0.25, activation + 0.1, 1.0 - radius);
                half activationFlash = pow(activation, 3.0) * (1.0 - smoothstep(0.2, 1.0, radius));
                half pulse = 1.0 + sin(_Time.y * (_Speed * 2.2 + 0.5) + radius * 8.0) * _PulseStrength * (0.25 + activation * 0.75);

                half3 color = lerp(_MainColor.rgb, _SecondaryColor.rgb, energy);
                half brightness = (0.35 + energy * 0.95 + core * 0.35 + activationFlash * 1.8) * _EmissionIntensity * pulse;
                half alpha = saturate(edge * (0.28 + energy * 0.65 + activationWave * 0.55) * _Opacity);

                return half4(color * brightness, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
