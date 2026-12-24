Shader "Hidden/Universal Tests/Instance Metadata"
{
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #define DOTS_INSTANCING_ON 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Tint;
            UNITY_DOTS_INSTANCING_START(UserPropertyMetadata)
                UNITY_DOTS_INSTANCED_PROP(float4, _Tint)
            UNITY_DOTS_INSTANCING_END(UserPropertyMetadata)
            struct SampleInstance { UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vertex(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            float4 Fragment(float4 p : SV_POSITION) : SV_Target
            {
                #if defined(UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT) && defined(UNITY_DOTS_INSTANCED_METADATA_NAME)
                    SampleInstance instance;
                    instance.instanceID = p.x < 32 ? 0u : 1u;
                    UNITY_SETUP_INSTANCE_ID(instance);
                    float4 first = URP_DOTS_PROP_ACCESS(float4, _Tint);
                    float4 second = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT(float4, _Tint, float4(0,1,0,1));
                    return p.x < 32 ? first : second;
                #else
                    return float4(1,0,1,1);
                #endif
            }
            ENDHLSL
        }
    }
}
