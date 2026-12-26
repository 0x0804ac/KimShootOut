Shader "ShootOut/Goal Net"
{
    Properties
    {
        _Color ("Net tint and opacity", Color) = (0.92, 0.96, 1, 0.17)
        _CellSize ("Net spacing (m)", Range(0.05, 0.3)) = 0.12
        _PanelAlpha ("Panel opacity", Range(0, 1)) = 0.025
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _CellSize;
                half _PanelAlpha;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 cells : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);

                // The goal is made of four scaled boxes. Keep squares in metres on each face.
                float3 size = float3(length(UNITY_MATRIX_M._m00_m10_m20),
                                     length(UNITY_MATRIX_M._m01_m11_m21),
                                     length(UNITY_MATRIX_M._m02_m12_m22));
                float3 p = positionOS * size / _CellSize;
                output.cells = abs(normalOS.x) > 0.5 ? p.zy : (abs(normalOS.y) > 0.5 ? p.xz : p.xy);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 pixel = max(fwidth(input.cells), 0.0001);
                float2 distanceToLine = abs(frac(input.cells + 0.5) - 0.5) / pixel;
                half strand = saturate(1.25 - min(distanceToLine.x, distanceToLine.y));
                return half4(_Color.rgb, lerp(_PanelAlpha, _Color.a, strand));
            }
            ENDHLSL
        }
    }
}
