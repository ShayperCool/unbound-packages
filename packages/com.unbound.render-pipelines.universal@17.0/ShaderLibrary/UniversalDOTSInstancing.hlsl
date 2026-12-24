#ifndef UNIVERSAL_DOTS_INSTANCING_INCLUDED
#define UNIVERSAL_DOTS_INSTANCING_INCLUDED

// Unity 6000.0 Manual, "Access DOTS Instancing properties in a custom
// shader". Metadata stores a byte offset, with bit 31 selecting an array.
// The defaulted accessors must not issue a load for a shared property.
#if defined(DOTS_INSTANCING_ON)
    // Keep Core's native full implementation when it enabled DOTS.
    #if defined(UNITY_DOTS_INSTANCING_ENABLED)
        // The pipeline owns the built-in transform metadata. Core decodes
        // the three affine rows and supplies the instance addressing rules.
        UNITY_DOTS_INSTANCING_START(BuiltinPropertyMetadata)
            UNITY_DOTS_INSTANCED_PROP(float3x4, unity_ObjectToWorld)
            UNITY_DOTS_INSTANCED_PROP(float3x4, unity_WorldToObject)
            UNITY_DOTS_INSTANCED_PROP(float3x4, unity_MatrixPreviousM)
            UNITY_DOTS_INSTANCED_PROP(float3x4, unity_MatrixPreviousMI)
        UNITY_DOTS_INSTANCING_END(BuiltinPropertyMetadata)
    #else
        #define UNITY_DOTS_INSTANCING_ENABLED 1
        #define URP_RAW_DOTS_METADATA 1
        #undef UNITY_DOTS_INSTANCING_START
        #undef UNITY_DOTS_INSTANCING_END
        #undef UNITY_DOTS_INSTANCED_PROP
        #undef UNITY_DOTS_INSTANCED_METADATA_NAME
        #undef UNITY_ACCESS_DOTS_INSTANCED_PROP
        #undef UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT
        #undef UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT
        #define UNITY_DOTS_INSTANCING_START(block) CBUFFER_START(block)
        #define UNITY_DOTS_INSTANCING_END(block) CBUFFER_END
        #define UNITY_DOTS_INSTANCED_METADATA_NAME(type, name) urpMetadata##name
        #define UNITY_DOTS_INSTANCED_PROP(type, name) uint UNITY_DOTS_INSTANCED_METADATA_NAME(type, name);
        ByteAddressBuffer unity_DOTSInstanceData;
        static uint urpInstanceIndex;
        #undef UNITY_VERTEX_INPUT_INSTANCE_ID
        #undef UNITY_TRANSFER_INSTANCE_ID
        #undef UNITY_SETUP_INSTANCE_ID
        #define UNITY_VERTEX_INPUT_INSTANCE_ID uint instanceID : SV_InstanceID;
        #define UNITY_TRANSFER_INSTANCE_ID(src,dst) dst.instanceID = src.instanceID
        #define UNITY_SETUP_INSTANCE_ID(src) urpInstanceIndex = src.instanceID

        uint UrpInstanceAddress(uint metadata, uint stride, uint index)
        {
            return (metadata & 0x7fffffffu) + (metadata >> 31) * stride * index;
        }

        #define URP_PROPERTY_READER(T, load, convert, bytes) \
            T UrpRead_##T(uint metadata, uint index) \
            { \
                return convert(unity_DOTSInstanceData.load(UrpInstanceAddress(metadata, bytes, index))); \
            }
        #define URP_VECTOR_READERS(T, convert) \
            URP_PROPERTY_READER(T, Load, convert, 4u) \
            URP_PROPERTY_READER(T##2, Load2, convert, 8u) \
            URP_PROPERTY_READER(T##3, Load3, convert, 12u) \
            URP_PROPERTY_READER(T##4, Load4, convert, 16u)
        URP_VECTOR_READERS(float, asfloat)
        URP_VECTOR_READERS(int, asint)
        URP_VECTOR_READERS(uint, asuint)
        #undef URP_VECTOR_READERS
        #undef URP_PROPERTY_READER

        #define UNITY_ACCESS_DOTS_INSTANCED_PROP(type, name) \
            UrpRead_##type(UNITY_DOTS_INSTANCED_METADATA_NAME(type, name), urpInstanceIndex)
        #define UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT(type, name, fallback) \
            ((UNITY_DOTS_INSTANCED_METADATA_NAME(type, name) & 0x80000000u) != 0u \
                ? UNITY_ACCESS_DOTS_INSTANCED_PROP(type, name) : (fallback))
        #define UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(type, name) \
            UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT(type, name, name)
    #endif
    #define URP_DOTS_PROP_ACCESS(type, name) UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(type, name)
#else
    #define URP_DOTS_PROP_ACCESS(type, name) name
    #ifndef UNITY_DOTS_INSTANCING_START
        #define UNITY_DOTS_INSTANCING_START(block)
        #define UNITY_DOTS_INSTANCING_END(block)
        #define UNITY_DOTS_INSTANCED_PROP(type, name)
    #endif
    #ifndef UNITY_ACCESS_DOTS_INSTANCED_PROP
        #define UNITY_ACCESS_DOTS_INSTANCED_PROP(type, name) name
        #define UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(type, name) name
        #define UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT(type, name, fallback) (fallback)
    #endif
#endif

#endif
