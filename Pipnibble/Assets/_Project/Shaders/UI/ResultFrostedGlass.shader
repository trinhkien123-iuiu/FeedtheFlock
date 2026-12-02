Shader "Pipnibble/UI/Result Frosted Glass"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            float4 _Color;

            struct Attributes
            {
                float4 position : POSITION;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 screen : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.screen = ComputeScreenPos(output.position);
                output.color = input.color * _Color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.screen.xy / input.screen.w;
                float2 radius = 0.019 * float2(_ScaledScreenParams.y / _ScaledScreenParams.x, 1.0);
                half3 blur = SampleSceneColor(uv) * 4.0;
                blur += (SampleSceneColor(uv + float2(radius.x, 0)) +
                         SampleSceneColor(uv - float2(radius.x, 0)) +
                         SampleSceneColor(uv + float2(0, radius.y)) +
                         SampleSceneColor(uv - float2(0, radius.y))) * 2.0;
                blur += SampleSceneColor(uv + radius) + SampleSceneColor(uv - radius) +
                        SampleSceneColor(uv + float2(-radius.x, radius.y)) +
                        SampleSceneColor(uv + float2(radius.x, -radius.y));
                blur += SampleSceneColor(uv + float2(2.0 * radius.x, 0)) +
                        SampleSceneColor(uv - float2(2.0 * radius.x, 0)) +
                        SampleSceneColor(uv + float2(0, 2.0 * radius.y)) +
                        SampleSceneColor(uv - float2(0, 2.0 * radius.y));
                blur *= 0.05;

                float2 center = (uv - float2(0.5, 0.56)) * float2(1.55, 1.38);
                half glow = 1.0 - smoothstep(0.12, 0.93, length(center));
                half3 frost = lerp(blur, input.color.rgb, 0.74);
                frost *= lerp(0.34, 0.73, glow);
                frost += input.color.rgb * glow * 0.18;
                return half4(frost, input.color.a);
            }
            ENDHLSL
        }
    }
}
