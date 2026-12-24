#ifndef UNBOUND_URP_SG_VARYINGS_INCLUDED
#define UNBOUND_URP_SG_VARYINGS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#if !defined(ATTRIBUTES_NEED_NORMAL)
    #define UNBOUND_SG_HAS_NORMAL 0
#else
    #define UNBOUND_SG_HAS_NORMAL 1
#endif

#if defined(UNBOUND_URP_SHADERPASS_TEMPLATE) && !defined(HAVE_VFX_MODIFICATION) && !defined(UNBOUND_HAS_TEMPLATE_BUILD_VERTEX_DESCRIPTION_INPUTS)
VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    #if defined(VARYINGS_NEED_POSITION_WS) || defined(ATTRIBUTES_NEED_POSITION)
        output.ObjectSpacePosition = input.positionOS;
    #endif
    #if defined(ATTRIBUTES_NEED_NORMAL)
        output.ObjectSpaceNormal = input.normalOS;
        output.WorldSpaceNormal = TransformObjectToWorldNormal(input.normalOS);
    #endif
    #if defined(ATTRIBUTES_NEED_TANGENT)
        output.ObjectSpaceTangent = input.tangentOS.xyz;
        output.WorldSpaceTangent = TransformObjectToWorldDir(input.tangentOS.xyz);
        output.WorldSpaceBiTangent = cross(output.WorldSpaceNormal, output.WorldSpaceTangent) * input.tangentOS.w;
    #endif
    #if defined(ATTRIBUTES_NEED_TEXCOORD0)
        output.uv0 = input.uv0;
    #endif
    #if defined(ATTRIBUTES_NEED_TEXCOORD1)
        output.uv1 = input.uv1;
    #endif
    #if defined(ATTRIBUTES_NEED_TEXCOORD2)
        output.uv2 = input.uv2;
    #endif
    #if defined(ATTRIBUTES_NEED_TEXCOORD3)
        output.uv3 = input.uv3;
    #endif
    #if defined(ATTRIBUTES_NEED_COLOR)
        output.VertexColor = input.color;
    #endif

    return output;
}
#endif

#if defined(HAVE_VFX_MODIFICATION)
bool PrepareVFXModification(inout Attributes input, inout Varyings output, out AttributesElement element)
{
    ZERO_INITIALIZE(AttributesElement, element);
    #if defined(VFX_SUPPORTS_POSITIONS) || defined(VFX_USE_POSITION_CURRENT)
        if (!GetInterpolatorAndElementData(input, output, element))
        {
            output.positionCS = float4(0.0, 0.0, 0.0, 0.0);
            return false;
        }
        SetupVFXMatrices(element, output);
    #endif
    return true;
}
#endif

