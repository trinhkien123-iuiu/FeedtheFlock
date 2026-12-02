// Bờ cỏ kiểu Block Jam 3D (dựng lại theo thông số material M_walls): mặt trên loang theo ảnh cỏ (chiếu theo
// mặt phẳng thế giới), mép sáng, thành bờ chuyển đậm dần xuống đáy.
Shader "WTF/Grass Bank"
{
    Properties
    {
        _TopLight ("Mặt cỏ - mảng sáng", Color) = (0.62, 0.84, 0.17, 1)
        _TopDark ("Mặt cỏ - mảng đậm", Color) = (0.47, 0.72, 0.13, 1)
        [NoScaleOffset] _OverlayTex ("Ảnh loang cỏ (xám)", 2D) = "gray" {}
        _Tiling ("Lặp ảnh loang (mỗi đơn vị)", Float) = 0.3
        _OverlayRange ("Khoảng xám dùng (min, max)", Vector) = (0.40, 0.58, 0, 0)
        _LipColor ("Mép bờ", Color) = (0.70, 0.90, 0.22, 1)
        _SideTop ("Thành bờ - trên", Color) = (0.38, 0.65, 0.12, 1)
        _SideBottom ("Thành bờ - đáy", Color) = (0.12, 0.40, 0.08, 1)
        _Height ("Chiều cao bờ", Float) = 0.6
        _Shade ("Độ đậm bóng đổ", Range(0, 1)) = 0.28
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
                float4 _TopLight, _TopDark, _LipColor, _SideTop, _SideBottom, _OverlayRange;
                float _Tiling, _Height, _Shade;
            CBUFFER_END
            TEXTURE2D(_OverlayTex); SAMPLER(sampler_OverlayTex);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float g = SAMPLE_TEXTURE2D(_OverlayTex, sampler_OverlayTex, i.positionWS.xz * _Tiling).r;
                // lớp thứ hai to hơn, lệch pha để mảng cỏ không lặp thành lưới
                float g2 = SAMPLE_TEXTURE2D(_OverlayTex, sampler_OverlayTex, i.positionWS.zx * _Tiling * 0.47 + 0.31).r;
                float t = saturate((lerp(g, g2, 0.35) - _OverlayRange.x) / max(0.001, _OverlayRange.y - _OverlayRange.x));
                float3 top = lerp(_TopDark.rgb, _TopLight.rgb, t);
                float3 side = lerp(_SideBottom.rgb, _SideTop.rgb, saturate(i.positionWS.y / _Height));
                float3 col = lerp(side, _LipColor.rgb, smoothstep(0.15, 0.6, n.y));
                col = lerp(col, top, smoothstep(0.8, 0.99, n.y));

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float facing = saturate(dot(n, light.direction) * 0.5 + 0.5);
                float lit = lerp(0.82, 1.03, facing) * lerp(1.0 - _Shade, 1.0, light.shadowAttenuation);
                return half4(col * lit, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
