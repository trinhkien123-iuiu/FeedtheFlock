// Lá sen nổi: sáng mềm như đồ chơi; _Sink 0..1 làm lá ngả dần sang màu nước và trong dần khi chìm.
Shader "WTF/Lily Pad"
{
    Properties
    {
        _BaseColor ("Màu", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _BaseMap ("Ảnh lá", 2D) = "white" {}
        _ShadowTint ("Nhân màu phần khuất sáng", Color) = (0.55, 0.68, 0.7, 1)
        _RimColor ("Màu viền lá", Color) = (0.72, 0.95, 0.45, 1)
        _WaterColor ("Màu nước khi chìm", Color) = (0.03, 0.55, 0.78, 1)
        _Sink ("Độ chìm", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _ShadowTint, _RimColor, _WaterColor;
                float _Sink;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; float4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                albedo = lerp(albedo, _RimColor.rgb, i.color.r); // vertex color đỏ = phần mép lá
                Light light = GetMainLight();
                float d = saturate(dot(n, light.direction) * 0.5 + 0.55);
                float3 col = albedo * lerp(_ShadowTint.rgb, float3(1, 1, 1), smoothstep(0.1, 0.95, d)) * 1.04;
                col = lerp(col, _WaterColor.rgb, saturate(_Sink * 1.15));
                return half4(col, 1.0 - smoothstep(0.45, 1.0, _Sink));
            }
            ENDHLSL
        }
    }
}