Varyings BuildVaryings(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    #if defined(HAVE_VFX_MODIFICATION)
        AttributesElement element;
        if (!PrepareVFXModification(input, output, element))
            return output;

        #if defined(HAVE_VERTEX_MODIFICATION)
            GraphProperties properties;
            ZERO_INITIALIZE(GraphProperties, properties);
            VertexDescription vd = BuildVertexDescription(input, element, properties);
            input.positionOS = vd.Position;
            #if defined(ATTRIBUTES_NEED_NORMAL)
                input.normalOS = vd.Normal;
            #endif
            #if defined(ATTRIBUTES_NEED_TANGENT)
                input.tangentOS.xyz = vd.Tangent;
            #endif
            #ifdef CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
                output = CustomInterpolatorPassThroughFunc(output, vd);
            #endif
        #endif
    #elif defined(HAVE_VERTEX_MODIFICATION) || defined(FEATURES_GRAPH_VERTEX)
        VertexDescriptionInputs vdIn = BuildVertexDescriptionInputs(input);
        VertexDescription vd = VertexDescriptionFunction(vdIn);
        input.positionOS = vd.Position;
        #if defined(ATTRIBUTES_NEED_NORMAL)
            input.normalOS = vd.Normal;
        #endif
        #if defined(ATTRIBUTES_NEED_TANGENT)
            input.tangentOS.xyz = vd.Tangent;
        #endif
        #ifdef CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
            output = CustomInterpolatorPassThroughFunc(output, vd);
        #endif
    #endif

    float3 posWS = TransformObjectToWorld(input.positionOS);
    output.positionCS = TransformWorldToHClip(posWS);

    #if defined(VARYINGS_NEED_POSITION_WS)
        output.positionWS = posWS;
    #endif
    #if defined(VARYINGS_NEED_NORMAL_WS)
        #if defined(ATTRIBUTES_NEED_NORMAL)
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
        #else
            output.normalWS = float3(0.0, 1.0, 0.0);
        #endif
    #endif
    #if defined(VARYINGS_NEED_TANGENT_WS)
        #if defined(ATTRIBUTES_NEED_TANGENT)
            float3 tDir = TransformObjectToWorldDir(input.tangentOS.xyz);
            float tLen2 = dot(tDir, tDir);
            if (tLen2 > 1e-8)
                output.tangentWS = float4(tDir * rsqrt(tLen2), input.tangentOS.w != 0.0 ? input.tangentOS.w : 1.0);
            else
            {
                #if defined(VARYINGS_NEED_NORMAL_WS)
                    float3 nRef = abs(output.normalWS.y) < 0.99 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
                    output.tangentWS = float4(normalize(cross(nRef, output.normalWS)), 1.0);
                #else
                    output.tangentWS = float4(1.0, 0.0, 0.0, 1.0);
                #endif
            }
        #else
            output.tangentWS = float4(1.0, 0.0, 0.0, 1.0);
        #endif
    #endif
    #if defined(VARYINGS_NEED_TEXCOORD0) && defined(ATTRIBUTES_NEED_TEXCOORD0)
        output.texCoord0 = input.uv0;
    #endif
    #if defined(VARYINGS_NEED_TEXCOORD1) && defined(ATTRIBUTES_NEED_TEXCOORD1)
        output.texCoord1 = input.uv1;
    #endif
    #if defined(VARYINGS_NEED_TEXCOORD2) && defined(ATTRIBUTES_NEED_TEXCOORD2)
        output.texCoord2 = input.uv2;
    #endif
    #if defined(VARYINGS_NEED_TEXCOORD3) && defined(ATTRIBUTES_NEED_TEXCOORD3)
        output.texCoord3 = input.uv3;
    #endif
    #if defined(VARYINGS_NEED_COLOR) && defined(ATTRIBUTES_NEED_COLOR)
        output.color = input.color;
    #endif
    #if defined(VARYINGS_NEED_SCREENPOSITION)
        float4 sp = output.positionCS * 0.5;
        output.screenPosition.xy = float2(sp.x, sp.y * _ProjectionParams.x) + sp.w;
        output.screenPosition.zw = output.positionCS.zw;
    #endif
    #if defined(VARYINGS_NEED_FOG_AND_VERTEX_LIGHT)
        float3 posVS = TransformWorldToView(posWS);
        output.fogFactorAndVertexLight = half4((half)ComputeFogFactorZ0ToFar(max(0.0, -posVS.z)), 0.0h, 0.0h, 0.0h);
    #endif

    return output;
}

