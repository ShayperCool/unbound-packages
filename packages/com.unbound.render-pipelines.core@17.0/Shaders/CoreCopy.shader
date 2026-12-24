Shader "Hidden/CoreSRP/CoreCopy"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            Name "CopyPoint"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragPoint
            #pragma multi_compile_local _ DISABLE_TEXTURE2D_X_ARRAY

            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 FragPoint(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord, _BlitMipLevel);
            }
            ENDHLSL
        }
        Pass
        {
            Name "CopyBilinear"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragCopyBilinear
            #pragma multi_compile_local _ DISABLE_TEXTURE2D_X_ARRAY

            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 FragCopyBilinear(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord, _BlitMipLevel);
            }
            ENDHLSL
        }
        Pass
        {
            Name "BilinearCubeToOctahedralPadding"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertQuad
            #pragma fragment FragCoreCopyCubeToOctahedral
            #pragma multi_compile _ BLIT_DECODE_HDR

            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"

            float4 FragCoreCopyCubeToOctahedral(Varyings input) : SV_Target
            {
                float3 dir = CorePaddedCubeDirection(input.texcoord);
                float4 sampleCol = SAMPLE_TEXTURECUBE_LOD(_BlitCubeTexture, sampler_LinearClamp, dir, _BlitMipLevel);

                if (_BlitDecodeInstructions.x > 0.0)
                {
                    sampleCol.rgb = DecodeHDREnvironment(sampleCol, _BlitDecodeInstructions);
                    sampleCol.a = 1.0;
                }
                return sampleCol;
            }
            ENDHLSL
        }
        Pass
        {
            Name "NearestCubeToOctahedralPadding"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertQuad
            #pragma fragment FragCoreCopyCubeToOctahedralNearest
            #pragma multi_compile _ BLIT_DECODE_HDR

            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"

            float4 FragCoreCopyCubeToOctahedralNearest(Varyings input) : SV_Target
            {
                float3 dir = CorePaddedCubeDirection(input.texcoord);
                float4 sampleCol = SAMPLE_TEXTURECUBE_LOD(_BlitCubeTexture, sampler_PointClamp, dir, _BlitMipLevel);

                if (_BlitDecodeInstructions.x > 0.0)
                {
                    sampleCol.rgb = DecodeHDREnvironment(sampleCol, _BlitDecodeInstructions);
                    sampleCol.a = 1.0;
                }
                return sampleCol;
            }
            ENDHLSL
        }
        Pass
        {
            Name "QuadBilinear"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertQuad
            #pragma fragment FragCoreCopyQuadBilinear

            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 FragCoreCopyQuadBilinear(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord, _BlitMipLevel);
            }
            ENDHLSL
        }
    }
}
