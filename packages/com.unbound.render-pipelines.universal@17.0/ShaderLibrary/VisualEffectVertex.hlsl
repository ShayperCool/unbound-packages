#ifndef UNBOUND_URP_VISUAL_EFFECT_VERTEX_INCLUDED
#define UNBOUND_URP_VISUAL_EFFECT_VERTEX_INCLUDED

#if defined(HAVE_VFX_MODIFICATION)
    #if defined(VFX_PARTICLE_PLANAR_PRIMITIVE) || defined(NULL_GEOMETRY_INPUT)
        PackedVaryings VertVFX(uint vertexID : SV_VertexID, uint instanceID : SV_InstanceID)
        {
            Attributes input;
            ZERO_INITIALIZE(Attributes, input);
            #if defined(ATTRIBUTES_NEED_VERTEXID)
                input.vertexID = vertexID;
            #endif
            input.instanceID = instanceID;
            return vert(input);
        }
    #else
        PackedVaryings VertVFX(Attributes input)
        {
            return vert(input);
        }
    #endif
#endif

#endif
