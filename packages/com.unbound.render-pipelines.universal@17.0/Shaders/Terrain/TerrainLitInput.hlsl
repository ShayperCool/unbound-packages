#ifndef UNBOUND_URP_TERRAIN_LIT_INPUT_INCLUDED
#define UNBOUND_URP_TERRAIN_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

TEXTURE2D(_Control);         SAMPLER(sampler_Control);
TEXTURE2D(_Splat0);          SAMPLER(sampler_Splat0);
TEXTURE2D(_Splat1);          SAMPLER(sampler_Splat1);
TEXTURE2D(_Splat2);          SAMPLER(sampler_Splat2);
TEXTURE2D(_Splat3);          SAMPLER(sampler_Splat3);

TEXTURE2D(_Normal0);         SAMPLER(sampler_Normal0);
TEXTURE2D(_Normal1);         SAMPLER(sampler_Normal1);
TEXTURE2D(_Normal2);         SAMPLER(sampler_Normal2);
TEXTURE2D(_Normal3);         SAMPLER(sampler_Normal3);

TEXTURE2D(_Mask0);           SAMPLER(sampler_Mask0);
TEXTURE2D(_Mask1);           SAMPLER(sampler_Mask1);
TEXTURE2D(_Mask2);           SAMPLER(sampler_Mask2);
TEXTURE2D(_Mask3);           SAMPLER(sampler_Mask3);

TEXTURE2D(_TerrainHolesTexture);      SAMPLER(sampler_TerrainHolesTexture);
TEXTURE2D(_TerrainHeightmapTexture);  SAMPLER(sampler_TerrainHeightmapTexture);
TEXTURE2D(_TerrainNormalmapTexture);  SAMPLER(sampler_TerrainNormalmapTexture);

CBUFFER_START(UnityPerMaterial)
    float4 _Control_ST;
    float4 _Splat0_ST;
    float4 _Splat1_ST;
    float4 _Splat2_ST;
    float4 _Splat3_ST;
    float4 _TerrainHeightmapRecipSize;
    float4 _TerrainHeightmapScale;
    half4 _DiffuseRemapScale0;
    half4 _DiffuseRemapScale1;
    half4 _DiffuseRemapScale2;
    half4 _DiffuseRemapScale3;
    half4 _MaskMapRemapOffset0;
    half4 _MaskMapRemapOffset1;
    half4 _MaskMapRemapOffset2;
    half4 _MaskMapRemapOffset3;
    half4 _MaskMapRemapScale0;
    half4 _MaskMapRemapScale1;
    half4 _MaskMapRemapScale2;
    half4 _MaskMapRemapScale3;
    half _Metallic0;
    half _Metallic1;
    half _Metallic2;
    half _Metallic3;
    half _Smoothness0;
    half _Smoothness1;
    half _Smoothness2;
    half _Smoothness3;
    half _NormalScale0;
    half _NormalScale1;
    half _NormalScale2;
    half _NormalScale3;
    half _LayerHasMask0;
    half _LayerHasMask1;
    half _LayerHasMask2;
    half _LayerHasMask3;
    half _EnableHeightBlend;
    half _HeightTransition;
    half _NumLayersCount;
    half4 _BaseColor;
CBUFFER_END

#if defined(INSTANCING_ON) && defined(UNBOUND_GPU_INSTANCING_BATCH)
    #define UNBOUND_TERRAIN_GPU_INSTANCING 1
    #ifndef UNITY_INSTANCING_ENABLED
        #define UNITY_INSTANCING_ENABLED
        #define UNBOUND_TERRAIN_MANUAL_INSTANCE_ID 1
        static uint unity_InstanceID;
        cbuffer UnityDrawCallInfo
        {
            int unity_BaseInstanceID;
            int unity_InstanceCount;
        };
    #endif
    #ifdef UNITY_FORCE_MAX_INSTANCE_COUNT
        #define UNBOUND_TERRAIN_ARRAY_SIZE UNITY_FORCE_MAX_INSTANCE_COUNT
    #else
        #define UNBOUND_TERRAIN_ARRAY_SIZE 64
    #endif
    cbuffer UnityInstancing_Terrain
    {
        struct _type_Terrain
        {
            float4 _TerrainPatchInstanceData;
        } TerrainArray[UNBOUND_TERRAIN_ARRAY_SIZE];
    };
#elif defined(INSTANCING_ON)
    #ifndef UNITY_INSTANCING_ENABLED
        #define UNITY_INSTANCING_ENABLED
    #endif
    float4 _TerrainPatchInstanceData;
#endif

float UnpackTerrainHeightmap(float4 height)
{
    #if defined(SHADER_API_VULKAN) || defined(SHADER_API_GLES) || defined(SHADER_API_GLES3)
        return (height.r + height.g * 256.0) / 257.0;
    #else
        return height.r;
    #endif
}

void ApplyTerrainInstancingVertex(inout float3 positionOS, inout float3 normalOS, inout float2 texcoord, uint instanceID)
{
    #if defined(INSTANCING_ON)
        #if defined(UNBOUND_TERRAIN_GPU_INSTANCING)
            #if defined(UNBOUND_TERRAIN_MANUAL_INSTANCE_ID)
                unity_InstanceID = instanceID + (uint)unity_BaseInstanceID;
            #endif
            float4 patchData = TerrainArray[unity_InstanceID]._TerrainPatchInstanceData;
        #else
            float4 patchData = _TerrainPatchInstanceData;
        #endif
        // Only apply procedural terrain heightmap displacement when patch instance data & heightmap scale are valid
        if (patchData.z > 0.0 && _TerrainHeightmapScale.x > 0.0 && _TerrainHeightmapScale.z > 0.0)
        {
            // TerrainPatches.InstancedPatchMesh stores 0..16 cell coords in positionOS.xy (z == 0);
            // also handle any XZ-plane instanced patch mesh where y == 0 and z != 0.
            float2 patchCoord = (abs(positionOS.y) < 1e-5 && abs(positionOS.z) > 1e-5) ? positionOS.xz : positionOS.xy;
            float2 gridCoord = (patchCoord + patchData.xy) * patchData.z;
            texcoord = gridCoord * _TerrainHeightmapRecipSize.zw;
            float2 hmUV = (gridCoord + 0.5) * _TerrainHeightmapRecipSize.xy;
            float4 rawSample = SAMPLE_TEXTURE2D_LOD(_TerrainHeightmapTexture, sampler_TerrainHeightmapTexture, hmUV, 0);
            float rawH = UnpackTerrainHeightmap(rawSample);
            positionOS.xz = gridCoord * _TerrainHeightmapScale.xz;
            positionOS.y = rawH * _TerrainHeightmapScale.y;
            #if defined(_TERRAIN_INSTANCED_PERPIXEL_NORMAL)
                normalOS = float3(0.0, 1.0, 0.0);
            #else
                float3 n = SAMPLE_TEXTURE2D_LOD(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, hmUV, 0).xyz * 2.0 - 1.0;
                normalOS = SafeNormalize(n);
            #endif
        }
    #endif
}

#endif
