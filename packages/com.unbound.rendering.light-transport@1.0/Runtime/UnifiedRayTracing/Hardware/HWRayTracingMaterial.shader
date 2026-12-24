Shader "RayTracing/StandardMaterial"
{
    Properties
    {
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 100

        Pass
        {
            Name "UnifiedRayTracing"
            Tags { "LightMode" = "RayTracing" }

            HLSLPROGRAM
            #pragma raytracing test

            struct UnifiedRayPayload
            {
                uint instanceID;
                uint primitiveIndex;
                float2 uvBarycentrics;
                float hitDistance;
                uint isFrontFace;
            };

            struct BuiltInAttrib
            {
                float2 barycentrics;
            };

            [shader("closesthit")]
            void ClosestHitMain(inout UnifiedRayPayload payload : SV_RayPayload, BuiltInAttrib attribs : SV_IntersectionAttributes)
            {
                payload.instanceID = InstanceID();
                payload.primitiveIndex = PrimitiveIndex();
                payload.uvBarycentrics = attribs.barycentrics;
                payload.hitDistance = RayTCurrent();
                payload.isFrontFace = (HitKind() == HIT_KIND_TRIANGLE_FRONT_FACE) ? 1u : 0u;
            }
            ENDHLSL
        }
    }
}
