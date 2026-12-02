// Hoa và bụi cỏ lấy từ Block Jam 3D: không dùng đèn, màu nằm trong vertex color.
// _MaskMode = 1: vertex color xám làm mặt nạ chuyển giữa hai màu (bụi cỏ).
Shader "WTF/Vertex Tint Unlit"
{
    Properties
    {
        _ColorA ("Màu A / nhân màu", Color) = (1, 1, 1, 1)
        _ColorB ("Màu B (khi dùng mặt nạ)", Color) = (1, 1, 1, 1)
        [Toggle] _MaskMode ("Vertex color là mặt nạ", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorA, _ColorB;
                float _MaskMode;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 tinted = i.color.rgb * _ColorA.rgb;
                float3 masked = lerp(_ColorA.rgb, _ColorB.rgb, i.color.r);
                return half4(lerp(tinted, masked, _MaskMode), 1);
            }
            ENDHLSL
        }
    }
}