#if defined(UNBOUND_URP_SHADERPASS_TEMPLATE)
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

    #if defined(VARYINGS_NEED_POSITION_WS)
        float3 posWS = input.positionWS;
    #else
        float3 posWS = float3(0.0, 0.0, 0.0);
    #endif
    #if defined(VARYINGS_NEED_NORMAL_WS)
        float3 normWS = SafeNormalize(input.normalWS);
    #else
        float3 normWS = float3(0.0, 1.0, 0.0);
    #endif
    #if defined(VARYINGS_NEED_TANGENT_WS)
        float3 tangWS = SafeNormalize(input.tangentWS.xyz);
        float3 bitangWS = cross(normWS, tangWS) * input.tangentWS.w;
    #else
        float3 tangWS = float3(1.0, 0.0, 0.0);
        float3 bitangWS = float3(0.0, 0.0, 1.0);
    #endif

    float3 viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);

    #if defined(URP_SURFACE_NORMAL_TS)
        // The default normal block is the positive Z axis in its own frame.
        output.TangentSpaceNormal = float3(0.0, 0.0, 1.0);
    #endif
    #if defined(URP_SURFACE_NORMAL)
        output.WorldSpaceNormal = normWS;
    #endif
    #if defined(URP_SURFACE_TANGENT)
        output.WorldSpaceTangent = tangWS;
    #endif
    #if defined(URP_SURFACE_BITANGENT)
        output.WorldSpaceBiTangent = bitangWS;
    #endif
    #if defined(URP_SURFACE_POSITION)
        output.WorldSpacePosition = posWS;
    #endif
    #if defined(URP_SURFACE_ABSOLUTE)
        output.AbsoluteWorldSpacePosition = posWS;
    #endif
    #if defined(URP_SURFACE_OBJECT)
        output.ObjectSpacePosition = TransformWorldToObject(posWS);
    #endif
    #if defined(URP_SURFACE_VIEW)
        output.WorldSpaceViewDirection = viewDirWS;
    #endif
    #if defined(URP_SURFACE_NDC)
        output.NDCPosition = GetNormalizedScreenSpaceUV(input.positionCS);
    #endif
    #if defined(URP_SURFACE_PIXEL)
        output.PixelPosition = input.positionCS.xy;
    #endif
    #if defined(URP_SURFACE_SCREEN) && defined(VARYINGS_NEED_SCREENPOSITION)
        output.ScreenPosition = input.screenPosition;
    #endif
    #if defined(URP_SURFACE_TIME)
        output.TimeParameters = _TimeParameters.xyz;
    #endif
    #if defined(VARYINGS_NEED_TEXCOORD0) && defined(URP_SURFACE_UV0)
        output.uv0 = input.texCoord0;
    #endif
    #if defined(VARYINGS_NEED_TEXCOORD1) && defined(URP_SURFACE_UV1)
        output.uv1 = input.texCoord1;
    #endif
    #if defined(VARYINGS_NEED_TEXCOORD2) && defined(URP_SURFACE_UV2)
        output.uv2 = input.texCoord2;
    #endif
    #if defined(VARYINGS_NEED_TEXCOORD3) && defined(URP_SURFACE_UV3)
        output.uv3 = input.texCoord3;
    #endif
    #if defined(VARYINGS_NEED_COLOR) && defined(URP_SURFACE_COLOR)
        output.VertexColor = input.color;
    #endif
    #if defined(HAVE_VFX_MODIFICATION) && defined(UNBOUND_URP_SG_SHAREDCODE_TEMPLATE_HLSL)
        PopulateVFXSurfaceDescriptionInputs(input, output);
    #endif
    #if defined(UNBOUND_URP_SG_SHAREDCODE_TEMPLATE_HLSL)
        PopulateCustomInterpolatorsToSDI(input, output);
    #endif

    return output;
}
#endif

SurfaceDescription BuildSurfaceDescription(Varyings input)
{
    SurfaceDescriptionInputs surfaceDescriptionInputs = BuildSurfaceDescriptionInputs(input);
    #if defined(HAVE_VFX_MODIFICATION)
        GraphProperties properties;
        ZERO_INITIALIZE(GraphProperties, properties);
        GetElementPixelProperties(surfaceDescriptionInputs, properties);
        return SurfaceDescriptionFunction(surfaceDescriptionInputs, properties);
    #else
        return SurfaceDescriptionFunction(surfaceDescriptionInputs);
    #endif
}

#endif
