#ifndef UNBOUND_URP_UNITY_INPUT_INCLUDED
#define UNBOUND_URP_UNITY_INPUT_INCLUDED

// Clean-room Unbound Universal RP built-in uniform definitions.
float4x4 unity_ObjectToWorld;
float4x4 unity_WorldToObject;
float4x4 unity_MatrixPreviousM;
float4x4 unity_MatrixPreviousMI;
float4x4 unity_MatrixV;
float4x4 unity_MatrixInvV;
float4x4 unity_WorldToCamera;
float4x4 unity_CameraToWorld;
float4x4 unity_MatrixVP;
float4x4 glstate_matrix_projection;
float4x4 unity_MatrixInvP;
float4x4 unity_MatrixInvVP;
float4x4 _NonJitteredViewProjMatrix;
float4x4 _PrevViewProjMatrix;

#ifndef UNITY_MATRIX_M
#define UNITY_MATRIX_M      unity_ObjectToWorld
#endif
#ifndef UNITY_MATRIX_I_M
#define UNITY_MATRIX_I_M    unity_WorldToObject
#endif
#ifndef UNITY_MATRIX_V
#define UNITY_MATRIX_V      unity_MatrixV
#endif
#ifndef UNITY_MATRIX_I_V
#define UNITY_MATRIX_I_V    unity_MatrixInvV
#endif
#ifndef UNITY_MATRIX_P
#define UNITY_MATRIX_P      glstate_matrix_projection
#endif
#ifndef UNITY_MATRIX_I_P
#define UNITY_MATRIX_I_P    unity_MatrixInvP
#endif
#ifndef UNITY_MATRIX_VP
#define UNITY_MATRIX_VP     unity_MatrixVP
#endif
#ifndef UNITY_MATRIX_I_VP
#define UNITY_MATRIX_I_VP   unity_MatrixInvVP
#endif
#ifndef UNITY_MATRIX_MVP
#define UNITY_MATRIX_MVP    mul(unity_MatrixVP, unity_ObjectToWorld)
#endif

#ifndef UNITY_PREV_MATRIX_M
#define UNITY_PREV_MATRIX_M   unity_MatrixPreviousM
#define UNITY_PREV_MATRIX_I_M unity_MatrixPreviousMI
#endif

float4 _Time;
float4 _SinTime;
float4 _CosTime;
float4 unity_DeltaTime;
float4 _TimeParameters;
float4 _LastTimeParameters;
float3 _WorldSpaceCameraPos;
float4 _ProjectionParams;
float4 _ScreenParams;
float4 _ZBufferParams;
float4 unity_OrthoParams;
float4 _ScaledScreenParams;
float4 _ScreenSize;
float4 _ScaleBiasRt;
float2 _GlobalMipBias;

float4 unity_FogParams;
float4 unity_FogColor;

half4 unity_AmbientSky;
half4 unity_AmbientEquator;
half4 unity_AmbientGround;
half4 _GlossyEnvironmentColor;
half4 _GlossyEnvironmentCubeMap_HDR;
half4 unity_IndirectSpecColor;

float4 unity_SHAr;
float4 unity_SHAg;
float4 unity_SHAb;
float4 unity_SHBr;
float4 unity_SHBg;
float4 unity_SHBb;
float4 unity_SHC;

float4 unity_LightmapST;
float4 unity_DynamicLightmapST;
half4 unity_Lightmap_HDR;
half4 unity_ProbesOcclusion;

half4 unity_SpecCube0_HDR;
float4 unity_SpecCube0_BoxMax;
float4 unity_SpecCube0_BoxMin;
float4 unity_SpecCube0_ProbePosition;
half4 unity_SpecCube1_HDR;
float4 unity_SpecCube1_BoxMax;
float4 unity_SpecCube1_BoxMin;
float4 unity_SpecCube1_ProbePosition;

float4 unity_WorldTransformParams;
float4 unity_LODFade;
float4 unity_RenderingLayer;
float4 unity_LightData;
float4 unity_LightIndices[2];

float4 _MainLightPosition;
half4 _MainLightColor;
half4 _MainLightOcclusionProbesChannel;
uint _MainLightLayerMask;
half4 _SubtractiveShadowColor;

#if defined(_FORWARD_PLUS)
    #define USE_FORWARD_PLUS 1
#else
    #define USE_FORWARD_PLUS 0
#endif

#if defined(SHADER_API_MOBILE)
    #define MAX_VISIBLE_LIGHTS 32
#else
    #define MAX_VISIBLE_LIGHTS 256
#endif

half4 _AdditionalLightsCount;
float4 _AdditionalLightsPosition[MAX_VISIBLE_LIGHTS];
half4 _AdditionalLightsColor[MAX_VISIBLE_LIGHTS];
half4 _AdditionalLightsAttenuation[MAX_VISIBLE_LIGHTS];
half4 _AdditionalLightsSpotDir[MAX_VISIBLE_LIGHTS];
half4 _AdditionalLightsOcclusionProbes[MAX_VISIBLE_LIGHTS];

TEXTURE2D(unity_Lightmap);        SAMPLER(samplerunity_Lightmap);
TEXTURE2D(unity_LightmapInd);     SAMPLER(samplerunity_LightmapInd);
TEXTURE2D(unity_ShadowMask);      SAMPLER(samplerunity_ShadowMask);
TEXTURECUBE(_GlossyEnvironmentCubeMap); SAMPLER(sampler_GlossyEnvironmentCubeMap);
TEXTURECUBE(unity_SpecCube0);     SAMPLER(samplerunity_SpecCube0);
TEXTURECUBE(unity_SpecCube1);     SAMPLER(samplerunity_SpecCube1);

TEXTURE2D(_ScreenSpaceOcclusionTexture); SAMPLER(sampler_ScreenSpaceOcclusionTexture);
half4 _AmbientOcclusionParam;

#endif
