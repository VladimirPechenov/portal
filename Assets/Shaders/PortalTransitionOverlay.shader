Shader "Custom/PortalTransitionOverlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _MainColor ("Main Color", Color) = (0.02, 0.1, 0.18, 1)
        _PulseColor ("Pulse Color", Color) = (0.0, 0.85, 1.0, 1)
        _Progress ("Progress", Range(0, 1)) = 0
        _Flash ("Flash", Range(0, 1)) = 0
        _Swirl ("Swirl", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _MainColor;
            fixed4 _PulseColor;
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Progress;
            float _Flash;
            float _Swirl;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert(appdata input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float2 centeredUv = input.uv * 2.0 - 1.0;
                float radius = length(centeredUv);
                float angle = atan2(centeredUv.y, centeredUv.x);
                float swirlBands = sin(angle * 8.0 + radius * 18.0 - _Swirl * 8.0);

                float vignette = smoothstep(0.15 + _Progress * 0.25, 1.05 - _Progress * 0.55, radius);
                float innerCollapse = 1.0 - smoothstep(0.04, 0.45, radius + _Progress * 0.15);
                float ring = smoothstep(0.08, 0.0, abs(radius - (0.92 - _Progress * 0.62)));
                float energy = saturate(ring + (swirlBands * 0.5 + 0.5) * _Progress * 0.4 + _Flash * innerCollapse);

                fixed3 color = lerp(_MainColor.rgb, _PulseColor.rgb, energy);
                float alpha = saturate(vignette * 0.9 + energy * 0.45 + _Progress * 0.2);
                fixed4 spriteColor = tex2D(_MainTex, input.uv);
                return fixed4(color, alpha) * input.color * spriteColor;
            }
            ENDCG
        }
    }
}
