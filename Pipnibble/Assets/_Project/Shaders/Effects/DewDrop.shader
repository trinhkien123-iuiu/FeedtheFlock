// Giọt sương trong: giữa trong veo thấy lá phía dưới, viền sẫm, một đốm sáng gắt phía trên và vệt hội tụ phía dưới.
Shader "WTF/Dew Drop"
{
    Properties
    {
        _Body ("Màu giữa giọt (alpha = độ đục)", Color) = (0.72, 0.95, 1, 0.22)
        _Edge ("Màu viền (alpha = độ đục)", Color) = (0.05, 0.42, 0.50, 0.9)
        _Caustic ("Vệt sáng hội tụ", Color) = (0.86, 1, 0.92, 0.8)
        _RimPower ("Viền hẹp dần", Range(0.5, 5)) = 1.6
        _SpotSize ("Cỡ đốm sáng", Range(0.005, 0.2)) = 0.06
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Body;
                float4 _Edge;
                float4 _Caustic;
                float _RimPower;
                float _SpotSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalVS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.normalVS = TransformWorldToViewDir(normalWS);
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalVS);
                float rim = pow(saturate(1.0 - n.z), _RimPower);
                float4 color = lerp(_Body, _Edge, saturate(rim * 1.6));
                // ánh sáng xuyên qua giọt tụ lại ở phía đối diện đốm sáng
                float caustic = smoothstep(0.55, 0.98, dot(n, normalize(float3(0.35, -0.65, 0.68))));
                color = lerp(color, float4(_Caustic.rgb, 1), caustic * _Caustic.a);
                float spot = smoothstep(1.0 - _SpotSize, 1.0 - _SpotSize * 0.45, dot(n, normalize(float3(-0.42, 0.55, 0.72))));
                color = lerp(color, float4(1, 1, 1, 1), spot);
                return color;
            }
            ENDHLSL
        }
    }
}
