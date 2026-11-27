// Nhúm cỏ lấy từ Block Jam 3D: ngọn sáng hơn nền, mờ dần xuống gốc để hoà vào bãi cỏ.
// Vertex color của mesh gốc là mặt nạ xám: gốc = 1 (trong suốt), ngọn = 0 (đậm màu nhất).
Shader "WTF/Grass Tuft"
{
    Properties
    {
        _TipColor ("Màu ngọn", Color) = (0.72, 0.91, 0.25, 1)
        _Opacity ("Độ rõ", Range(0, 1)) = 0.95
        _Fade ("Mờ dần (nhỏ = rõ xuống tận gốc)", Range(0.2, 3)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TipColor;
                float _Opacity, _Fade;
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
                float a = pow(saturate(1.0 - i.color.r), _Fade) * _Opacity;
                return half4(_TipColor.rgb, a * _TipColor.a);
            }
            ENDHLSL
        }
    }
}
