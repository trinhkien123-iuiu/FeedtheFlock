Shader "WTF/Special Ground"
{
    Properties
    {
        _BaseColor ("Clay", Color) = (0.98, 0.81, 0.55, 1)
        _CellColor ("Recessed cell", Color) = (0.96, 0.78, 0.51, 1)
        _EdgeColor ("Bank edge", Color) = (0.90, 0.68, 0.39, 1)
        [HideInInspector] _BoardEdges ("Board edges", 2D) = "black" {}
        [HideInInspector] _GridX ("Grid X", Vector) = (1, 0, 0, 0)
        [HideInInspector] _GridY ("Grid Y", Vector) = (0, 0, 1, 0)
        [HideInInspector] _GridSize ("Grid size", Vector) = (1, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _CellColor, _EdgeColor;
                float4 _GridX, _GridY, _GridSize;
            CBUFFER_END
            TEXTURE2D(_BoardEdges);
            SAMPLER(sampler_BoardEdges);

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 grid : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                float4 world = float4(output.positionWS, 1);
                output.grid = float2(dot(world, _GridX), dot(world, _GridY));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 cell = floor(input.grid);
                float2 uv = frac(input.grid);
                float inGrid = step(0, cell.x) * step(0, cell.y)
                             * (1 - step(_GridSize.x, cell.x)) * (1 - step(_GridSize.y, cell.y));
                half4 banks = SAMPLE_TEXTURE2D(_BoardEdges, sampler_BoardEdges, (cell + 0.5) * _GridSize.zw);
                float4 edgeDistances = float4(uv.x, 1 - uv.x, uv.y, 1 - uv.y);
                half4 bevel = (1 - smoothstep(0.01, 0.07, edgeDistances)) * banks;
                half edge = max(max(bevel.r, bevel.g), max(bevel.b, bevel.a)) * inGrid;

                float2 corner = max(abs(uv - 0.5) - 0.35, 0);
                float inset = 1 - smoothstep(0.062, 0.104, length(corner));
                half3 clay = lerp(_BaseColor.rgb, _CellColor.rgb, inset * inGrid * (1 - edge) * 0.4);
                half3 color = lerp(clay, _EdgeColor.rgb, edge * 0.28);

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                color *= lerp(0.97, 1.0, light.shadowAttenuation);
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
