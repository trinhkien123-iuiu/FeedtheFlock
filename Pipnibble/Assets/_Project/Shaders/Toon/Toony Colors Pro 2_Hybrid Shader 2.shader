// Tự động dịch từ GLSL của bản build gốc bằng Tools/ShaderRipper/glsl_to_unity.py – KHÔNG sửa tay.
Shader "Toony Colors Pro 2/Hybrid Shader 2"
{
    Properties
    {
        [Enum(Front, 2, Back, 1, Both, 0)] _Cull ("Render Face", Float) = 2.0
        [ToggleUI] _ZWrite ("Depth Write", Float) = 1.0
        [Toggle(_ALPHATEST_ON)] _UseAlphaTest ("Alpha Clipping", Float) = 0.0
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        _BaseColor ("Color", Color) = (1,1,1,1)
        _BaseMap ("Albedo", 2D) = "white" { }
        _HColor ("Highlight Color", Color) = (1,1,1,1)
        _SColor ("Shadow Color", Color) = (0.2,0.2,0.2,1)
        [Toggle(TCP2_SHADOW_LIGHT_COLOR)] _ShadowColorLightAtten ("Main Light affects Shadow Color", Float) = 1.0
        [Toggle(TCP2_SHADOW_TEXTURE)] _UseShadowTexture ("Enable Shadow Albedo Texture", Float) = 0.0
        _ShadowBaseMap ("Shadow Albedo", 2D) = "gray" { }
        _RampType ("Ramp Type", Float) = 0.0
        _Ramp ("Ramp Texture (RGB)", 2D) = "gray" { }
        _RampScale ("Scale", Float) = 1.0
        _RampOffset ("Offset", Float) = 0.0
        [PowerSlider(0.415)] _RampThreshold ("Threshold", Range(0.01, 1)) = 0.75
        _RampSmoothing ("Smoothing", Range(0, 1)) = 0.10000000149011612
        [IntRange] _RampBands ("Bands Count", Range(1, 20)) = 4.0
        _RampBandsSmoothing ("Bands Smoothing", Range(0, 1)) = 0.10000000149011612
        [Toggle(_NORMALMAP)] _UseNormalMap ("Normal Mapping", Float) = 0.0
        _BumpMap ("Normal Map", 2D) = "bump" { }
        _BumpScale ("Scale", Range(-1, 1)) = 1.0
        [Toggle(TCP2_SPECULAR)] _UseSpecular ("Specular", Float) = 0.0
        _SpecularType ("Type", Float) = 0.0
        _SpecularColor ("Color", Color) = (0.75,0.75,0.75,1)
        [PowerSlider(5.0)] _SpecularToonSize ("Size", Range(0.001, 1)) = 0.25
        _SpecularToonSmoothness ("Smoothing", Range(0, 1)) = 0.05000000074505806
        _SpecularRoughness ("Roughness", Range(0, 1)) = 0.5
        [Enum(Disabled,0,Albedo Alpha,1,Custom R,2,Custom G,3,Custom B,4,Custom A,5)] _SpecularMapType ("Specular Map#Specular Map (A)", Float) = 0.0
        _SpecGlossMap ("Specular Texture", 2D) = "white" { }
        [Toggle(_EMISSION)] _UseEmission ("Emission", Float) = 0.0
        [Enum(No Texture,5,R,0,G,1,B,2,A,3,RGB,4)] _EmissionChannel ("Texture Channel", Float) = 4.0
        _EmissionMap ("Texture#Texture (A)", 2D) = "white" { }
        _EmissionColor ("Color", Color) = (1,1,0,1)
        [Toggle(TCP2_RIM_LIGHTING)] _UseRim ("Rim Lighting", Float) = 0.0
        _RimColor ("Color", Color) = (0.8,0.8,0.8,0.5)
        _RimMin ("Min", Range(0, 2)) = 0.5
        _RimMax ("Max", Range(0, 2)) = 1.0
        [Toggle(TCP2_RIM_LIGHTING_LIGHTMASK)] _UseRimLightMask ("Light-based Mask", Float) = 1.0
        [Toggle(TCP2_MATCAP)] _UseMatCap ("MatCap", Float) = 0.0
        [Enum(Additive,0,Replace,1)] _MatCapType ("MatCap Blending", Float) = 0.0
        _MatCapTex ("Texture", 2D) = "black" { }
        _MatCapColor ("Color", Color) = (1,1,1,1)
        [Toggle(TCP2_MATCAP_MASK)] _UseMatCapMask ("Enable Mask", Float) = 0.0
        _MatCapMask ("Mask Texture#Mask Texture (A)", 2D) = "black" { }
        [Enum(R,0,G,1,B,2,A,3)] _MatCapMaskChannel ("Texture Channel", Float) = 0.0
        _IndirectIntensity ("Strength", Range(0, 1)) = 1.0
        [ToggleUI] _SingleIndirectColor ("Single Indirect Color", Float) = 0.0
        [Toggle(TCP2_REFLECTIONS)] _UseReflections ("Indirect Specular (Environment Reflections)", Float) = 0.0
        _ReflectionColor ("Color", Color) = (1,1,1,1)
        _ReflectionSmoothness ("Smoothness", Range(0, 1)) = 0.5
        _ReflectionMapType ("Reflection Map", Float) = 0.0
        _ReflectionTex ("Reflection Texture#Reflection Texture (A)", 2D) = "white" { }
        [Toggle(TCP2_REFLECTIONS_FRESNEL)] _UseFresnelReflections ("Fresnel Reflections", Float) = 1.0
        _FresnelMin ("Fresnel Min", Range(0, 2)) = 0.0
        _FresnelMax ("Fresnel Max", Range(0, 2)) = 1.5
        [Toggle(TCP2_OCCLUSION)] _UseOcclusion ("Occlusion", Float) = 0.0
        _OcclusionStrength ("Strength", Range(0, 1)) = 1.0
        _OcclusionMap ("Texture#Texture (A)", 2D) = "white" { }
        [Enum(Albedo Alpha,0,Custom R,1,Custom G,2,Custom B,3,Custom A,4)] _OcclusionChannel ("Texture Channel", Float) = 0.0
        [ToggleUI] _UseOutline ("Outline", Float) = 0.0
        _OutlineColor ("Color", Color) = (0,0,0,1)
        _OutlineTextureType ("Texture", Float) = 0.0
        _OutlineTextureLOD ("Texture LOD", Range(0, 8)) = 5.0
        _OutlineWidth ("Width", Range(0, 10)) = 1.0
        _OutlinePixelSizeType ("Pixel Size", Float) = 0.0
        _OutlineMinWidth ("Minimum Width (Pixels)", Float) = 1.0
        _OutlineMaxWidth ("Maximum Width (Pixels)", Float) = 1.0
        _NormalsSource ("Outline Normals Source", Float) = 0.0
        _NormalsUVType ("UV Data Type", Float) = 0.0
        _OutlineLightingTypeURP ("Lighting", Float) = 0.0
        _OutlineLightingType ("Lighting", Float) = 0.0
        _DirectIntensityOutline ("Direct Strength", Range(0, 1)) = 1.0
        _IndirectIntensityOutline ("Indirect Strength", Range(0, 1)) = 0.0
        [ToggleOff(_RECEIVE_SHADOWS_OFF)] _ReceiveShadowsOff ("Receive Shadows", Float) = 1.0
        _RenderingMode ("rendering mode", Float) = 0.0
        _SrcBlend ("blending source", Float) = 1.0
        _DstBlend ("blending destination", Float) = 0.0
        _UseMobileMode ("Mobile mode", Float) = 0.0
    }
    SubShader
    {
        Tags { "IgnoreProjector"="true" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Main"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite [_ZWrite]
            ZTest LEqual
            Blend [_SrcBlend] [_DstBlend]
        
            CGPROGRAM
            #pragma vertex vert_entry
            #pragma fragment frag_entry
            #pragma target 3.0
            #pragma shader_feature_local __ TCP2_REFLECTIONS
            #pragma shader_feature_local __ TCP2_REFLECTIONS_FRESNEL
            #pragma shader_feature_local __ TCP2_RIM_LIGHTING
            #pragma shader_feature_local __ TCP2_RIM_LIGHTING_LIGHTMASK
            #pragma shader_feature_local __ TCP2_SHADOW_LIGHT_COLOR
            #pragma shader_feature_local __ TCP2_SPECULAR
            #pragma shader_feature_local __ TCP2_SPECULAR_STYLIZED
            #pragma shader_feature_local __ _ALPHAPREMULTIPLY_ON
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            float4 Xhlslcc_UnusedX_BumpMap_ST;
            float Xhlslcc_UnusedX_BumpScale;
            float Xhlslcc_UnusedX_Cutoff;
            float Xhlslcc_UnusedX_DirectIntensityOutline;
            float Xhlslcc_UnusedX_EmissionChannel;
            float4 Xhlslcc_UnusedX_EmissionColor;
            float4 Xhlslcc_UnusedX_EmissionMap_ST;
            float Xhlslcc_UnusedX_FresnelMax;
            float Xhlslcc_UnusedX_FresnelMin;
            float Xhlslcc_UnusedX_IndirectIntensityOutline;
            float4 Xhlslcc_UnusedX_MatCapColor;
            float Xhlslcc_UnusedX_MatCapMaskChannel;
            float Xhlslcc_UnusedX_MatCapType;
            float Xhlslcc_UnusedX_OcclusionChannel;
            float Xhlslcc_UnusedX_OcclusionStrength;
            float4 Xhlslcc_UnusedX_OutlineColor;
            float Xhlslcc_UnusedX_OutlineMaxWidth;
            float Xhlslcc_UnusedX_OutlineMinWidth;
            float Xhlslcc_UnusedX_OutlineTextureLOD;
            float Xhlslcc_UnusedX_OutlineWidth;
            float Xhlslcc_UnusedX_RampBands;
            float Xhlslcc_UnusedX_RampBandsSmoothing;
            float Xhlslcc_UnusedX_RampOffset;
            float Xhlslcc_UnusedX_RampScale;
            float4 Xhlslcc_UnusedX_ReflectionColor;
            float Xhlslcc_UnusedX_ReflectionMapType;
            float Xhlslcc_UnusedX_ReflectionSmoothness;
            float4 Xhlslcc_UnusedX_RimColor;
            float Xhlslcc_UnusedX_RimMax;
            float Xhlslcc_UnusedX_RimMin;
            float4 Xhlslcc_UnusedX_SpecularColor;
            float Xhlslcc_UnusedX_SpecularMapType;
            float Xhlslcc_UnusedX_SpecularRoughness;
            float Xhlslcc_UnusedX_SpecularToonSize;
            float Xhlslcc_UnusedX_SpecularToonSmoothness;
            float4 Xhlslcc_UnusedXhlslcc_mtx4x4unity_MatrixPreviousM[4];
            float4 Xhlslcc_UnusedXhlslcc_mtx4x4unity_MatrixPreviousMI[4];
            float4 Xhlslcc_UnusedXunity_DynamicLightmapST;
            float4 Xhlslcc_UnusedXunity_LODFade;
            float4 Xhlslcc_UnusedXunity_LightIndices[2];
            float4 Xhlslcc_UnusedXunity_LightmapST;
            float4 Xhlslcc_UnusedXunity_MotionVectorsParams;
            float4 Xhlslcc_UnusedXunity_ProbesOcclusion;
            float4 Xhlslcc_UnusedXunity_RendererBounds_Max;
            float4 Xhlslcc_UnusedXunity_RendererBounds_Min;
            float4 Xhlslcc_UnusedXunity_SpecCube0_BoxMax;
            float4 Xhlslcc_UnusedXunity_SpecCube0_BoxMin;
            float4 Xhlslcc_UnusedXunity_SpecCube0_HDR;
            float4 Xhlslcc_UnusedXunity_SpecCube0_ProbePosition;
            float4 Xhlslcc_UnusedXunity_SpecCube0_Rotation;
            float4 Xhlslcc_UnusedXunity_SpecCube1_BoxMax;
            float4 Xhlslcc_UnusedXunity_SpecCube1_BoxMin;
            float4 Xhlslcc_UnusedXunity_SpecCube1_HDR;
            float4 Xhlslcc_UnusedXunity_SpecCube1_ProbePosition;
            float4 Xhlslcc_UnusedXunity_SpecCube1_Rotation;
            float4 Xhlslcc_UnusedXunity_SpriteColor;
            float4 Xhlslcc_UnusedXunity_SpriteProps;
            float4 Xhlslcc_UnusedXunity_WorldTransformParams;
            float4 _BaseColor;
            sampler2D _BaseMap;
            float4 _BaseMap_ST;
            float _FresnelMax;
            float _FresnelMin;
            float4 _HColor;
            float _IndirectIntensity;
            float4 _MainLightColor;
            uint _MainLightLayerMask;
            float4 _MainLightPosition;
            float4 _MainLightShadowParams;
            UNITY_DECLARE_SHADOWMAP(_MainLightShadowmapTexture);
            float4x4 _MainLightWorldToShadow[5];
            float _RampSmoothing;
            float _RampThreshold;
            float4 _ReflectionColor;
            float _ReflectionMapType;
            float _ReflectionSmoothness;
            sampler2D _ReflectionTex;
            float4 _RimColor;
            float _RimMax;
            float _RimMin;
            float4 _SColor;
            float _SingleIndirectColor;
            sampler2D _SpecGlossMap;
            float4 _SpecularColor;
            float _SpecularMapType;
            float _SpecularToonSize;
            float _SpecularToonSmoothness;
            float4 unity_LightData;
        
            #if defined(TCP2_REFLECTIONS) && defined(TCP2_REFLECTIONS_FRESNEL) && defined(TCP2_RIM_LIGHTING) && defined(TCP2_RIM_LIGHTING_LIGHTMASK) && defined(TCP2_SHADOW_LIGHT_COLOR) && defined(TCP2_SPECULAR) && defined(TCP2_SPECULAR_STYLIZED) && defined(_ALPHAPREMULTIPLY_ON)
                #define VTAG v0
        #define VTAG_ID 0
            #elif defined(TCP2_REFLECTIONS_FRESNEL) && defined(TCP2_RIM_LIGHTING) && defined(TCP2_RIM_LIGHTING_LIGHTMASK) && defined(TCP2_SHADOW_LIGHT_COLOR) && defined(TCP2_SPECULAR) && defined(TCP2_SPECULAR_STYLIZED) && !defined(TCP2_REFLECTIONS) && !defined(_ALPHAPREMULTIPLY_ON)
                #define VTAG v1
        #define VTAG_ID 1
            #elif defined(TCP2_REFLECTIONS_FRESNEL) && defined(TCP2_RIM_LIGHTING) && defined(TCP2_SHADOW_LIGHT_COLOR) && defined(TCP2_SPECULAR) && defined(TCP2_SPECULAR_STYLIZED) && !defined(TCP2_REFLECTIONS) && !defined(TCP2_RIM_LIGHTING_LIGHTMASK) && !defined(_ALPHAPREMULTIPLY_ON)
                #define VTAG v2
        #define VTAG_ID 2
            #elif defined(TCP2_REFLECTIONS_FRESNEL) && defined(TCP2_RIM_LIGHTING_LIGHTMASK) && defined(TCP2_SHADOW_LIGHT_COLOR) && defined(TCP2_SPECULAR) && defined(TCP2_SPECULAR_STYLIZED) && !defined(TCP2_REFLECTIONS) && !defined(TCP2_RIM_LIGHTING) && !defined(_ALPHAPREMULTIPLY_ON)
                #define VTAG v3
        #define VTAG_ID 3
            #elif defined(TCP2_REFLECTIONS_FRESNEL) && defined(TCP2_RIM_LIGHTING_LIGHTMASK) && defined(TCP2_SHADOW_LIGHT_COLOR) && defined(TCP2_SPECULAR_STYLIZED) && !defined(TCP2_REFLECTIONS) && !defined(TCP2_RIM_LIGHTING) && !defined(TCP2_SPECULAR) && !defined(_ALPHAPREMULTIPLY_ON)
                #define VTAG v4
        #define VTAG_ID 4
            #elif defined(TCP2_REFLECTIONS_FRESNEL) && defined(TCP2_SHADOW_LIGHT_COLOR) && defined(TCP2_SPECULAR) && defined(TCP2_SPECULAR_STYLIZED) && !defined(TCP2_REFLECTIONS) && !defined(TCP2_RIM_LIGHTING) && !defined(TCP2_RIM_LIGHTING_LIGHTMASK) && !defined(_ALPHAPREMULTIPLY_ON)
                #define VTAG v3
        #define VTAG_ID 3
            #elif defined(TCP2_REFLECTIONS_FRESNEL) && defined(TCP2_RIM_LIGHTING_LIGHTMASK) && defined(TCP2_SHADOW_LIGHT_COLOR) && defined(_ALPHAPREMULTIPLY_ON) && !defined(TCP2_REFLECTIONS) && !defined(TCP2_RIM_LIGHTING) && !defined(TCP2_SPECULAR) && !defined(TCP2_SPECULAR_STYLIZED)
                #define VTAG v5
        #define VTAG_ID 5
            #elif defined(TCP2_REFLECTIONS_FRESNEL) && defined(TCP2_RIM_LIGHTING_LIGHTMASK) && defined(TCP2_SHADOW_LIGHT_COLOR) && !defined(TCP2_REFLECTIONS) && !defined(TCP2_RIM_LIGHTING) && !defined(TCP2_SPECULAR) && !defined(TCP2_SPECULAR_STYLIZED) && !defined(_ALPHAPREMULTIPLY_ON)
                #define VTAG v4
        #define VTAG_ID 4
            #else
                #define VTAG v6
        #define VTAG_ID 6
            #endif
            // ---- v0: s0p0_UniversalForward_Vertex_GLES3_72.glsl  |  keyword material: TCP2_REFLECTIONS TCP2_REFLECTIONS_FRESNEL TCP2_RIM_LIGHTING TCP2_RIM_LIGHTING_LIGHTMASK TCP2_SHADOW_LIGHT_COLOR TCP2_SPECULAR TCP2_SPECULAR_STYLIZED _ALPHAPREMULTIPLY_ON
            #if VTAG_ID == 0
            struct appdata_v0 {
        float4 in_POSITION0 : POSITION;
        float3 in_NORMAL0 : NORMAL;
        float4 in_TEXCOORD0 : TEXCOORD0;
    };
    struct v2f_v0 {
        float4 pos : SV_POSITION;
        float3 vs_NORMAL0 : TEXCOORD0;
        float4 vs_TEXCOORD0 : TEXCOORD1;
        float4 vs_TEXCOORD1 : TEXCOORD2;
        float4 vs_TEXCOORD5 : TEXCOORD3;
    };
    v2f_v0 vert_v0(appdata_v0 v) {
        v2f_v0 o = (v2f_v0)0;
        float4 u_xlat0;
        float4 u_xlat1;
        float u_xlat6;
    
        u_xlat0.xyz = v.in_POSITION0.yyy * transpose(unity_ObjectToWorld)[1].xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[0].xyz * v.in_POSITION0.xxx + u_xlat0.xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[2].xyz * v.in_POSITION0.zzz + u_xlat0.xyz;
        u_xlat0.xyz = u_xlat0.xyz + transpose(unity_ObjectToWorld)[3].xyz;
        u_xlat1 = u_xlat0.yyyy * transpose(unity_MatrixVP)[1];
        u_xlat1 = transpose(unity_MatrixVP)[0] * u_xlat0.xxxx + u_xlat1;
        u_xlat1 = transpose(unity_MatrixVP)[2] * u_xlat0.zzzz + u_xlat1;
        o.pos = u_xlat1 + transpose(unity_MatrixVP)[3];
        u_xlat1.x = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[0].xyz);
        u_xlat1.y = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[1].xyz);
        u_xlat1.z = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[2].xyz);
        u_xlat6 = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat6 = max(u_xlat6, 1.17549435e-38);
        u_xlat6 = rsqrt(u_xlat6);
        o.vs_NORMAL0.xyz = ((float3)(u_xlat6)) * u_xlat1.xyz;
        o.vs_TEXCOORD0.xyz = u_xlat0.xyz;
        o.vs_TEXCOORD0.w = 0.0;
        o.vs_TEXCOORD1.xy = v.in_TEXCOORD0.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
        o.vs_TEXCOORD1.zw = v.in_TEXCOORD0.xy;
        u_xlat1.xyz = u_xlat0.yyy * transpose(_MainLightWorldToShadow[0])[1].xyz;
        u_xlat0.xyw = transpose(_MainLightWorldToShadow[0])[0].xyz * u_xlat0.xxx + u_xlat1.xyz;
        u_xlat0.xyz = transpose(_MainLightWorldToShadow[0])[2].xyz * u_xlat0.zzz + u_xlat0.xyw;
        o.vs_TEXCOORD5.xyz = u_xlat0.xyz + transpose(_MainLightWorldToShadow[0])[3].xyz;
        o.vs_TEXCOORD5.w = 0.0;
        return o;
    
        return o;
    }
    float4 frag_v0(v2f_v0 i, float vface : VFACE) : SV_Target {
        float4 SV_Target0 = 0;
        float3 u_xlat0;
        float4 u_xlat16_0;
        float3 u_xlat1;
        float u_xlat2;
        float3 u_xlat16_2;
        float u_xlat16_3;
        float3 u_xlat4;
        float4 u_xlat16_4;
        bool2 u_xlatb4;
        float3 u_xlat16_5;
        float4 u_xlat16_6;
        float3 u_xlat16_7;
        float3 u_xlat16_8;
        float4 u_xlat9;
        float4 u_xlat16_9;
        float4 u_xlat10;
        float3 u_xlat16_11;
        float3 u_xlat16_12;
        float3 u_xlat16_15;
        float3 u_xlat16_16;
        float u_xlat17;
        float u_xlat16_17;
        bool u_xlatb17;
        float3 u_xlat16_20;
        float u_xlat30;
        float u_xlat39;
        float u_xlat16_39;
        int u_xlati39;
        bool u_xlatb39;
        float u_xlat40;
        bool u_xlatb40;
        float u_xlat16_44;
        float u_xlat16_46;
    
        u_xlat0.x = dot(i.vs_NORMAL0.xyz, i.vs_NORMAL0.xyz);
        u_xlat0.x = rsqrt(u_xlat0.x);
        u_xlat0.xyz = u_xlat0.xxx * i.vs_NORMAL0.xyz;
        u_xlat39 = (((vface > 0) ? 0xffffffffu : ((uint)(0))) != ((uint)(0))) ? 1.0 : -1.0;
        u_xlat0.xyz = ((float3)(u_xlat39)) * u_xlat0.xyz;
        u_xlat1.xyz = (-i.vs_TEXCOORD0.xyz) + _WorldSpaceCameraPos.xyz;
        u_xlat16_2.x = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat39 = max(u_xlat16_2.x, 0.00100000005);
        u_xlat16_2.x = rsqrt(u_xlat39);
        u_xlat16_15.xyz = u_xlat1.xyz * u_xlat16_2.xxx;
        float3 txVec0 = float3(i.vs_TEXCOORD5.xy, i.vs_TEXCOORD5.z);
        u_xlat16_39 = UNITY_SAMPLE_SHADOW(_MainLightShadowmapTexture, txVec0);
        u_xlat16_3 = (-_MainLightShadowParams.x) + 1.0;
        u_xlat16_3 = u_xlat16_39 * _MainLightShadowParams.x + u_xlat16_3;
        u_xlatb39 = 0.0>=i.vs_TEXCOORD5.z;
        u_xlatb40 = i.vs_TEXCOORD5.z>=1.0;
        u_xlatb39 = u_xlatb39 || u_xlatb40;
        u_xlat16_3 = (u_xlatb39) ? 1.0 : u_xlat16_3;
        u_xlat4.xyz = i.vs_TEXCOORD0.xyz + (-_WorldSpaceCameraPos.xyz);
        u_xlat39 = dot(u_xlat4.xyz, u_xlat4.xyz);
        u_xlat39 = u_xlat39 * _MainLightShadowParams.z + _MainLightShadowParams.w;
        u_xlat39 = clamp(u_xlat39, 0.0, 1.0);
        u_xlat16_16.x = (-u_xlat16_3) + 1.0;
        u_xlat16_3 = u_xlat39 * u_xlat16_16.x + u_xlat16_3;
        u_xlati39 = ((int)(((uint)(_MainLightLayerMask & ((uint)(asuint(unity_RenderingLayer.x)))))));
        u_xlat16_16.xyz = (((int)(u_xlati39)) != 0) ? _MainLightPosition.xyz : float3(0.0, 1.0, 0.0);
        u_xlat16_5.xyz = (((int)(u_xlati39)) != 0) ? _MainLightColor.xyz : float3(0.0, 0.0, 0.0);
        u_xlat39 = u_xlat16_3 * unity_LightData.z;
        u_xlat16_4 = tex2D(_BaseMap, (i.vs_TEXCOORD1.xy).xy);
        u_xlat16_6 = u_xlat16_4 * _BaseColor;
        u_xlat40 = dot(u_xlat0.xyz, u_xlat16_16.xyz);
        u_xlat16_3 = u_xlat40 * 0.5 + 0.5;
        u_xlat16_44 = u_xlat40;
        u_xlat16_44 = clamp(u_xlat16_44, 0.0, 1.0);
        u_xlat16_7.x = (-_RampSmoothing) * 0.5 + _RampThreshold;
        u_xlat16_20.x = _RampSmoothing * 0.5 + _RampThreshold;
        u_xlat16_20.x = (-u_xlat16_7.x) + u_xlat16_20.x;
        u_xlat16_7.x = u_xlat16_3 + (-u_xlat16_7.x);
        u_xlat16_20.x = ((float)(1.0)) / u_xlat16_20.x;
        u_xlat16_7.x = u_xlat16_20.x * u_xlat16_7.x;
        u_xlat16_7.x = clamp(u_xlat16_7.x, 0.0, 1.0);
        u_xlat16_20.x = u_xlat16_7.x * -2.0 + 3.0;
        u_xlat16_7.x = u_xlat16_7.x * u_xlat16_7.x;
        u_xlat16_7.x = u_xlat16_7.x * u_xlat16_20.x;
        u_xlat16_7.x = u_xlat39 * u_xlat16_7.x;
        u_xlat16_20.xyz = u_xlat16_5.xyz * u_xlat16_7.xxx;
        u_xlat16_8.xyz = (-_SColor.xyz) + _HColor.xyz;
        u_xlat16_8.xyz = u_xlat16_7.xxx * u_xlat16_8.xyz + _SColor.xyz;
        u_xlat16_8.xyz = u_xlat16_5.xyz * u_xlat16_8.xyz;
        u_xlat16_8.xyz = u_xlat16_6.xyz * u_xlat16_8.xyz;
        u_xlatb4.xy = ((float4(0.0, 0.0, 0.0, 0.0)) < (float4(_IndirectIntensity, _SingleIndirectColor, _IndirectIntensity, _IndirectIntensity))).xy;
        u_xlat9 = (u_xlatb4.y) ? u_xlat16_15.xyzz : u_xlat0.xyzz;
        u_xlat10.xyz = u_xlat9.xyw;
        u_xlat10.w = 1.0;
        u_xlat16_11.x = dot(unity_SHAr, u_xlat10);
        u_xlat16_11.y = dot(unity_SHAg, u_xlat10);
        u_xlat16_11.z = dot(unity_SHAb, u_xlat10);
        u_xlat16_9 = u_xlat9.ywzx * u_xlat9;
        u_xlat16_12.x = dot(unity_SHBr, u_xlat16_9);
        u_xlat16_12.y = dot(unity_SHBg, u_xlat16_9);
        u_xlat16_12.z = dot(unity_SHBb, u_xlat16_9);
        u_xlat16_7.x = u_xlat10.y * u_xlat10.y;
        u_xlat16_7.x = u_xlat10.x * u_xlat10.x + (-u_xlat16_7.x);
        u_xlat16_12.xyz = unity_SHC.xyz * u_xlat16_7.xxx + u_xlat16_12.xyz;
        u_xlat16_11.xyz = u_xlat16_11.xyz + u_xlat16_12.xyz;
        u_xlat16_6.xyz = u_xlat16_6.xyz * u_xlat16_11.xyz;
        u_xlat16_6.xyz = u_xlat16_6.xyz * ((float3)(float3(_IndirectIntensity, _IndirectIntensity, _IndirectIntensity))) + u_xlat16_8.xyz;
        u_xlat16_6.xyz = (u_xlatb4.x) ? u_xlat16_6.xyz : u_xlat16_8.xyz;
        u_xlat4.x = dot(u_xlat16_15.xyz, u_xlat0.xyz);
        u_xlat4.x = max(u_xlat4.x, 0.0);
        u_xlat4.x = (-u_xlat4.x) + 1.0;
        u_xlat16_7.x = (-_RimMin) + _RimMax;
        u_xlat16_8.x = u_xlat4.x + (-_RimMin);
        u_xlat16_7.x = ((float)(1.0)) / u_xlat16_7.x;
        u_xlat16_7.x = u_xlat16_7.x * u_xlat16_8.x;
        u_xlat16_7.x = clamp(u_xlat16_7.x, 0.0, 1.0);
        u_xlat16_8.x = u_xlat16_7.x * -2.0 + 3.0;
        u_xlat16_7.x = u_xlat16_7.x * u_xlat16_7.x;
        u_xlat16_7.x = u_xlat16_7.x * u_xlat16_8.x;
        u_xlat16_7.xyz = u_xlat16_7.xxx * u_xlat16_20.xyz;
        u_xlatb17 = _SpecularMapType>=5.0;
        if(u_xlatb17){
            u_xlat16_17 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).w;
            u_xlat16_46 = u_xlat16_17;
        } else {
            u_xlatb17 = _SpecularMapType>=4.0;
            if(u_xlatb17){
                u_xlat16_17 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).z;
                u_xlat16_46 = u_xlat16_17;
            } else {
                u_xlatb17 = _SpecularMapType>=3.0;
                if(u_xlatb17){
                    u_xlat16_17 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).y;
                    u_xlat16_46 = u_xlat16_17;
                } else {
                    u_xlatb17 = _SpecularMapType>=2.0;
                    if(u_xlatb17){
                        u_xlat16_17 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).x;
                        u_xlat16_46 = u_xlat16_17;
                    } else {
                        u_xlatb17 = _SpecularMapType>=1.0;
                        u_xlat16_46 = (u_xlatb17) ? u_xlat16_4.w : 1.0;
                    }
                }
            }
        }
        u_xlat16_8.xyz = u_xlat1.xyz * u_xlat16_2.xxx + u_xlat16_16.xyz;
        u_xlat16_2.x = dot(u_xlat16_8.xyz, u_xlat16_8.xyz);
        u_xlat17 = max(u_xlat16_2.x, 0.00100000005);
        u_xlat16_2.x = rsqrt(u_xlat17);
        u_xlat16_8.xyz = u_xlat16_2.xxx * u_xlat16_8.xyz;
        u_xlat17 = dot(u_xlat0.xyz, u_xlat16_8.xyz);
        u_xlat17 = clamp(u_xlat17, 0.0, 1.0);
        u_xlat16_2.x = (-_SpecularToonSize) * u_xlat16_46 + 1.0;
        u_xlat16_46 = (-u_xlat16_2.x) + 1.0;
        u_xlat16_8.x = ((float)(1.0)) / u_xlat16_46;
        u_xlat16_2.x = u_xlat16_2.x / u_xlat16_46;
        u_xlat16_2.x = u_xlat17 * u_xlat16_8.x + (-u_xlat16_2.x);
        u_xlat17 = ((float)(1.0)) / _SpecularToonSmoothness;
        u_xlat17 = u_xlat16_2.x * u_xlat17;
        u_xlat17 = clamp(u_xlat17, 0.0, 1.0);
        u_xlat30 = u_xlat17 * -2.0 + 3.0;
        u_xlat17 = u_xlat17 * u_xlat17;
        u_xlat17 = u_xlat17 * u_xlat30;
        u_xlat16_2.x = u_xlat39 * u_xlat17;
        u_xlat16_2.x = u_xlat16_44 * u_xlat16_2.x;
        u_xlat16_5.xyz = u_xlat16_5.xyz * u_xlat16_2.xxx;
        u_xlat16_5.xyz = u_xlat16_5.xyz * _SpecularColor.xyz;
        u_xlat16_5.xyz = u_xlat16_7.xyz * _RimColor.xyz + u_xlat16_5.xyz;
        u_xlatb39 = 0.0<_ReflectionMapType;
        if(u_xlatb39){
            u_xlatb39 = 1.0>=_ReflectionMapType;
            if(u_xlatb39){
                u_xlat16_2.x = u_xlat16_4.w * _ReflectionSmoothness;
                u_xlat16_44 = 1.0;
            } else {
                u_xlatb39 = 2.0>=_ReflectionMapType;
                if(u_xlatb39){
                    u_xlat16_39 = tex2D(_ReflectionTex, (i.vs_TEXCOORD1.xy).xy).x;
                    u_xlat2 = u_xlat16_39 * _ReflectionSmoothness;
                    u_xlat16_2.x = u_xlat2;
                    u_xlat16_44 = 1.0;
                } else {
                    u_xlatb39 = 3.0>=_ReflectionMapType;
                    if(u_xlatb39){
                        u_xlat16_39 = tex2D(_ReflectionTex, (i.vs_TEXCOORD1.xy).xy).y;
                        u_xlat2 = u_xlat16_39 * _ReflectionSmoothness;
                        u_xlat16_2.x = u_xlat2;
                        u_xlat16_44 = 1.0;
                    } else {
                        u_xlatb39 = 4.0>=_ReflectionMapType;
                        if(u_xlatb39){
                            u_xlat16_39 = tex2D(_ReflectionTex, (i.vs_TEXCOORD1.xy).xy).z;
                            u_xlat2 = u_xlat16_39 * _ReflectionSmoothness;
                            u_xlat16_2.x = u_xlat2;
                            u_xlat16_44 = 1.0;
                        } else {
                            u_xlatb39 = 5.0>=_ReflectionMapType;
                            if(u_xlatb39){
                                u_xlat16_39 = tex2D(_ReflectionTex, (i.vs_TEXCOORD1.xy).xy).w;
                                u_xlat2 = u_xlat16_39 * _ReflectionSmoothness;
                                u_xlat16_2.x = u_xlat2;
                                u_xlat16_44 = 1.0;
                            } else {
                                u_xlatb39 = 6.0>=_ReflectionMapType;
                                if(u_xlatb39){
                                    u_xlat16_44 = u_xlat16_4.w;
                                } else {
                                    u_xlatb39 = 7.0>=_ReflectionMapType;
                                    if(u_xlatb39){
                                        u_xlat16_39 = tex2D(_ReflectionTex, (i.vs_TEXCOORD1.xy).xy).x;
                                        u_xlat16_44 = u_xlat16_39;
                                    } else {
                                        u_xlatb39 = 8.0>=_ReflectionMapType;
                                        if(u_xlatb39){
                                            u_xlat16_39 = tex2D(_ReflectionTex, (i.vs_TEXCOORD1.xy).xy).y;
                                            u_xlat16_44 = u_xlat16_39;
                                        } else {
                                            u_xlatb39 = 9.0>=_ReflectionMapType;
                                            if(u_xlatb39){
                                                u_xlat16_39 = tex2D(_ReflectionTex, (i.vs_TEXCOORD1.xy).xy).z;
                                                u_xlat16_44 = u_xlat16_39;
                                            } else {
                                                u_xlatb39 = 10.0>=_ReflectionMapType;
                                                if(u_xlatb39){
                                                    u_xlat16_39 = tex2D(_ReflectionTex, (i.vs_TEXCOORD1.xy).xy).w;
                                                    u_xlat16_44 = u_xlat16_39;
                                                } else {
                                                    u_xlat16_44 = 1.0;
                                                }
                                            }
                                        }
                                    }
                                }
                                u_xlat16_2.x = _ReflectionSmoothness;
                            }
                        }
                    }
                }
            }
        } else {
            u_xlat16_2.x = _ReflectionSmoothness;
            u_xlat16_44 = 1.0;
        }
        u_xlat16_2.x = (-u_xlat16_2.x) + 1.0;
        u_xlat39 = dot((-u_xlat16_15.xyz), u_xlat0.xyz);
        u_xlat39 = u_xlat39 + u_xlat39;
        u_xlat0.xyz = u_xlat0.xyz * (-((float3)(u_xlat39))) + (-u_xlat16_15.xyz);
        u_xlat16_15.x = (-u_xlat16_2.x) * 0.699999988 + 1.70000005;
        u_xlat16_15.x = u_xlat16_15.x * u_xlat16_2.x;
        u_xlat16_15.x = u_xlat16_15.x * 6.0;
        u_xlat16_0 = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, u_xlat0.xyz, u_xlat16_15.x);
        u_xlat16_15.x = u_xlat16_0.w + -1.0;
        u_xlat16_15.x = unity_SpecCube0_HDR.w * u_xlat16_15.x + 1.0;
        u_xlat16_15.x = max(u_xlat16_15.x, 0.0);
        u_xlat16_15.x = log2(u_xlat16_15.x);
        u_xlat16_15.x = u_xlat16_15.x * unity_SpecCube0_HDR.y;
        u_xlat16_15.x = exp2(u_xlat16_15.x);
        u_xlat16_15.x = u_xlat16_15.x * unity_SpecCube0_HDR.x;
        u_xlat16_15.xyz = u_xlat16_0.xyz * u_xlat16_15.xxx;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_2.x;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_2.x;
        u_xlat16_2.x = max(u_xlat16_2.x, 6.10351562e-05);
        u_xlat16_2.x = u_xlat16_2.x + 1.0;
        u_xlat16_2.x = ((float)(1.0)) / u_xlat16_2.x;
        u_xlat16_15.xyz = ((float3)(u_xlat16_44)) * u_xlat16_15.xyz;
        u_xlat0.xyz = u_xlat16_2.xxx * u_xlat16_15.xyz;
        u_xlat0.xyz = u_xlat0.xyz * _ReflectionColor.xyz;
        u_xlat16_2.x = (-_FresnelMin) + _FresnelMax;
        u_xlat16_15.x = u_xlat4.x + (-_FresnelMin);
        u_xlat16_2.x = ((float)(1.0)) / u_xlat16_2.x;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_15.x;
        u_xlat16_2.x = clamp(u_xlat16_2.x, 0.0, 1.0);
        u_xlat16_15.x = u_xlat16_2.x * -2.0 + 3.0;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_2.x;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_15.x;
        u_xlat16_2.xyz = u_xlat0.xyz * u_xlat16_2.xxx + u_xlat16_5.xyz;
        SV_Target0.xyz = u_xlat16_6.xyz * u_xlat16_6.www + u_xlat16_2.xyz;
        SV_Target0.w = u_xlat16_6.w;
        return SV_Target0;
    
        return SV_Target0;
    }
            #endif
            // ---- v1: s0p0_UniversalForward_Vertex_GLES3_70.glsl  |  keyword material: TCP2_REFLECTIONS_FRESNEL TCP2_RIM_LIGHTING TCP2_RIM_LIGHTING_LIGHTMASK TCP2_SHADOW_LIGHT_COLOR TCP2_SPECULAR TCP2_SPECULAR_STYLIZED
            #if VTAG_ID == 1
            struct appdata_v1 {
        float4 in_POSITION0 : POSITION;
        float3 in_NORMAL0 : NORMAL;
        float4 in_TEXCOORD0 : TEXCOORD0;
    };
    struct v2f_v1 {
        float4 pos : SV_POSITION;
        float3 vs_NORMAL0 : TEXCOORD0;
        float4 vs_TEXCOORD0 : TEXCOORD1;
        float4 vs_TEXCOORD1 : TEXCOORD2;
        float4 vs_TEXCOORD5 : TEXCOORD3;
    };
    v2f_v1 vert_v1(appdata_v1 v) {
        v2f_v1 o = (v2f_v1)0;
        float4 u_xlat0;
        float4 u_xlat1;
        float u_xlat6;
    
        u_xlat0.xyz = v.in_POSITION0.yyy * transpose(unity_ObjectToWorld)[1].xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[0].xyz * v.in_POSITION0.xxx + u_xlat0.xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[2].xyz * v.in_POSITION0.zzz + u_xlat0.xyz;
        u_xlat0.xyz = u_xlat0.xyz + transpose(unity_ObjectToWorld)[3].xyz;
        u_xlat1 = u_xlat0.yyyy * transpose(unity_MatrixVP)[1];
        u_xlat1 = transpose(unity_MatrixVP)[0] * u_xlat0.xxxx + u_xlat1;
        u_xlat1 = transpose(unity_MatrixVP)[2] * u_xlat0.zzzz + u_xlat1;
        o.pos = u_xlat1 + transpose(unity_MatrixVP)[3];
        u_xlat1.x = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[0].xyz);
        u_xlat1.y = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[1].xyz);
        u_xlat1.z = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[2].xyz);
        u_xlat6 = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat6 = max(u_xlat6, 1.17549435e-38);
        u_xlat6 = rsqrt(u_xlat6);
        o.vs_NORMAL0.xyz = ((float3)(u_xlat6)) * u_xlat1.xyz;
        o.vs_TEXCOORD0.xyz = u_xlat0.xyz;
        o.vs_TEXCOORD0.w = 0.0;
        o.vs_TEXCOORD1.xy = v.in_TEXCOORD0.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
        o.vs_TEXCOORD1.zw = v.in_TEXCOORD0.xy;
        u_xlat1.xyz = u_xlat0.yyy * transpose(_MainLightWorldToShadow[0])[1].xyz;
        u_xlat0.xyw = transpose(_MainLightWorldToShadow[0])[0].xyz * u_xlat0.xxx + u_xlat1.xyz;
        u_xlat0.xyz = transpose(_MainLightWorldToShadow[0])[2].xyz * u_xlat0.zzz + u_xlat0.xyw;
        o.vs_TEXCOORD5.xyz = u_xlat0.xyz + transpose(_MainLightWorldToShadow[0])[3].xyz;
        o.vs_TEXCOORD5.w = 0.0;
        return o;
    
        return o;
    }
    float4 frag_v1(v2f_v1 i, float vface : VFACE) : SV_Target {
        float4 SV_Target0 = 0;
        float3 u_xlat0;
        float3 u_xlat1;
        float3 u_xlat16_2;
        float3 u_xlat16_3;
        float3 u_xlat4;
        float4 u_xlat16_4;
        bool2 u_xlatb4;
        float3 u_xlat16_5;
        float3 u_xlat16_6;
        float3 u_xlat16_7;
        float3 u_xlat16_8;
        float4 u_xlat9;
        float4 u_xlat16_9;
        float4 u_xlat10;
        float3 u_xlat16_11;
        float3 u_xlat16_12;
        float u_xlat13;
        float3 u_xlat16_15;
        float3 u_xlat16_16;
        float u_xlat16_28;
        float u_xlat39;
        float u_xlat16_39;
        int u_xlati39;
        bool u_xlatb39;
        float u_xlat40;
        float u_xlat16_40;
        bool u_xlatb40;
        float u_xlat16_44;
        float u_xlat16_45;
    
        u_xlat0.x = dot(i.vs_NORMAL0.xyz, i.vs_NORMAL0.xyz);
        u_xlat0.x = rsqrt(u_xlat0.x);
        u_xlat0.xyz = u_xlat0.xxx * i.vs_NORMAL0.xyz;
        u_xlat39 = (((vface > 0) ? 0xffffffffu : ((uint)(0))) != ((uint)(0))) ? 1.0 : -1.0;
        u_xlat0.xyz = ((float3)(u_xlat39)) * u_xlat0.xyz;
        u_xlat1.xyz = (-i.vs_TEXCOORD0.xyz) + _WorldSpaceCameraPos.xyz;
        u_xlat16_2.x = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat39 = max(u_xlat16_2.x, 0.00100000005);
        u_xlat16_2.x = rsqrt(u_xlat39);
        u_xlat16_15.xyz = u_xlat1.xyz * u_xlat16_2.xxx;
        float3 txVec0 = float3(i.vs_TEXCOORD5.xy, i.vs_TEXCOORD5.z);
        u_xlat16_39 = UNITY_SAMPLE_SHADOW(_MainLightShadowmapTexture, txVec0);
        u_xlat16_3.x = (-_MainLightShadowParams.x) + 1.0;
        u_xlat16_3.x = u_xlat16_39 * _MainLightShadowParams.x + u_xlat16_3.x;
        u_xlatb39 = 0.0>=i.vs_TEXCOORD5.z;
        u_xlatb40 = i.vs_TEXCOORD5.z>=1.0;
        u_xlatb39 = u_xlatb39 || u_xlatb40;
        u_xlat16_3.x = (u_xlatb39) ? 1.0 : u_xlat16_3.x;
        u_xlat4.xyz = i.vs_TEXCOORD0.xyz + (-_WorldSpaceCameraPos.xyz);
        u_xlat39 = dot(u_xlat4.xyz, u_xlat4.xyz);
        u_xlat39 = u_xlat39 * _MainLightShadowParams.z + _MainLightShadowParams.w;
        u_xlat39 = clamp(u_xlat39, 0.0, 1.0);
        u_xlat16_16.x = (-u_xlat16_3.x) + 1.0;
        u_xlat16_3.x = u_xlat39 * u_xlat16_16.x + u_xlat16_3.x;
        u_xlati39 = ((int)(((uint)(_MainLightLayerMask & ((uint)(asuint(unity_RenderingLayer.x)))))));
        u_xlat16_16.xyz = (((int)(u_xlati39)) != 0) ? _MainLightPosition.xyz : float3(0.0, 1.0, 0.0);
        u_xlat16_5.xyz = (((int)(u_xlati39)) != 0) ? _MainLightColor.xyz : float3(0.0, 0.0, 0.0);
        u_xlat39 = u_xlat16_3.x * unity_LightData.z;
        u_xlat16_4 = tex2D(_BaseMap, (i.vs_TEXCOORD1.xy).xy);
        u_xlat16_6.xyz = u_xlat16_4.xyz * _BaseColor.xyz;
        u_xlat40 = dot(u_xlat0.xyz, u_xlat16_16.xyz);
        u_xlat16_3.x = u_xlat40 * 0.5 + 0.5;
        u_xlat16_44 = u_xlat40;
        u_xlat16_44 = clamp(u_xlat16_44, 0.0, 1.0);
        u_xlat16_45 = (-_RampSmoothing) * 0.5 + _RampThreshold;
        u_xlat16_7.x = _RampSmoothing * 0.5 + _RampThreshold;
        u_xlat16_7.x = (-u_xlat16_45) + u_xlat16_7.x;
        u_xlat16_3.x = u_xlat16_3.x + (-u_xlat16_45);
        u_xlat16_45 = ((float)(1.0)) / u_xlat16_7.x;
        u_xlat16_3.x = u_xlat16_3.x * u_xlat16_45;
        u_xlat16_3.x = clamp(u_xlat16_3.x, 0.0, 1.0);
        u_xlat16_45 = u_xlat16_3.x * -2.0 + 3.0;
        u_xlat16_3.x = u_xlat16_3.x * u_xlat16_3.x;
        u_xlat16_3.x = u_xlat16_3.x * u_xlat16_45;
        u_xlat16_3.x = u_xlat39 * u_xlat16_3.x;
        u_xlat16_7.xyz = u_xlat16_5.xyz * u_xlat16_3.xxx;
        u_xlat16_8.xyz = (-_SColor.xyz) + _HColor.xyz;
        u_xlat16_8.xyz = u_xlat16_3.xxx * u_xlat16_8.xyz + _SColor.xyz;
        u_xlat16_8.xyz = u_xlat16_5.xyz * u_xlat16_8.xyz;
        u_xlat16_8.xyz = u_xlat16_6.xyz * u_xlat16_8.xyz;
        u_xlatb4.xy = ((float4(0.0, 0.0, 0.0, 0.0)) < (float4(_IndirectIntensity, _SingleIndirectColor, _IndirectIntensity, _IndirectIntensity))).xy;
        u_xlat9 = (u_xlatb4.y) ? u_xlat16_15.xyzz : u_xlat0.xyzz;
        u_xlat10.xyz = u_xlat9.xyw;
        u_xlat10.w = 1.0;
        u_xlat16_11.x = dot(unity_SHAr, u_xlat10);
        u_xlat16_11.y = dot(unity_SHAg, u_xlat10);
        u_xlat16_11.z = dot(unity_SHAb, u_xlat10);
        u_xlat16_9 = u_xlat9.ywzx * u_xlat9;
        u_xlat16_12.x = dot(unity_SHBr, u_xlat16_9);
        u_xlat16_12.y = dot(unity_SHBg, u_xlat16_9);
        u_xlat16_12.z = dot(unity_SHBb, u_xlat16_9);
        u_xlat16_3.x = u_xlat10.y * u_xlat10.y;
        u_xlat16_3.x = u_xlat10.x * u_xlat10.x + (-u_xlat16_3.x);
        u_xlat16_12.xyz = unity_SHC.xyz * u_xlat16_3.xxx + u_xlat16_12.xyz;
        u_xlat16_11.xyz = u_xlat16_11.xyz + u_xlat16_12.xyz;
        u_xlat16_6.xyz = u_xlat16_6.xyz * u_xlat16_11.xyz;
        u_xlat16_6.xyz = u_xlat16_6.xyz * ((float3)(float3(_IndirectIntensity, _IndirectIntensity, _IndirectIntensity))) + u_xlat16_8.xyz;
        u_xlat16_6.xyz = (u_xlatb4.x) ? u_xlat16_6.xyz : u_xlat16_8.xyz;
        u_xlat40 = dot(u_xlat16_15.xyz, u_xlat0.xyz);
        u_xlat40 = max(u_xlat40, 0.0);
        u_xlat40 = (-u_xlat40) + 1.0;
        u_xlat16_15.x = (-_RimMin) + _RimMax;
        u_xlat16_28 = u_xlat40 + (-_RimMin);
        u_xlat16_15.x = ((float)(1.0)) / u_xlat16_15.x;
        u_xlat16_15.x = u_xlat16_15.x * u_xlat16_28;
        u_xlat16_15.x = clamp(u_xlat16_15.x, 0.0, 1.0);
        u_xlat16_28 = u_xlat16_15.x * -2.0 + 3.0;
        u_xlat16_15.x = u_xlat16_15.x * u_xlat16_15.x;
        u_xlat16_15.x = u_xlat16_15.x * u_xlat16_28;
        u_xlat16_15.xyz = u_xlat16_15.xxx * u_xlat16_7.xyz;
        u_xlatb40 = _SpecularMapType>=5.0;
        if(u_xlatb40){
            u_xlat16_40 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).w;
            u_xlat16_3.x = u_xlat16_40;
        } else {
            u_xlatb40 = _SpecularMapType>=4.0;
            if(u_xlatb40){
                u_xlat16_40 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).z;
                u_xlat16_3.x = u_xlat16_40;
            } else {
                u_xlatb40 = _SpecularMapType>=3.0;
                if(u_xlatb40){
                    u_xlat16_40 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).y;
                    u_xlat16_3.x = u_xlat16_40;
                } else {
                    u_xlatb40 = _SpecularMapType>=2.0;
                    if(u_xlatb40){
                        u_xlat16_40 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).x;
                        u_xlat16_3.x = u_xlat16_40;
                    } else {
                        u_xlatb40 = _SpecularMapType>=1.0;
                        u_xlat16_3.x = (u_xlatb40) ? u_xlat16_4.w : 1.0;
                    }
                }
            }
        }
        u_xlat16_16.xyz = u_xlat1.xyz * u_xlat16_2.xxx + u_xlat16_16.xyz;
        u_xlat16_2.x = dot(u_xlat16_16.xyz, u_xlat16_16.xyz);
        u_xlat1.x = max(u_xlat16_2.x, 0.00100000005);
        u_xlat16_2.x = rsqrt(u_xlat1.x);
        u_xlat16_16.xyz = u_xlat16_2.xxx * u_xlat16_16.xyz;
        u_xlat0.x = dot(u_xlat0.xyz, u_xlat16_16.xyz);
        u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
        u_xlat16_2.x = (-_SpecularToonSize) * u_xlat16_3.x + 1.0;
        u_xlat16_3.x = (-u_xlat16_2.x) + 1.0;
        u_xlat16_16.x = ((float)(1.0)) / u_xlat16_3.x;
        u_xlat16_2.x = u_xlat16_2.x / u_xlat16_3.x;
        u_xlat16_2.x = u_xlat0.x * u_xlat16_16.x + (-u_xlat16_2.x);
        u_xlat0.x = ((float)(1.0)) / _SpecularToonSmoothness;
        u_xlat0.x = u_xlat0.x * u_xlat16_2.x;
        u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
        u_xlat13 = u_xlat0.x * -2.0 + 3.0;
        u_xlat0.x = u_xlat0.x * u_xlat0.x;
        u_xlat0.x = u_xlat0.x * u_xlat13;
        u_xlat16_2.x = u_xlat39 * u_xlat0.x;
        u_xlat16_2.x = u_xlat16_44 * u_xlat16_2.x;
        u_xlat16_3.xyz = u_xlat16_5.xyz * u_xlat16_2.xxx;
        u_xlat16_3.xyz = u_xlat16_3.xyz * _SpecularColor.xyz;
        u_xlat16_2.xyz = u_xlat16_15.xyz * _RimColor.xyz + u_xlat16_3.xyz;
        SV_Target0.xyz = u_xlat16_2.xyz + u_xlat16_6.xyz;
        SV_Target0.w = 1.0;
        return SV_Target0;
    
        return SV_Target0;
    }
            #endif
            // ---- v2: s0p0_UniversalForward_Vertex_GLES3_68.glsl  |  keyword material: TCP2_REFLECTIONS_FRESNEL TCP2_RIM_LIGHTING TCP2_SHADOW_LIGHT_COLOR TCP2_SPECULAR TCP2_SPECULAR_STYLIZED
            #if VTAG_ID == 2
            struct appdata_v2 {
        float4 in_POSITION0 : POSITION;
        float3 in_NORMAL0 : NORMAL;
        float4 in_TEXCOORD0 : TEXCOORD0;
    };
    struct v2f_v2 {
        float4 pos : SV_POSITION;
        float3 vs_NORMAL0 : TEXCOORD0;
        float4 vs_TEXCOORD0 : TEXCOORD1;
        float4 vs_TEXCOORD1 : TEXCOORD2;
        float4 vs_TEXCOORD5 : TEXCOORD3;
    };
    v2f_v2 vert_v2(appdata_v2 v) {
        v2f_v2 o = (v2f_v2)0;
        float4 u_xlat0;
        float4 u_xlat1;
        float u_xlat6;
    
        u_xlat0.xyz = v.in_POSITION0.yyy * transpose(unity_ObjectToWorld)[1].xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[0].xyz * v.in_POSITION0.xxx + u_xlat0.xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[2].xyz * v.in_POSITION0.zzz + u_xlat0.xyz;
        u_xlat0.xyz = u_xlat0.xyz + transpose(unity_ObjectToWorld)[3].xyz;
        u_xlat1 = u_xlat0.yyyy * transpose(unity_MatrixVP)[1];
        u_xlat1 = transpose(unity_MatrixVP)[0] * u_xlat0.xxxx + u_xlat1;
        u_xlat1 = transpose(unity_MatrixVP)[2] * u_xlat0.zzzz + u_xlat1;
        o.pos = u_xlat1 + transpose(unity_MatrixVP)[3];
        u_xlat1.x = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[0].xyz);
        u_xlat1.y = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[1].xyz);
        u_xlat1.z = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[2].xyz);
        u_xlat6 = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat6 = max(u_xlat6, 1.17549435e-38);
        u_xlat6 = rsqrt(u_xlat6);
        o.vs_NORMAL0.xyz = ((float3)(u_xlat6)) * u_xlat1.xyz;
        o.vs_TEXCOORD0.xyz = u_xlat0.xyz;
        o.vs_TEXCOORD0.w = 0.0;
        o.vs_TEXCOORD1.xy = v.in_TEXCOORD0.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
        o.vs_TEXCOORD1.zw = v.in_TEXCOORD0.xy;
        u_xlat1.xyz = u_xlat0.yyy * transpose(_MainLightWorldToShadow[0])[1].xyz;
        u_xlat0.xyw = transpose(_MainLightWorldToShadow[0])[0].xyz * u_xlat0.xxx + u_xlat1.xyz;
        u_xlat0.xyz = transpose(_MainLightWorldToShadow[0])[2].xyz * u_xlat0.zzz + u_xlat0.xyw;
        o.vs_TEXCOORD5.xyz = u_xlat0.xyz + transpose(_MainLightWorldToShadow[0])[3].xyz;
        o.vs_TEXCOORD5.w = 0.0;
        return o;
    
        return o;
    }
    float4 frag_v2(v2f_v2 i, float vface : VFACE) : SV_Target {
        float4 SV_Target0 = 0;
        float3 u_xlat0;
        float3 u_xlat1;
        float4 u_xlat16_2;
        float3 u_xlat16_3;
        float3 u_xlat4;
        float4 u_xlat16_4;
        bool2 u_xlatb4;
        float3 u_xlat16_5;
        float3 u_xlat16_6;
        float3 u_xlat16_7;
        float4 u_xlat8;
        float4 u_xlat16_8;
        float4 u_xlat9;
        float3 u_xlat16_10;
        float3 u_xlat16_11;
        float u_xlat12;
        float3 u_xlat16_14;
        float3 u_xlat16_15;
        float u_xlat16_26;
        float u_xlat36;
        float u_xlat16_36;
        int u_xlati36;
        bool u_xlatb36;
        float u_xlat37;
        float u_xlat16_37;
        bool u_xlatb37;
        float u_xlat16_38;
        float u_xlat16_41;
        float u_xlat16_42;
    
        u_xlat0.x = dot(i.vs_NORMAL0.xyz, i.vs_NORMAL0.xyz);
        u_xlat0.x = rsqrt(u_xlat0.x);
        u_xlat0.xyz = u_xlat0.xxx * i.vs_NORMAL0.xyz;
        u_xlat36 = (((vface > 0) ? 0xffffffffu : ((uint)(0))) != ((uint)(0))) ? 1.0 : -1.0;
        u_xlat0.xyz = ((float3)(u_xlat36)) * u_xlat0.xyz;
        u_xlat1.xyz = (-i.vs_TEXCOORD0.xyz) + _WorldSpaceCameraPos.xyz;
        u_xlat16_2.x = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat36 = max(u_xlat16_2.x, 0.00100000005);
        u_xlat16_2.x = rsqrt(u_xlat36);
        u_xlat16_14.xyz = u_xlat1.xyz * u_xlat16_2.xxx;
        float3 txVec0 = float3(i.vs_TEXCOORD5.xy, i.vs_TEXCOORD5.z);
        u_xlat16_36 = UNITY_SAMPLE_SHADOW(_MainLightShadowmapTexture, txVec0);
        u_xlat16_3.x = (-_MainLightShadowParams.x) + 1.0;
        u_xlat16_3.x = u_xlat16_36 * _MainLightShadowParams.x + u_xlat16_3.x;
        u_xlatb36 = 0.0>=i.vs_TEXCOORD5.z;
        u_xlatb37 = i.vs_TEXCOORD5.z>=1.0;
        u_xlatb36 = u_xlatb36 || u_xlatb37;
        u_xlat16_3.x = (u_xlatb36) ? 1.0 : u_xlat16_3.x;
        u_xlat4.xyz = i.vs_TEXCOORD0.xyz + (-_WorldSpaceCameraPos.xyz);
        u_xlat36 = dot(u_xlat4.xyz, u_xlat4.xyz);
        u_xlat36 = u_xlat36 * _MainLightShadowParams.z + _MainLightShadowParams.w;
        u_xlat36 = clamp(u_xlat36, 0.0, 1.0);
        u_xlat16_15.x = (-u_xlat16_3.x) + 1.0;
        u_xlat16_3.x = u_xlat36 * u_xlat16_15.x + u_xlat16_3.x;
        u_xlati36 = ((int)(((uint)(_MainLightLayerMask & ((uint)(asuint(unity_RenderingLayer.x)))))));
        u_xlat16_15.xyz = (((int)(u_xlati36)) != 0) ? _MainLightPosition.xyz : float3(0.0, 1.0, 0.0);
        u_xlat16_5.xyz = (((int)(u_xlati36)) != 0) ? _MainLightColor.xyz : float3(0.0, 0.0, 0.0);
        u_xlat36 = u_xlat16_3.x * unity_LightData.z;
        u_xlat16_4 = tex2D(_BaseMap, (i.vs_TEXCOORD1.xy).xy);
        u_xlat16_6.xyz = u_xlat16_4.xyz * _BaseColor.xyz;
        u_xlat37 = dot(u_xlat0.xyz, u_xlat16_15.xyz);
        u_xlat16_3.x = u_xlat37 * 0.5 + 0.5;
        u_xlat16_41 = u_xlat37;
        u_xlat16_41 = clamp(u_xlat16_41, 0.0, 1.0);
        u_xlat16_42 = (-_RampSmoothing) * 0.5 + _RampThreshold;
        u_xlat16_7.x = _RampSmoothing * 0.5 + _RampThreshold;
        u_xlat16_7.x = (-u_xlat16_42) + u_xlat16_7.x;
        u_xlat16_3.x = u_xlat16_3.x + (-u_xlat16_42);
        u_xlat16_42 = ((float)(1.0)) / u_xlat16_7.x;
        u_xlat16_3.x = u_xlat16_3.x * u_xlat16_42;
        u_xlat16_3.x = clamp(u_xlat16_3.x, 0.0, 1.0);
        u_xlat16_42 = u_xlat16_3.x * -2.0 + 3.0;
        u_xlat16_3.x = u_xlat16_3.x * u_xlat16_3.x;
        u_xlat16_3.x = u_xlat16_3.x * u_xlat16_42;
        u_xlat16_3.x = u_xlat36 * u_xlat16_3.x;
        u_xlat16_7.xyz = (-_SColor.xyz) + _HColor.xyz;
        u_xlat16_7.xyz = u_xlat16_3.xxx * u_xlat16_7.xyz + _SColor.xyz;
        u_xlat16_7.xyz = u_xlat16_5.xyz * u_xlat16_7.xyz;
        u_xlat16_7.xyz = u_xlat16_6.xyz * u_xlat16_7.xyz;
        u_xlatb4.xy = ((float4(0.0, 0.0, 0.0, 0.0)) < (float4(_IndirectIntensity, _SingleIndirectColor, _IndirectIntensity, _IndirectIntensity))).xy;
        u_xlat8 = (u_xlatb4.y) ? u_xlat16_14.xyzz : u_xlat0.xyzz;
        u_xlat9.xyz = u_xlat8.xyw;
        u_xlat9.w = 1.0;
        u_xlat16_10.x = dot(unity_SHAr, u_xlat9);
        u_xlat16_10.y = dot(unity_SHAg, u_xlat9);
        u_xlat16_10.z = dot(unity_SHAb, u_xlat9);
        u_xlat16_8 = u_xlat8.ywzx * u_xlat8;
        u_xlat16_11.x = dot(unity_SHBr, u_xlat16_8);
        u_xlat16_11.y = dot(unity_SHBg, u_xlat16_8);
        u_xlat16_11.z = dot(unity_SHBb, u_xlat16_8);
        u_xlat16_3.x = u_xlat9.y * u_xlat9.y;
        u_xlat16_3.x = u_xlat9.x * u_xlat9.x + (-u_xlat16_3.x);
        u_xlat16_11.xyz = unity_SHC.xyz * u_xlat16_3.xxx + u_xlat16_11.xyz;
        u_xlat16_10.xyz = u_xlat16_10.xyz + u_xlat16_11.xyz;
        u_xlat16_6.xyz = u_xlat16_6.xyz * u_xlat16_10.xyz;
        u_xlat16_6.xyz = u_xlat16_6.xyz * ((float3)(float3(_IndirectIntensity, _IndirectIntensity, _IndirectIntensity))) + u_xlat16_7.xyz;
        u_xlat16_6.xyz = (u_xlatb4.x) ? u_xlat16_6.xyz : u_xlat16_7.xyz;
        u_xlat37 = dot(u_xlat16_14.xyz, u_xlat0.xyz);
        u_xlat37 = max(u_xlat37, 0.0);
        u_xlat37 = (-u_xlat37) + 1.0;
        u_xlat16_14.x = (-_RimMin) + _RimMax;
        u_xlat16_26 = u_xlat37 + (-_RimMin);
        u_xlat16_14.x = ((float)(1.0)) / u_xlat16_14.x;
        u_xlat16_14.x = u_xlat16_14.x * u_xlat16_26;
        u_xlat16_14.x = clamp(u_xlat16_14.x, 0.0, 1.0);
        u_xlat16_26 = u_xlat16_14.x * -2.0 + 3.0;
        u_xlat16_14.x = u_xlat16_14.x * u_xlat16_14.x;
        u_xlat16_14.x = u_xlat16_14.x * u_xlat16_26;
        u_xlatb37 = _SpecularMapType>=5.0;
        if(u_xlatb37){
            u_xlat16_37 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).w;
            u_xlat16_26 = u_xlat16_37;
        } else {
            u_xlatb37 = _SpecularMapType>=4.0;
            if(u_xlatb37){
                u_xlat16_37 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).z;
                u_xlat16_26 = u_xlat16_37;
            } else {
                u_xlatb37 = _SpecularMapType>=3.0;
                if(u_xlatb37){
                    u_xlat16_37 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).y;
                    u_xlat16_26 = u_xlat16_37;
                } else {
                    u_xlatb37 = _SpecularMapType>=2.0;
                    if(u_xlatb37){
                        u_xlat16_37 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).x;
                        u_xlat16_26 = u_xlat16_37;
                    } else {
                        u_xlatb37 = _SpecularMapType>=1.0;
                        u_xlat16_26 = (u_xlatb37) ? u_xlat16_4.w : 1.0;
                    }
                }
            }
        }
        u_xlat16_3.xyz = u_xlat1.xyz * u_xlat16_2.xxx + u_xlat16_15.xyz;
        u_xlat16_2.x = dot(u_xlat16_3.xyz, u_xlat16_3.xyz);
        u_xlat1.x = max(u_xlat16_2.x, 0.00100000005);
        u_xlat16_2.x = rsqrt(u_xlat1.x);
        u_xlat16_3.xyz = u_xlat16_2.xxx * u_xlat16_3.xyz;
        u_xlat0.x = dot(u_xlat0.xyz, u_xlat16_3.xyz);
        u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
        u_xlat16_2.x = (-_SpecularToonSize) * u_xlat16_26 + 1.0;
        u_xlat16_26 = (-u_xlat16_2.x) + 1.0;
        u_xlat16_38 = ((float)(1.0)) / u_xlat16_26;
        u_xlat16_2.x = u_xlat16_2.x / u_xlat16_26;
        u_xlat16_2.x = u_xlat0.x * u_xlat16_38 + (-u_xlat16_2.x);
        u_xlat0.x = ((float)(1.0)) / _SpecularToonSmoothness;
        u_xlat0.x = u_xlat0.x * u_xlat16_2.x;
        u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
        u_xlat12 = u_xlat0.x * -2.0 + 3.0;
        u_xlat0.x = u_xlat0.x * u_xlat0.x;
        u_xlat0.x = u_xlat0.x * u_xlat12;
        u_xlat16_2.x = u_xlat36 * u_xlat0.x;
        u_xlat16_2.x = u_xlat16_41 * u_xlat16_2.x;
        u_xlat16_2.xzw = u_xlat16_5.xyz * u_xlat16_2.xxx;
        u_xlat16_2.xzw = u_xlat16_2.xzw * _SpecularColor.xyz;
        u_xlat16_2.xyz = u_xlat16_14.xxx * _RimColor.xyz + u_xlat16_2.xzw;
        SV_Target0.xyz = u_xlat16_2.xyz + u_xlat16_6.xyz;
        SV_Target0.w = 1.0;
        return SV_Target0;
    
        return SV_Target0;
    }
            #endif
            // ---- v3: s0p0_UniversalForward_Vertex_GLES3_69.glsl  |  keyword material: TCP2_REFLECTIONS_FRESNEL TCP2_RIM_LIGHTING_LIGHTMASK TCP2_SHADOW_LIGHT_COLOR TCP2_SPECULAR TCP2_SPECULAR_STYLIZED
            #if VTAG_ID == 3
            struct appdata_v3 {
        float4 in_POSITION0 : POSITION;
        float3 in_NORMAL0 : NORMAL;
        float4 in_TEXCOORD0 : TEXCOORD0;
    };
    struct v2f_v3 {
        float4 pos : SV_POSITION;
        float3 vs_NORMAL0 : TEXCOORD0;
        float4 vs_TEXCOORD0 : TEXCOORD1;
        float4 vs_TEXCOORD1 : TEXCOORD2;
        float4 vs_TEXCOORD5 : TEXCOORD3;
    };
    v2f_v3 vert_v3(appdata_v3 v) {
        v2f_v3 o = (v2f_v3)0;
        float4 u_xlat0;
        float4 u_xlat1;
        float u_xlat6;
    
        u_xlat0.xyz = v.in_POSITION0.yyy * transpose(unity_ObjectToWorld)[1].xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[0].xyz * v.in_POSITION0.xxx + u_xlat0.xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[2].xyz * v.in_POSITION0.zzz + u_xlat0.xyz;
        u_xlat0.xyz = u_xlat0.xyz + transpose(unity_ObjectToWorld)[3].xyz;
        u_xlat1 = u_xlat0.yyyy * transpose(unity_MatrixVP)[1];
        u_xlat1 = transpose(unity_MatrixVP)[0] * u_xlat0.xxxx + u_xlat1;
        u_xlat1 = transpose(unity_MatrixVP)[2] * u_xlat0.zzzz + u_xlat1;
        o.pos = u_xlat1 + transpose(unity_MatrixVP)[3];
        u_xlat1.x = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[0].xyz);
        u_xlat1.y = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[1].xyz);
        u_xlat1.z = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[2].xyz);
        u_xlat6 = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat6 = max(u_xlat6, 1.17549435e-38);
        u_xlat6 = rsqrt(u_xlat6);
        o.vs_NORMAL0.xyz = ((float3)(u_xlat6)) * u_xlat1.xyz;
        o.vs_TEXCOORD0.xyz = u_xlat0.xyz;
        o.vs_TEXCOORD0.w = 0.0;
        o.vs_TEXCOORD1.xy = v.in_TEXCOORD0.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
        o.vs_TEXCOORD1.zw = v.in_TEXCOORD0.xy;
        u_xlat1.xyz = u_xlat0.yyy * transpose(_MainLightWorldToShadow[0])[1].xyz;
        u_xlat0.xyw = transpose(_MainLightWorldToShadow[0])[0].xyz * u_xlat0.xxx + u_xlat1.xyz;
        u_xlat0.xyz = transpose(_MainLightWorldToShadow[0])[2].xyz * u_xlat0.zzz + u_xlat0.xyw;
        o.vs_TEXCOORD5.xyz = u_xlat0.xyz + transpose(_MainLightWorldToShadow[0])[3].xyz;
        o.vs_TEXCOORD5.w = 0.0;
        return o;
    
        return o;
    }
    float4 frag_v3(v2f_v3 i, float vface : VFACE) : SV_Target {
        float4 SV_Target0 = 0;
        float3 u_xlat0;
        float3 u_xlat1;
        float u_xlat16_2;
        float3 u_xlat16_3;
        float3 u_xlat4;
        float4 u_xlat16_4;
        bool2 u_xlatb4;
        float3 u_xlat16_5;
        float3 u_xlat16_6;
        float3 u_xlat16_7;
        float4 u_xlat8;
        float4 u_xlat16_8;
        float4 u_xlat9;
        float3 u_xlat16_10;
        float3 u_xlat16_11;
        float u_xlat12;
        float3 u_xlat16_14;
        float3 u_xlat16_15;
        float u_xlat36;
        float u_xlat16_36;
        int u_xlati36;
        bool u_xlatb36;
        float u_xlat37;
        float u_xlat16_37;
        bool u_xlatb37;
        float u_xlat16_41;
        float u_xlat16_42;
    
        u_xlat0.x = dot(i.vs_NORMAL0.xyz, i.vs_NORMAL0.xyz);
        u_xlat0.x = rsqrt(u_xlat0.x);
        u_xlat0.xyz = u_xlat0.xxx * i.vs_NORMAL0.xyz;
        u_xlat36 = (((vface > 0) ? 0xffffffffu : ((uint)(0))) != ((uint)(0))) ? 1.0 : -1.0;
        u_xlat0.xyz = ((float3)(u_xlat36)) * u_xlat0.xyz;
        u_xlat1.xyz = (-i.vs_TEXCOORD0.xyz) + _WorldSpaceCameraPos.xyz;
        u_xlat16_2 = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat36 = max(u_xlat16_2, 0.00100000005);
        u_xlat16_2 = rsqrt(u_xlat36);
        u_xlat16_14.xyz = u_xlat1.xyz * ((float3)(u_xlat16_2));
        float3 txVec0 = float3(i.vs_TEXCOORD5.xy, i.vs_TEXCOORD5.z);
        u_xlat16_36 = UNITY_SAMPLE_SHADOW(_MainLightShadowmapTexture, txVec0);
        u_xlat16_3.x = (-_MainLightShadowParams.x) + 1.0;
        u_xlat16_3.x = u_xlat16_36 * _MainLightShadowParams.x + u_xlat16_3.x;
        u_xlatb36 = 0.0>=i.vs_TEXCOORD5.z;
        u_xlatb37 = i.vs_TEXCOORD5.z>=1.0;
        u_xlatb36 = u_xlatb36 || u_xlatb37;
        u_xlat16_3.x = (u_xlatb36) ? 1.0 : u_xlat16_3.x;
        u_xlat4.xyz = i.vs_TEXCOORD0.xyz + (-_WorldSpaceCameraPos.xyz);
        u_xlat36 = dot(u_xlat4.xyz, u_xlat4.xyz);
        u_xlat36 = u_xlat36 * _MainLightShadowParams.z + _MainLightShadowParams.w;
        u_xlat36 = clamp(u_xlat36, 0.0, 1.0);
        u_xlat16_15.x = (-u_xlat16_3.x) + 1.0;
        u_xlat16_3.x = u_xlat36 * u_xlat16_15.x + u_xlat16_3.x;
        u_xlati36 = ((int)(((uint)(_MainLightLayerMask & ((uint)(asuint(unity_RenderingLayer.x)))))));
        u_xlat16_15.xyz = (((int)(u_xlati36)) != 0) ? _MainLightPosition.xyz : float3(0.0, 1.0, 0.0);
        u_xlat16_5.xyz = (((int)(u_xlati36)) != 0) ? _MainLightColor.xyz : float3(0.0, 0.0, 0.0);
        u_xlat36 = u_xlat16_3.x * unity_LightData.z;
        u_xlat16_4 = tex2D(_BaseMap, (i.vs_TEXCOORD1.xy).xy);
        u_xlat16_6.xyz = u_xlat16_4.xyz * _BaseColor.xyz;
        u_xlat37 = dot(u_xlat0.xyz, u_xlat16_15.xyz);
        u_xlat16_3.x = u_xlat37 * 0.5 + 0.5;
        u_xlat16_41 = u_xlat37;
        u_xlat16_41 = clamp(u_xlat16_41, 0.0, 1.0);
        u_xlat16_42 = (-_RampSmoothing) * 0.5 + _RampThreshold;
        u_xlat16_7.x = _RampSmoothing * 0.5 + _RampThreshold;
        u_xlat16_7.x = (-u_xlat16_42) + u_xlat16_7.x;
        u_xlat16_3.x = u_xlat16_3.x + (-u_xlat16_42);
        u_xlat16_42 = ((float)(1.0)) / u_xlat16_7.x;
        u_xlat16_3.x = u_xlat16_3.x * u_xlat16_42;
        u_xlat16_3.x = clamp(u_xlat16_3.x, 0.0, 1.0);
        u_xlat16_42 = u_xlat16_3.x * -2.0 + 3.0;
        u_xlat16_3.x = u_xlat16_3.x * u_xlat16_3.x;
        u_xlat16_3.x = u_xlat16_3.x * u_xlat16_42;
        u_xlat16_3.x = u_xlat36 * u_xlat16_3.x;
        u_xlat16_7.xyz = (-_SColor.xyz) + _HColor.xyz;
        u_xlat16_7.xyz = u_xlat16_3.xxx * u_xlat16_7.xyz + _SColor.xyz;
        u_xlat16_7.xyz = u_xlat16_5.xyz * u_xlat16_7.xyz;
        u_xlat16_7.xyz = u_xlat16_6.xyz * u_xlat16_7.xyz;
        u_xlatb4.xy = ((float4(0.0, 0.0, 0.0, 0.0)) < (float4(_IndirectIntensity, _SingleIndirectColor, _IndirectIntensity, _IndirectIntensity))).xy;
        u_xlat8 = (u_xlatb4.y) ? u_xlat16_14.xyzz : u_xlat0.xyzz;
        u_xlat9.xyz = u_xlat8.xyw;
        u_xlat9.w = 1.0;
        u_xlat16_10.x = dot(unity_SHAr, u_xlat9);
        u_xlat16_10.y = dot(unity_SHAg, u_xlat9);
        u_xlat16_10.z = dot(unity_SHAb, u_xlat9);
        u_xlat16_8 = u_xlat8.ywzx * u_xlat8;
        u_xlat16_11.x = dot(unity_SHBr, u_xlat16_8);
        u_xlat16_11.y = dot(unity_SHBg, u_xlat16_8);
        u_xlat16_11.z = dot(unity_SHBb, u_xlat16_8);
        u_xlat16_14.x = u_xlat9.y * u_xlat9.y;
        u_xlat16_14.x = u_xlat9.x * u_xlat9.x + (-u_xlat16_14.x);
        u_xlat16_14.xyz = unity_SHC.xyz * u_xlat16_14.xxx + u_xlat16_11.xyz;
        u_xlat16_14.xyz = u_xlat16_14.xyz + u_xlat16_10.xyz;
        u_xlat16_14.xyz = u_xlat16_6.xyz * u_xlat16_14.xyz;
        u_xlat16_14.xyz = u_xlat16_14.xyz * ((float3)(float3(_IndirectIntensity, _IndirectIntensity, _IndirectIntensity))) + u_xlat16_7.xyz;
        u_xlat16_14.xyz = (u_xlatb4.x) ? u_xlat16_14.xyz : u_xlat16_7.xyz;
        u_xlatb37 = _SpecularMapType>=5.0;
        if(u_xlatb37){
            u_xlat16_37 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).w;
            u_xlat16_3.x = u_xlat16_37;
        } else {
            u_xlatb37 = _SpecularMapType>=4.0;
            if(u_xlatb37){
                u_xlat16_37 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).z;
                u_xlat16_3.x = u_xlat16_37;
            } else {
                u_xlatb37 = _SpecularMapType>=3.0;
                if(u_xlatb37){
                    u_xlat16_37 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).y;
                    u_xlat16_3.x = u_xlat16_37;
                } else {
                    u_xlatb37 = _SpecularMapType>=2.0;
                    if(u_xlatb37){
                        u_xlat16_37 = tex2D(_SpecGlossMap, (i.vs_TEXCOORD1.xy).xy).x;
                        u_xlat16_3.x = u_xlat16_37;
                    } else {
                        u_xlatb37 = _SpecularMapType>=1.0;
                        u_xlat16_3.x = (u_xlatb37) ? u_xlat16_4.w : 1.0;
                    }
                }
            }
        }
        u_xlat16_15.xyz = u_xlat1.xyz * ((float3)(u_xlat16_2)) + u_xlat16_15.xyz;
        u_xlat16_2 = dot(u_xlat16_15.xyz, u_xlat16_15.xyz);
        u_xlat1.x = max(u_xlat16_2, 0.00100000005);
        u_xlat16_2 = rsqrt(u_xlat1.x);
        u_xlat16_15.xyz = ((float3)(u_xlat16_2)) * u_xlat16_15.xyz;
        u_xlat0.x = dot(u_xlat0.xyz, u_xlat16_15.xyz);
        u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
        u_xlat16_2 = (-_SpecularToonSize) * u_xlat16_3.x + 1.0;
        u_xlat16_3.x = (-u_xlat16_2) + 1.0;
        u_xlat16_15.x = ((float)(1.0)) / u_xlat16_3.x;
        u_xlat16_2 = u_xlat16_2 / u_xlat16_3.x;
        u_xlat16_2 = u_xlat0.x * u_xlat16_15.x + (-u_xlat16_2);
        u_xlat0.x = ((float)(1.0)) / _SpecularToonSmoothness;
        u_xlat0.x = u_xlat0.x * u_xlat16_2;
        u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
        u_xlat12 = u_xlat0.x * -2.0 + 3.0;
        u_xlat0.x = u_xlat0.x * u_xlat0.x;
        u_xlat0.x = u_xlat0.x * u_xlat12;
        u_xlat16_2 = u_xlat36 * u_xlat0.x;
        u_xlat16_2 = u_xlat16_41 * u_xlat16_2;
        u_xlat16_3.xyz = u_xlat16_5.xyz * ((float3)(u_xlat16_2));
        SV_Target0.xyz = u_xlat16_3.xyz * _SpecularColor.xyz + u_xlat16_14.xyz;
        SV_Target0.w = 1.0;
        return SV_Target0;
    
        return SV_Target0;
    }
            #endif
            // ---- v4: s0p0_UniversalForward_Vertex_GLES3_66.glsl  |  keyword material: TCP2_REFLECTIONS_FRESNEL TCP2_RIM_LIGHTING_LIGHTMASK TCP2_SHADOW_LIGHT_COLOR TCP2_SPECULAR_STYLIZED
            #if VTAG_ID == 4
            struct appdata_v4 {
        float4 in_POSITION0 : POSITION;
        float3 in_NORMAL0 : NORMAL;
        float4 in_TEXCOORD0 : TEXCOORD0;
    };
    struct v2f_v4 {
        float4 pos : SV_POSITION;
        float3 vs_NORMAL0 : TEXCOORD0;
        float4 vs_TEXCOORD0 : TEXCOORD1;
        float4 vs_TEXCOORD1 : TEXCOORD2;
        float4 vs_TEXCOORD5 : TEXCOORD3;
    };
    v2f_v4 vert_v4(appdata_v4 v) {
        v2f_v4 o = (v2f_v4)0;
        float4 u_xlat0;
        float4 u_xlat1;
        float u_xlat6;
    
        u_xlat0.xyz = v.in_POSITION0.yyy * transpose(unity_ObjectToWorld)[1].xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[0].xyz * v.in_POSITION0.xxx + u_xlat0.xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[2].xyz * v.in_POSITION0.zzz + u_xlat0.xyz;
        u_xlat0.xyz = u_xlat0.xyz + transpose(unity_ObjectToWorld)[3].xyz;
        u_xlat1 = u_xlat0.yyyy * transpose(unity_MatrixVP)[1];
        u_xlat1 = transpose(unity_MatrixVP)[0] * u_xlat0.xxxx + u_xlat1;
        u_xlat1 = transpose(unity_MatrixVP)[2] * u_xlat0.zzzz + u_xlat1;
        o.pos = u_xlat1 + transpose(unity_MatrixVP)[3];
        u_xlat1.x = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[0].xyz);
        u_xlat1.y = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[1].xyz);
        u_xlat1.z = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[2].xyz);
        u_xlat6 = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat6 = max(u_xlat6, 1.17549435e-38);
        u_xlat6 = rsqrt(u_xlat6);
        o.vs_NORMAL0.xyz = ((float3)(u_xlat6)) * u_xlat1.xyz;
        o.vs_TEXCOORD0.xyz = u_xlat0.xyz;
        o.vs_TEXCOORD0.w = 0.0;
        o.vs_TEXCOORD1.xy = v.in_TEXCOORD0.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
        o.vs_TEXCOORD1.zw = v.in_TEXCOORD0.xy;
        u_xlat1.xyz = u_xlat0.yyy * transpose(_MainLightWorldToShadow[0])[1].xyz;
        u_xlat0.xyw = transpose(_MainLightWorldToShadow[0])[0].xyz * u_xlat0.xxx + u_xlat1.xyz;
        u_xlat0.xyz = transpose(_MainLightWorldToShadow[0])[2].xyz * u_xlat0.zzz + u_xlat0.xyw;
        o.vs_TEXCOORD5.xyz = u_xlat0.xyz + transpose(_MainLightWorldToShadow[0])[3].xyz;
        o.vs_TEXCOORD5.w = 0.0;
        return o;
    
        return o;
    }
    float4 frag_v4(v2f_v4 i, float vface : VFACE) : SV_Target {
        float4 SV_Target0 = 0;
        float4 u_xlat0;
        float4 u_xlat16_0;
        bool u_xlatb0;
        float4 u_xlat1;
        float4 u_xlat16_1;
        float3 u_xlat16_2;
        float3 u_xlat16_3;
        float u_xlat4;
        bool2 u_xlatb4;
        float3 u_xlat16_5;
        float3 u_xlat16_6;
        float u_xlat7;
        int u_xlati7;
        bool u_xlatb7;
        float u_xlat16_8;
        float3 u_xlat16_9;
        float u_xlat16_16;
        float u_xlat16_23;
    
        float3 txVec0 = float3(i.vs_TEXCOORD5.xy, i.vs_TEXCOORD5.z);
        u_xlat16_0.x = UNITY_SAMPLE_SHADOW(_MainLightShadowmapTexture, txVec0);
        u_xlat16_1.x = (-_MainLightShadowParams.x) + 1.0;
        u_xlat16_1.x = u_xlat16_0.x * _MainLightShadowParams.x + u_xlat16_1.x;
        u_xlatb0 = 0.0>=i.vs_TEXCOORD5.z;
        u_xlatb7 = i.vs_TEXCOORD5.z>=1.0;
        u_xlatb0 = u_xlatb7 || u_xlatb0;
        u_xlat16_1.x = (u_xlatb0) ? 1.0 : u_xlat16_1.x;
        u_xlat16_8 = (-u_xlat16_1.x) + 1.0;
        u_xlat0.xyz = i.vs_TEXCOORD0.xyz + (-_WorldSpaceCameraPos.xyz);
        u_xlat0.x = dot(u_xlat0.xyz, u_xlat0.xyz);
        u_xlat0.x = u_xlat0.x * _MainLightShadowParams.z + _MainLightShadowParams.w;
        u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
        u_xlat16_1.x = u_xlat0.x * u_xlat16_8 + u_xlat16_1.x;
        u_xlat0.x = u_xlat16_1.x * unity_LightData.z;
        u_xlat7 = dot(i.vs_NORMAL0.xyz, i.vs_NORMAL0.xyz);
        u_xlat7 = rsqrt(u_xlat7);
        u_xlat1 = ((float4)(u_xlat7)) * i.vs_NORMAL0.xyzz;
        u_xlat7 = (((vface > 0) ? 0xffffffffu : ((uint)(0))) != ((uint)(0))) ? 1.0 : -1.0;
        u_xlat1 = ((float4)(u_xlat7)) * u_xlat1;
        u_xlati7 = ((int)(((uint)(_MainLightLayerMask & ((uint)(asuint(unity_RenderingLayer.x)))))));
        u_xlat16_2.xyz = (((int)(u_xlati7)) != 0) ? _MainLightPosition.xyz : float3(0.0, 1.0, 0.0);
        u_xlat16_3.xyz = (((int)(u_xlati7)) != 0) ? _MainLightColor.xyz : float3(0.0, 0.0, 0.0);
        u_xlat7 = dot(u_xlat1.xyw, u_xlat16_2.xyz);
        u_xlat16_2.x = u_xlat7 * 0.5 + 0.5;
        u_xlat16_9.x = (-_RampSmoothing) * 0.5 + _RampThreshold;
        u_xlat16_2.x = (-u_xlat16_9.x) + u_xlat16_2.x;
        u_xlat16_16 = _RampSmoothing * 0.5 + _RampThreshold;
        u_xlat16_9.x = (-u_xlat16_9.x) + u_xlat16_16;
        u_xlat16_9.x = ((float)(1.0)) / u_xlat16_9.x;
        u_xlat16_2.x = u_xlat16_9.x * u_xlat16_2.x;
        u_xlat16_2.x = clamp(u_xlat16_2.x, 0.0, 1.0);
        u_xlat16_9.x = u_xlat16_2.x * -2.0 + 3.0;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_2.x;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_9.x;
        u_xlat16_2.x = u_xlat0.x * u_xlat16_2.x;
        u_xlat16_9.xyz = (-_SColor.xyz) + _HColor.xyz;
        u_xlat16_2.xyz = u_xlat16_2.xxx * u_xlat16_9.xyz + _SColor.xyz;
        u_xlat16_2.xyz = u_xlat16_3.xyz * u_xlat16_2.xyz;
        u_xlat16_0.xyz = tex2D(_BaseMap, (i.vs_TEXCOORD1.xy).xy).xyz;
        u_xlat16_3.xyz = u_xlat16_0.xyz * _BaseColor.xyz;
        u_xlat16_2.xyz = u_xlat16_2.xyz * u_xlat16_3.xyz;
        u_xlat0 = (-i.vs_TEXCOORD0.xyzz) + _WorldSpaceCameraPos.xyzz;
        u_xlat16_23 = dot(u_xlat0.xyw, u_xlat0.xyw);
        u_xlat4 = max(u_xlat16_23, 0.00100000005);
        u_xlat16_23 = rsqrt(u_xlat4);
        u_xlat16_0 = u_xlat0 * ((float4)(u_xlat16_23));
        u_xlatb4.xy = ((float4(0.0, 0.0, 0.0, 0.0)) < (float4(_IndirectIntensity, _SingleIndirectColor, _IndirectIntensity, _IndirectIntensity))).xy;
        u_xlat0 = (u_xlatb4.y) ? u_xlat16_0.xywz : u_xlat1.xywz;
        u_xlat16_23 = u_xlat0.y * u_xlat0.y;
        u_xlat16_23 = u_xlat0.x * u_xlat0.x + (-u_xlat16_23);
        u_xlat16_1 = u_xlat0.yzwx * u_xlat0.xywz;
        u_xlat16_5.x = dot(unity_SHBr, u_xlat16_1);
        u_xlat16_5.y = dot(unity_SHBg, u_xlat16_1);
        u_xlat16_5.z = dot(unity_SHBb, u_xlat16_1);
        u_xlat16_5.xyz = unity_SHC.xyz * ((float3)(u_xlat16_23)) + u_xlat16_5.xyz;
        u_xlat0.w = 1.0;
        u_xlat16_6.x = dot(unity_SHAr, u_xlat0);
        u_xlat16_6.y = dot(unity_SHAg, u_xlat0);
        u_xlat16_6.z = dot(unity_SHAb, u_xlat0);
        u_xlat16_5.xyz = u_xlat16_5.xyz + u_xlat16_6.xyz;
        u_xlat16_3.xyz = u_xlat16_3.xyz * u_xlat16_5.xyz;
        u_xlat16_3.xyz = u_xlat16_3.xyz * ((float3)(float3(_IndirectIntensity, _IndirectIntensity, _IndirectIntensity))) + u_xlat16_2.xyz;
        SV_Target0.xyz = (u_xlatb4.x) ? u_xlat16_3.xyz : u_xlat16_2.xyz;
        SV_Target0.w = 1.0;
        return SV_Target0;
    
        return SV_Target0;
    }
            #endif
            // ---- v5: s0p0_UniversalForward_Vertex_GLES3_71.glsl  |  keyword material: TCP2_REFLECTIONS_FRESNEL TCP2_RIM_LIGHTING_LIGHTMASK TCP2_SHADOW_LIGHT_COLOR _ALPHAPREMULTIPLY_ON
            #if VTAG_ID == 5
            struct appdata_v5 {
        float4 in_POSITION0 : POSITION;
        float3 in_NORMAL0 : NORMAL;
        float4 in_TEXCOORD0 : TEXCOORD0;
    };
    struct v2f_v5 {
        float4 pos : SV_POSITION;
        float3 vs_NORMAL0 : TEXCOORD0;
        float4 vs_TEXCOORD0 : TEXCOORD1;
        float4 vs_TEXCOORD1 : TEXCOORD2;
        float4 vs_TEXCOORD5 : TEXCOORD3;
    };
    v2f_v5 vert_v5(appdata_v5 v) {
        v2f_v5 o = (v2f_v5)0;
        float4 u_xlat0;
        float4 u_xlat1;
        float u_xlat6;
    
        u_xlat0.xyz = v.in_POSITION0.yyy * transpose(unity_ObjectToWorld)[1].xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[0].xyz * v.in_POSITION0.xxx + u_xlat0.xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[2].xyz * v.in_POSITION0.zzz + u_xlat0.xyz;
        u_xlat0.xyz = u_xlat0.xyz + transpose(unity_ObjectToWorld)[3].xyz;
        u_xlat1 = u_xlat0.yyyy * transpose(unity_MatrixVP)[1];
        u_xlat1 = transpose(unity_MatrixVP)[0] * u_xlat0.xxxx + u_xlat1;
        u_xlat1 = transpose(unity_MatrixVP)[2] * u_xlat0.zzzz + u_xlat1;
        o.pos = u_xlat1 + transpose(unity_MatrixVP)[3];
        u_xlat1.x = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[0].xyz);
        u_xlat1.y = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[1].xyz);
        u_xlat1.z = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[2].xyz);
        u_xlat6 = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat6 = max(u_xlat6, 1.17549435e-38);
        u_xlat6 = rsqrt(u_xlat6);
        o.vs_NORMAL0.xyz = ((float3)(u_xlat6)) * u_xlat1.xyz;
        o.vs_TEXCOORD0.xyz = u_xlat0.xyz;
        o.vs_TEXCOORD0.w = 0.0;
        o.vs_TEXCOORD1.xy = v.in_TEXCOORD0.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
        o.vs_TEXCOORD1.zw = v.in_TEXCOORD0.xy;
        u_xlat1.xyz = u_xlat0.yyy * transpose(_MainLightWorldToShadow[0])[1].xyz;
        u_xlat0.xyw = transpose(_MainLightWorldToShadow[0])[0].xyz * u_xlat0.xxx + u_xlat1.xyz;
        u_xlat0.xyz = transpose(_MainLightWorldToShadow[0])[2].xyz * u_xlat0.zzz + u_xlat0.xyw;
        o.vs_TEXCOORD5.xyz = u_xlat0.xyz + transpose(_MainLightWorldToShadow[0])[3].xyz;
        o.vs_TEXCOORD5.w = 0.0;
        return o;
    
        return o;
    }
    float4 frag_v5(v2f_v5 i, float vface : VFACE) : SV_Target {
        float4 SV_Target0 = 0;
        float3 u_xlat0;
        float4 u_xlat16_0;
        bool u_xlatb0;
        float4 u_xlat1;
        float u_xlat16_1;
        float3 u_xlat16_2;
        float4 u_xlat3;
        float4 u_xlat16_3;
        float u_xlat4;
        bool2 u_xlatb4;
        float3 u_xlat16_5;
        float3 u_xlat16_6;
        float u_xlat7;
        int u_xlati7;
        bool u_xlatb7;
        float u_xlat16_8;
        float3 u_xlat16_9;
        float u_xlat16_16;
        float u_xlat16_23;
    
        float3 txVec0 = float3(i.vs_TEXCOORD5.xy, i.vs_TEXCOORD5.z);
        u_xlat16_0.x = UNITY_SAMPLE_SHADOW(_MainLightShadowmapTexture, txVec0);
        u_xlat16_1 = (-_MainLightShadowParams.x) + 1.0;
        u_xlat16_1 = u_xlat16_0.x * _MainLightShadowParams.x + u_xlat16_1;
        u_xlatb0 = 0.0>=i.vs_TEXCOORD5.z;
        u_xlatb7 = i.vs_TEXCOORD5.z>=1.0;
        u_xlatb0 = u_xlatb7 || u_xlatb0;
        u_xlat16_1 = (u_xlatb0) ? 1.0 : u_xlat16_1;
        u_xlat16_8 = (-u_xlat16_1) + 1.0;
        u_xlat0.xyz = i.vs_TEXCOORD0.xyz + (-_WorldSpaceCameraPos.xyz);
        u_xlat0.x = dot(u_xlat0.xyz, u_xlat0.xyz);
        u_xlat0.x = u_xlat0.x * _MainLightShadowParams.z + _MainLightShadowParams.w;
        u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
        u_xlat16_1 = u_xlat0.x * u_xlat16_8 + u_xlat16_1;
        u_xlat0.x = u_xlat16_1 * unity_LightData.z;
        u_xlat7 = dot(i.vs_NORMAL0.xyz, i.vs_NORMAL0.xyz);
        u_xlat7 = rsqrt(u_xlat7);
        u_xlat1 = ((float4)(u_xlat7)) * i.vs_NORMAL0.xyzz;
        u_xlat7 = (((vface > 0) ? 0xffffffffu : ((uint)(0))) != ((uint)(0))) ? 1.0 : -1.0;
        u_xlat1 = ((float4)(u_xlat7)) * u_xlat1;
        u_xlati7 = ((int)(((uint)(_MainLightLayerMask & ((uint)(asuint(unity_RenderingLayer.x)))))));
        u_xlat16_2.xyz = (((int)(u_xlati7)) != 0) ? _MainLightPosition.xyz : float3(0.0, 1.0, 0.0);
        u_xlat16_3.xyz = (((int)(u_xlati7)) != 0) ? _MainLightColor.xyz : float3(0.0, 0.0, 0.0);
        u_xlat7 = dot(u_xlat1.xyw, u_xlat16_2.xyz);
        u_xlat16_2.x = u_xlat7 * 0.5 + 0.5;
        u_xlat16_9.x = (-_RampSmoothing) * 0.5 + _RampThreshold;
        u_xlat16_2.x = (-u_xlat16_9.x) + u_xlat16_2.x;
        u_xlat16_16 = _RampSmoothing * 0.5 + _RampThreshold;
        u_xlat16_9.x = (-u_xlat16_9.x) + u_xlat16_16;
        u_xlat16_9.x = ((float)(1.0)) / u_xlat16_9.x;
        u_xlat16_2.x = u_xlat16_9.x * u_xlat16_2.x;
        u_xlat16_2.x = clamp(u_xlat16_2.x, 0.0, 1.0);
        u_xlat16_9.x = u_xlat16_2.x * -2.0 + 3.0;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_2.x;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_9.x;
        u_xlat16_2.x = u_xlat0.x * u_xlat16_2.x;
        u_xlat16_9.xyz = (-_SColor.xyz) + _HColor.xyz;
        u_xlat16_2.xyz = u_xlat16_2.xxx * u_xlat16_9.xyz + _SColor.xyz;
        u_xlat16_2.xyz = u_xlat16_3.xyz * u_xlat16_2.xyz;
        u_xlat16_0 = tex2D(_BaseMap, (i.vs_TEXCOORD1.xy).xy);
        u_xlat16_0 = u_xlat16_0 * _BaseColor;
        u_xlat16_2.xyz = u_xlat16_2.xyz * u_xlat16_0.xyz;
        u_xlat3 = (-i.vs_TEXCOORD0.xyzz) + _WorldSpaceCameraPos.xyzz;
        u_xlat16_23 = dot(u_xlat3.xyw, u_xlat3.xyw);
        u_xlat4 = max(u_xlat16_23, 0.00100000005);
        u_xlat16_23 = rsqrt(u_xlat4);
        u_xlat16_3 = ((float4)(u_xlat16_23)) * u_xlat3;
        u_xlatb4.xy = ((float4(0.0, 0.0, 0.0, 0.0)) < (float4(_IndirectIntensity, _SingleIndirectColor, _IndirectIntensity, _IndirectIntensity))).xy;
        u_xlat1 = (u_xlatb4.y) ? u_xlat16_3.xywz : u_xlat1.xywz;
        u_xlat16_23 = u_xlat1.y * u_xlat1.y;
        u_xlat16_23 = u_xlat1.x * u_xlat1.x + (-u_xlat16_23);
        u_xlat16_3 = u_xlat1.yzwx * u_xlat1.xywz;
        u_xlat16_5.x = dot(unity_SHBr, u_xlat16_3);
        u_xlat16_5.y = dot(unity_SHBg, u_xlat16_3);
        u_xlat16_5.z = dot(unity_SHBb, u_xlat16_3);
        u_xlat16_5.xyz = unity_SHC.xyz * ((float3)(u_xlat16_23)) + u_xlat16_5.xyz;
        u_xlat1.w = 1.0;
        u_xlat16_6.x = dot(unity_SHAr, u_xlat1);
        u_xlat16_6.y = dot(unity_SHAg, u_xlat1);
        u_xlat16_6.z = dot(unity_SHAb, u_xlat1);
        u_xlat16_5.xyz = u_xlat16_5.xyz + u_xlat16_6.xyz;
        u_xlat16_5.xyz = u_xlat16_0.xyz * u_xlat16_5.xyz;
        u_xlat16_5.xyz = u_xlat16_5.xyz * ((float3)(float3(_IndirectIntensity, _IndirectIntensity, _IndirectIntensity))) + u_xlat16_2.xyz;
        u_xlat16_2.xyz = (u_xlatb4.x) ? u_xlat16_5.xyz : u_xlat16_2.xyz;
        SV_Target0.xyz = u_xlat16_0.www * u_xlat16_2.xyz;
        SV_Target0.w = u_xlat16_0.w;
        return SV_Target0;
    
        return SV_Target0;
    }
            #endif
            // ---- v6: s0p0_UniversalForward_Vertex_GLES3_64.glsl  |  keyword material: (không keyword)
            #if VTAG_ID == 6
            struct appdata_v6 {
        float4 in_POSITION0 : POSITION;
        float3 in_NORMAL0 : NORMAL;
        float4 in_TEXCOORD0 : TEXCOORD0;
    };
    struct v2f_v6 {
        float4 pos : SV_POSITION;
        float3 vs_NORMAL0 : TEXCOORD0;
        float4 vs_TEXCOORD0 : TEXCOORD1;
        float4 vs_TEXCOORD1 : TEXCOORD2;
        float4 vs_TEXCOORD5 : TEXCOORD3;
    };
    v2f_v6 vert_v6(appdata_v6 v) {
        v2f_v6 o = (v2f_v6)0;
        float4 u_xlat0;
        float4 u_xlat1;
        float u_xlat6;
    
        u_xlat0.xyz = v.in_POSITION0.yyy * transpose(unity_ObjectToWorld)[1].xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[0].xyz * v.in_POSITION0.xxx + u_xlat0.xyz;
        u_xlat0.xyz = transpose(unity_ObjectToWorld)[2].xyz * v.in_POSITION0.zzz + u_xlat0.xyz;
        u_xlat0.xyz = u_xlat0.xyz + transpose(unity_ObjectToWorld)[3].xyz;
        u_xlat1 = u_xlat0.yyyy * transpose(unity_MatrixVP)[1];
        u_xlat1 = transpose(unity_MatrixVP)[0] * u_xlat0.xxxx + u_xlat1;
        u_xlat1 = transpose(unity_MatrixVP)[2] * u_xlat0.zzzz + u_xlat1;
        o.pos = u_xlat1 + transpose(unity_MatrixVP)[3];
        u_xlat1.x = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[0].xyz);
        u_xlat1.y = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[1].xyz);
        u_xlat1.z = dot(v.in_NORMAL0.xyz, transpose(unity_WorldToObject)[2].xyz);
        u_xlat6 = dot(u_xlat1.xyz, u_xlat1.xyz);
        u_xlat6 = max(u_xlat6, 1.17549435e-38);
        u_xlat6 = rsqrt(u_xlat6);
        o.vs_NORMAL0.xyz = ((float3)(u_xlat6)) * u_xlat1.xyz;
        o.vs_TEXCOORD0.xyz = u_xlat0.xyz;
        o.vs_TEXCOORD0.w = 0.0;
        o.vs_TEXCOORD1.xy = v.in_TEXCOORD0.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
        o.vs_TEXCOORD1.zw = v.in_TEXCOORD0.xy;
        u_xlat1.xyz = u_xlat0.yyy * transpose(_MainLightWorldToShadow[0])[1].xyz;
        u_xlat0.xyw = transpose(_MainLightWorldToShadow[0])[0].xyz * u_xlat0.xxx + u_xlat1.xyz;
        u_xlat0.xyz = transpose(_MainLightWorldToShadow[0])[2].xyz * u_xlat0.zzz + u_xlat0.xyw;
        o.vs_TEXCOORD5.xyz = u_xlat0.xyz + transpose(_MainLightWorldToShadow[0])[3].xyz;
        o.vs_TEXCOORD5.w = 0.0;
        return o;
    
        return o;
    }
    float4 frag_v6(v2f_v6 i, float vface : VFACE) : SV_Target {
        float4 SV_Target0 = 0;
        float4 u_xlat0;
        float4 u_xlat16_0;
        bool u_xlatb0;
        float4 u_xlat1;
        float4 u_xlat16_1;
        float3 u_xlat16_2;
        float3 u_xlat16_3;
        float u_xlat4;
        bool2 u_xlatb4;
        float3 u_xlat16_5;
        float3 u_xlat16_6;
        float u_xlat7;
        int u_xlati7;
        bool u_xlatb7;
        float u_xlat16_8;
        float3 u_xlat16_9;
        float u_xlat14;
        float u_xlat16_16;
        float u_xlat16_23;
    
        float3 txVec0 = float3(i.vs_TEXCOORD5.xy, i.vs_TEXCOORD5.z);
        u_xlat16_0.x = UNITY_SAMPLE_SHADOW(_MainLightShadowmapTexture, txVec0);
        u_xlat16_1.x = (-_MainLightShadowParams.x) + 1.0;
        u_xlat16_1.x = u_xlat16_0.x * _MainLightShadowParams.x + u_xlat16_1.x;
        u_xlatb0 = 0.0>=i.vs_TEXCOORD5.z;
        u_xlatb7 = i.vs_TEXCOORD5.z>=1.0;
        u_xlatb0 = u_xlatb7 || u_xlatb0;
        u_xlat16_1.x = (u_xlatb0) ? 1.0 : u_xlat16_1.x;
        u_xlat16_8 = (-u_xlat16_1.x) + 1.0;
        u_xlat0.xyz = i.vs_TEXCOORD0.xyz + (-_WorldSpaceCameraPos.xyz);
        u_xlat0.x = dot(u_xlat0.xyz, u_xlat0.xyz);
        u_xlat0.x = u_xlat0.x * _MainLightShadowParams.z + _MainLightShadowParams.w;
        u_xlat0.x = clamp(u_xlat0.x, 0.0, 1.0);
        u_xlat16_1.x = u_xlat0.x * u_xlat16_8 + u_xlat16_1.x;
        u_xlat0.x = u_xlat16_1.x * unity_LightData.z;
        u_xlat7 = dot(i.vs_NORMAL0.xyz, i.vs_NORMAL0.xyz);
        u_xlat7 = rsqrt(u_xlat7);
        u_xlat1 = ((float4)(u_xlat7)) * i.vs_NORMAL0.xyzz;
        u_xlat7 = (((vface > 0) ? 0xffffffffu : ((uint)(0))) != ((uint)(0))) ? 1.0 : -1.0;
        u_xlat1 = ((float4)(u_xlat7)) * u_xlat1;
        u_xlati7 = ((int)(((uint)(_MainLightLayerMask & ((uint)(asuint(unity_RenderingLayer.x)))))));
        u_xlat16_2.xyz = (((int)(u_xlati7)) != 0) ? _MainLightPosition.xyz : float3(0.0, 1.0, 0.0);
        u_xlat14 = dot(u_xlat1.xyw, u_xlat16_2.xyz);
        u_xlat16_2.x = u_xlat14 * 0.5 + 0.5;
        u_xlat16_9.x = (-_RampSmoothing) * 0.5 + _RampThreshold;
        u_xlat16_2.x = (-u_xlat16_9.x) + u_xlat16_2.x;
        u_xlat16_16 = _RampSmoothing * 0.5 + _RampThreshold;
        u_xlat16_9.x = (-u_xlat16_9.x) + u_xlat16_16;
        u_xlat16_9.x = ((float)(1.0)) / u_xlat16_9.x;
        u_xlat16_2.x = u_xlat16_9.x * u_xlat16_2.x;
        u_xlat16_2.x = clamp(u_xlat16_2.x, 0.0, 1.0);
        u_xlat16_9.x = u_xlat16_2.x * -2.0 + 3.0;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_2.x;
        u_xlat16_2.x = u_xlat16_2.x * u_xlat16_9.x;
        u_xlat16_2.x = u_xlat0.x * u_xlat16_2.x;
        u_xlat0.xzw = _MainLightColor.xyz * _HColor.xyz;
        u_xlat16_9.xyz = (((int)(u_xlati7)) != 0) ? u_xlat0.xzw : float3(0.0, 0.0, 0.0);
        u_xlat16_9.xyz = u_xlat16_9.xyz + (-_SColor.xyz);
        u_xlat16_2.xyz = u_xlat16_2.xxx * u_xlat16_9.xyz + _SColor.xyz;
        u_xlat16_0.xyz = tex2D(_BaseMap, (i.vs_TEXCOORD1.xy).xy).xyz;
        u_xlat16_3.xyz = u_xlat16_0.xyz * _BaseColor.xyz;
        u_xlat16_2.xyz = u_xlat16_2.xyz * u_xlat16_3.xyz;
        u_xlat0 = (-i.vs_TEXCOORD0.xyzz) + _WorldSpaceCameraPos.xyzz;
        u_xlat16_23 = dot(u_xlat0.xyw, u_xlat0.xyw);
        u_xlat4 = max(u_xlat16_23, 0.00100000005);
        u_xlat16_23 = rsqrt(u_xlat4);
        u_xlat16_0 = u_xlat0 * ((float4)(u_xlat16_23));
        u_xlatb4.xy = ((float4(0.0, 0.0, 0.0, 0.0)) < (float4(_IndirectIntensity, _SingleIndirectColor, _IndirectIntensity, _IndirectIntensity))).xy;
        u_xlat0 = (u_xlatb4.y) ? u_xlat16_0.xywz : u_xlat1.xywz;
        u_xlat16_23 = u_xlat0.y * u_xlat0.y;
        u_xlat16_23 = u_xlat0.x * u_xlat0.x + (-u_xlat16_23);
        u_xlat16_1 = u_xlat0.yzwx * u_xlat0.xywz;
        u_xlat16_5.x = dot(unity_SHBr, u_xlat16_1);
        u_xlat16_5.y = dot(unity_SHBg, u_xlat16_1);
        u_xlat16_5.z = dot(unity_SHBb, u_xlat16_1);
        u_xlat16_5.xyz = unity_SHC.xyz * ((float3)(u_xlat16_23)) + u_xlat16_5.xyz;
        u_xlat0.w = 1.0;
        u_xlat16_6.x = dot(unity_SHAr, u_xlat0);
        u_xlat16_6.y = dot(unity_SHAg, u_xlat0);
        u_xlat16_6.z = dot(unity_SHAb, u_xlat0);
        u_xlat16_5.xyz = u_xlat16_5.xyz + u_xlat16_6.xyz;
        u_xlat16_3.xyz = u_xlat16_3.xyz * u_xlat16_5.xyz;
        u_xlat16_3.xyz = u_xlat16_3.xyz * ((float3)(float3(_IndirectIntensity, _IndirectIntensity, _IndirectIntensity))) + u_xlat16_2.xyz;
        SV_Target0.xyz = (u_xlatb4.x) ? u_xlat16_3.xyz : u_xlat16_2.xyz;
        SV_Target0.w = 1.0;
        return SV_Target0;
    
        return SV_Target0;
    }
            #endif
            #define BB_CAT2(a, b) a##b
            #define BB_CAT(a, b) BB_CAT2(a, b)
            BB_CAT(v2f_, VTAG) vert_entry(BB_CAT(appdata_, VTAG) v) { return BB_CAT(vert_, VTAG)(v); }
            float4 frag_entry(BB_CAT(v2f_, VTAG) i, float vface : VFACE) : SV_Target { return BB_CAT(frag_, VTAG)(i, vface); }
            ENDCG
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]
        
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]
        
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
        
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}