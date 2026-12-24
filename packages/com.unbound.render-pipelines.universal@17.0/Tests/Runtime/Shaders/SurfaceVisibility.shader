Shader "Hidden/Universal Tests/Surface Visibility"
{
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_local _ _SURFACE_TYPE_TRANSPARENT
            #define _SCREEN_SPACE_OCCLUSION 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"
            float4 Vertex(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 Fragment(float4 p : SV_POSITION) : SV_Target
            {
                float2 uv = p.xy / 64.0;
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(uv);
                return half4(ao.indirectAmbientOcclusion, ao.directAmbientOcclusion, 0, 1);
            }
            ENDHLSL
        }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/NormalsRenderingShared.hlsl"
            float4 Vertex(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 Fragment(float4 p : SV_POSITION) : SV_Target
            {
                half z = p.x < 32 ? 0.5h : 1.0h;
                return NormalsRenderingShared(1, half3(0,0,z), half3(1,0,0), half3(0,1,0), half3(0,0,-1));
            }
            ENDHLSL
        }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex FrameVertex
            #pragma fragment FrameFragment
            #define _NORMALMAP 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            Varyings FrameVertex(Attributes input)
            {
                Varyings o = LitPassVertex(input);
                o.positionCS = float4(input.positionOS.xy, .5, 1);
                return o;
            }
            half4 FrameFragment(Varyings input) : SV_Target
            {
                SurfaceData surface = (SurfaceData)0;
                surface.normalTS = half3(0, 1, 0);
                InputData result;
                BuildLitInputData(input, surface, result);
                return half4(.5h * (1 + result.normalWS), 1);
            }
            ENDHLSL
        }
    }
}
