Shader "Hidden/CoreSRP/Tests/BatchVisibility"
{
    SubShader
    {
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ DOTS_INSTANCING_ON
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/UnityInstancing.hlsl"

            UNITY_DOTS_INSTANCING_START(BuiltinPropertyMetadata)
                UNITY_DOTS_INSTANCED_PROP_OVERRIDE_REQUIRED(float3x4, unity_ObjectToWorld)
            UNITY_DOTS_INSTANCING_END(BuiltinPropertyMetadata)
            float _SceneDraw;
            float _Tint;
            UNITY_DOTS_INSTANCING_START(UserPropertyMetadata)
                UNITY_DOTS_INSTANCED_PROP(float, _Tint)
            UNITY_DOTS_INSTANCING_END(UserPropertyMetadata)
            struct Input { float3 position : POSITION; uint instanceID : SV_InstanceID; };
            struct Output
            {
                float4 position : SV_POSITION;
                nointerpolation float4 data : TEXCOORD0;
                nointerpolation float3 state : TEXCOORD1;
                nointerpolation float3 motion : TEXCOORD2;
                nointerpolation float3 light : TEXCOORD3;
            };
            Output Vertex(Input input)
            {
                Output output = (Output)0;
                output.position = float4(input.position, 1);
                output.data = 1;
                #if defined(UNITY_DOTS_INSTANCING_ENABLED)
                    UNITY_SETUP_INSTANCE_ID(input);
                    output.data = float4(UNITY_ACCESS_DOTS_INSTANCED_PROP(float, _Tint),
                                         input.instanceID, unity_InstanceID, 1);
                    output.state = float3(asuint(LoadDOTSInstancedData_RenderingLayer().x),
                                          LoadDOTSInstancedData_WorldTransformParams().w,
                                          LoadDOTSInstancedData_LODFade().x);
                    output.motion = LoadDOTSInstancedData_MotionVectorsParams().yzw;
                    if (_SceneDraw > 0)
                        output.data = float4(UNITY_MATRIX_M[0][3], 1, 0, 1);
                    output.light = float3(unity_DOTS_SpecCube0_HDR.x, unity_DOTS_SpecCube1_HDR.y,
                                          LoadDOTSInstancedData_ProbesOcclusion().x + LoadDOTSInstancedData_LightData().z);
                #else
                    if (_SceneDraw > 0) output.data = float4(0, 0, 1, 1);
                #endif
                return output;
            }
            float4 Fragment(Output input) : SV_Target
            {
                if (_SceneDraw > 0) return input.data;
                clip(.5 - abs(input.position.x / 32 - .5 - input.data.y));
                float x = input.position.x - 32 * input.data.y;
                if (x < 8) return input.data;
                if (x < 16) return float4(input.state, 1);
                return float4(x < 24 ? input.motion : input.light, 1);
            }
            ENDHLSL
        }
    }
}
