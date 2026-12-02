// Chất liệu "đồ chơi mềm" cho bàn lá: khuếch tán mềm (bóng ngả lạnh), viền sáng nhẹ, vệt bóng mờ.
Shader "WTF/Soft Toy"
{
    Properties
    {
        _BaseColor ("Màu", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _BaseMap ("Ảnh (để trống = trắng)", 2D) = "white" {}
        _ShadowTint ("Nhân màu phần khuất sáng", Color) = (0.52, 0.62, 0.72, 1)
        _Wrap ("Ánh sáng ôm vòng", Range(0, 1)) = 0.55
        _RimColor ("Viền sáng", Color) = (0.55, 0.85, 0.75, 1)
        _RimStrength ("Độ mạnh viền", Range(0, 1)) = 0.16
        _SpecStrength ("Độ bóng", Range(0, 1)) = 0.14
        _SpecPower ("Độ gọn vệt bóng", Range(4, 128)) = 22
        _Exposure ("Độ sáng", Range(0.5, 1.6)) = 1.05
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _ShadowTint, _RimColor;
                float _Wrap, _RimStrength, _SpecStrength, _SpecPower, _Exposure;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float d = saturate((dot(n, light.direction) + _Wrap) / (1.0 + _Wrap));
                d *= lerp(0.6, 1.0, light.shadowAttenuation);
                float3 col = albedo * lerp(_ShadowTint.rgb, float3(1, 1, 1), smoothstep(0.05, 0.95, d)) * _Exposure;
                // sáng trời từ trên xuống cho khối tròn rõ hơn
                col *= lerp(0.86, 1.08, saturate(n.y * 0.5 + 0.5));
                float rim = pow(1.0 - saturate(dot(n, view)), 3.0);
                col += _RimColor.rgb * rim * _RimStrength;
                float3 h = normalize(light.direction + view);
                col += pow(saturate(dot(n, h)), _SpecPower) * _SpecStrength * light.shadowAttenuation;
                return half4(col, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
