Shader "Pipnibble/UI/Result Frog Banner"
{
    Properties
    {
        [PerRendererData] _MainTex ("Banner texture", 2D) = "white" {}
        _SourceHue ("Original frog hue", Float) = 0.57
        _HueShift ("Frog hue adjustment", Float) = 0
        _Brightness ("Frog brightness", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _SourceHue, _HueShift, _Brightness;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(appdata_full input)
            {
                Varyings output;
                output.pos = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                output.color = input.color;
                return output;
            }

            float3 ToHsv(float3 color)
            {
                const float4 offsets = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(color.bg, offsets.wz), float4(color.gb, offsets.xy), step(color.b, color.g));
                float4 q = lerp(float4(p.xyw, color.r), float4(color.r, p.yzx), step(p.x, color.r));
                float d = q.x - min(q.w, q.y);
                return float3(abs(q.z + (q.w - q.y) / (6.0 * d + 1e-5)), d / (q.x + 1e-5), q.x);
            }

            float3 ToRgb(float3 hsv)
            {
                float3 ramp = abs(frac(hsv.xxx + float3(1, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0);
                return hsv.z * lerp(1.0, saturate(ramp - 1.0), hsv.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 art = tex2D(_MainTex, input.uv);
                float3 rgb = art.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = LinearToGammaSpace(rgb);
                #endif

                float3 hsv = ToHsv(rgb);
                float hueDistance = abs(frac(hsv.x - _SourceHue + 0.5) - 0.5);
                float skin = (1 - smoothstep(0.065, 0.095, hueDistance)) * smoothstep(0.22, 0.48, hsv.y);

                // Restrict recoloring to the head and paws, above the title.
                float2 uv = input.uv;
                float head = (1 - smoothstep(0.195, 0.22, abs(uv.x - 0.5))) * smoothstep(0.49, 0.55, uv.y);
                float2 paw = float2(abs(uv.x - 0.5) - 0.137, uv.y - 0.51);
                float paws = 1 - smoothstep(0.88, 1.09, length(paw / float2(0.076, 0.087)));
                float mask = skin * max(head, paws);

                hsv.x = frac(hsv.x + _HueShift);
                hsv.z *= _Brightness;
                float3 recolored = ToRgb(hsv);
                #ifndef UNITY_COLORSPACE_GAMMA
                recolored = GammaToLinearSpace(recolored);
                #endif
                return half4(lerp(art.rgb, recolored, mask), art.a) * input.color;
            }
            ENDCG
        }
    }
}
