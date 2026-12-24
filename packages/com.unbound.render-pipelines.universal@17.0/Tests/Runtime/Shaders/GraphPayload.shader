Shader "Hidden/Universal Tests/Graph Payload"
{
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ URP_GRAPH_SPRITE_COLOR
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // Minimal graph interface. Particle attributes and the interpolated
            // element have distinct types, even when their data comes from one particle.
            #define HAVE_VFX_MODIFICATION
            #define VFX_SUPPORTS_POSITIONS
            #define UNBOUND_URP_SHADERPASS_TEMPLATE
            #define VARYINGS_NEED_TEXCOORD0
            #define URP_SURFACE_UV0
            struct Attributes { float3 positionOS : POSITION; float2 uv0 : TEXCOORD0; uint vertexID : SV_VertexID; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 texCoord0 : TEXCOORD0; };
            struct VFXAttributes { float3 position; };
            struct AttributesElement { float2 coords; };
            struct GraphProperties { float2 coords; };
            struct SurfaceDescriptionInputs { float2 uv0; };
            struct SurfaceDescription
            {
                #if defined(URP_GRAPH_SPRITE_COLOR)
                    half4 SpriteColor;
                #else
                    half3 BaseColor;
                    half Alpha;
                #endif
            };
            #define PackedVaryings Varyings
            #define PackVaryings(v) v
            #define UnpackVaryings(v) v
            bool GetInterpolatorAndElementData(inout Attributes input, inout Varyings output, out AttributesElement element)
            {
                element.coords = input.uv0;
                input.uv0 = 0;
                return true;
            }
            void SetupVFXMatrices(AttributesElement element, inout Varyings output)
            {
                output.texCoord0 = element.coords;
            }
            void GetElementPixelProperties(SurfaceDescriptionInputs input, inout GraphProperties properties)
            {
                properties.coords = input.uv0;
            }
            SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs input, GraphProperties properties)
            {
                SurfaceDescription o;
                #if defined(URP_GRAPH_SPRITE_COLOR)
                    o.SpriteColor = properties.coords.x < .5 ? half4(0,0,1,.25) : half4(1,1,0,.75);
                #else
                    o.BaseColor = properties.coords.x < .5 ? half3(1,0,0) : half3(0,1,0);
                    o.Alpha = 1;
                #endif
                return o;
            }
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/Varyings.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Editor/2D/ShaderGraph/Includes/SpriteUnlitPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Project
            #pragma fragment Identity
            #include "Packages/com.unity.render-pipelines.universal/Runtime/VFXGraph/Shaders/VFXCommon.hlsl"
            // The graph provider declares its identity after the pipeline
            // includes when Core does not export the standard constant.
            #ifndef UNITY_COMMON_INCLUDED
                static const float4x4 k_identity4x4 = float4x4(
                    1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1);
            #endif
            float4 Project(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            float4 Identity(float4 pos : SV_POSITION) : SV_Target
            {
                return mul(k_identity4x4, float4(0,1,0,1));
            }
            ENDHLSL
        }
    }
}
