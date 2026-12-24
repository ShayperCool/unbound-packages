Shader "Hidden/CoreSRP/Tests/InstanceReadback"
{
    SubShader
    {
        Pass
        {
            ZTest Always Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #define DOTS_INSTANCING_ON 1
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/UnityInstancing.hlsl"

            #if defined(UNITY_DOTS_INSTANCING_ENABLED)
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/AmbientProbe.hlsl"
            #endif

            UNITY_DOTS_INSTANCING_START(BuiltinPropertyMetadata)
                UNITY_DOTS_INSTANCED_PROP_OVERRIDE_REQUIRED(float3x4, unity_ObjectToWorld)
                UNITY_DOTS_INSTANCED_PROP_OVERRIDE_REQUIRED(float3x4, unity_WorldToObject)
                UNITY_DOTS_INSTANCED_PROP_OVERRIDE_SUPPORTED(float3x4, unity_MatrixPreviousM)
                UNITY_DOTS_INSTANCED_PROP_OVERRIDE_SUPPORTED(float3x4, unity_MatrixPreviousMI)
            UNITY_DOTS_INSTANCING_END(BuiltinPropertyMetadata)

            float _UseMatrices;
            float4 _Tint;
            float _Roughness;
            float _Reflectance;
            float _Scale;
            UNITY_DOTS_INSTANCING_START(UserPropertyMetadata)
                UNITY_DOTS_INSTANCED_PROP(float4, _Tint)
                UNITY_DOTS_INSTANCED_PROP(float, _Roughness)
                UNITY_DOTS_INSTANCED_PROP(float, _Reflectance)
                UNITY_DOTS_INSTANCED_PROP_OVERRIDE_REQUIRED(float, _Scale)
                #if defined(UNITY_DOTS_INSTANCING_ENABLED)
                UNITY_DOTS_INSTANCED_PROP_OVERRIDE_DISABLED(float, _Absent)
                #endif
            UNITY_DOTS_INSTANCING_END(UserPropertyMetadata)

            struct Input { uint vertex : SV_VertexID; uint instanceID : SV_InstanceID; };
            struct Output { float4 position : SV_Position; nointerpolation float4 properties : TEXCOORD0; };
            Output Vertex(Input input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float4 tint = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float4, _Tint);
                float scale = UNITY_ACCESS_DOTS_INSTANCED_PROP(float, _Scale);
                float rough = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float, _Roughness);
                float reflectance = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_CUSTOM_DEFAULT(float, _Reflectance, 0.625);
                Output o;
                float2 vertex = float2(input.vertex == 1u ? 0.95 : -0.95, input.vertex == 2u ? 0.95 : -0.95);
                vertex.x = vertex.x * 0.5 + (float(input.instanceID) - 0.5);
                o.position = float4(vertex, 0.5, 1);
                o.properties = float4(tint.r, scale, rough, reflectance);
                #if defined(UNITY_DOTS_INSTANCING_ENABLED)
                o.properties.x += UNITY_ACCESS_DOTS_INSTANCED_PROP(float, _Absent);
                if (_UseMatrices < 0)
                {
                    float3 ambient = EvaluateAmbientProbe(float3(0, 0, 1));
                    float mainLight = LoadDOTSInstancedData_LightData().z;
                    float layer = float(asuint(LoadDOTSInstancedData_RenderingLayer().x));
                    o.properties = float4(tint.r * layer, ambient.rg * mainLight, UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float, _Scale));
                }
                if (_UseMatrices > 0)
                {
                    float4x4 model = UNITY_MATRIX_M;
                    float4x4 inverseModel = UNITY_MATRIX_I_M;
                    float4x4 previous = UNITY_PREV_MATRIX_M;
                    float3 normal = normalize(mul(float3(1, 1, 0), (float3x3)inverseModel));
                    float signOfScale = sign(determinant((float3x3)model));
                    o.position = mul(model, float4(vertex.x - (float(input.instanceID) - 0.5), vertex.y, 0, 1));
                    o.properties = float4(normal.xy, signOfScale, previous[0][3]);
                }
                #endif
                return o;
            }
            float4 Fragment(Output input) : SV_Target { return input.properties; }
            ENDHLSL
        }
    }
}
