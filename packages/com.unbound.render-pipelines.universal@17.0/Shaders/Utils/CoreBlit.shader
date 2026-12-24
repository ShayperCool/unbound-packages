Shader "Hidden/Universal/CoreBlit"
{
    Properties {}
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        HLSLINCLUDE
        #pragma target 2.0
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"

        TEXTURE2D(_MainTex);        SAMPLER(sampler_MainTex);
        TEXTURE2D(_BlitTexture);    SAMPLER(sampler_BlitTexture);
        TEXTURECUBE(_BlitCubeTexture); SAMPLER(sampler_BlitCubeTexture);

        float4 _BlitScaleBias;
        float4 _BlitScaleBiasRt;
        float  _BlitMipLevel;
        float4 _BlitTextureSize;
        float  _BlitPaddingSize;
        float4 _BlitDecodeInstructions;

        struct Attributes { uint vertexID : SV_VertexID; };
        struct Varyings   { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

        Varyings BlitVert(Attributes v)
        {
            Varyings o;
            o.pos = GetFullScreenTriangleVertexPosition(v.vertexID);
            float2 uv = GetFullScreenTriangleTexCoord(v.vertexID);
            float2 scale = (_BlitScaleBias.x != 0.0 || _BlitScaleBias.y != 0.0) ? _BlitScaleBias.xy : float2(1.0, 1.0);
            o.uv = uv * scale + _BlitScaleBias.zw;
            return o;
        }

        float3 UnpackOctahedralDir(float2 uv)
        {
            float2 f = uv * 2.0 - 1.0;
            float3 n = float3(f.x, f.y, 1.0 - abs(f.x) - abs(f.y));
            float t = saturate(-n.z);
            n.xy += (n.xy >= 0.0) ? -t : t;
            // Cube sampling uses ratios. Keeping the octahedral direction avoids
            // a redundant normalize and low-mip rounding errors near face seams.
            return n;
        }

        half4 SampleBlitColor(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv);
        }

        half4 SampleCubeOct(float2 uv)
        {
            float3 dir = UnpackOctahedralDir(uv);
            half4 col = SAMPLE_TEXTURECUBE_LOD(_BlitCubeTexture, sampler_BlitCubeTexture, dir, _BlitMipLevel);
            #if defined(BLIT_DECODE_HDR)
                col.rgb = DecodeHDREnvironment(col, (half4)_BlitDecodeInstructions);
            #endif
            return col;
        }

        half4 FragBilinear(Varyings i) : SV_Target { return SampleBlitColor(i.uv); }
        half4 FragNearest(Varyings i) : SV_Target { return SampleBlitColor(i.uv); }
        half4 FragLuminance(Varyings i) : SV_Target { half4 c = SampleBlitColor(i.uv); half l = dot(c.rgb, half3(0.2126h, 0.7152h, 0.0722h)); return half4(l, l, l, c.a); }
        half4 FragAlpha(Varyings i) : SV_Target { half a = SampleBlitColor(i.uv).a; return half4(a, a, a, a); }
        half4 FragRed(Varyings i) : SV_Target { half r = SampleBlitColor(i.uv).r; return half4(r, r, r, 1.0h); }
        half4 FragCubeOct(Varyings i) : SV_Target { return SampleCubeOct(i.uv); }
        half4 FragCubeOctPadded(Varyings i) : SV_Target
        {
            float2 uv = i.uv;
            // Each edge of the octahedral map joins its own reversed copy.
            // At corners both reflections apply.
            if (uv.x < 0.0 || uv.x > 1.0)
                uv = float2(1.0 - abs(1.0 - abs(uv.x)), 1.0 - uv.y);
            if (uv.y < 0.0 || uv.y > 1.0)
                uv = float2(1.0 - uv.x, 1.0 - abs(1.0 - abs(uv.y)));
            return SampleCubeOct(uv);
        }
        half4 FragCubeOctLum(Varyings i) : SV_Target { half4 c = SampleCubeOct(i.uv); half l = dot(c.rgb, half3(0.2126h, 0.7152h, 0.0722h)); return half4(l, l, l, c.a); }
        half4 FragCubeOctAlpha(Varyings i) : SV_Target { half a = SampleCubeOct(i.uv).a; return half4(a, a, a, a); }
        half4 FragCubeOctRed(Varyings i) : SV_Target { half r = SampleCubeOct(i.uv).r; return half4(r, r, r, 1.0h); }
        ENDHLSL

        Pass { Name "Nearest" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragNearest
        ENDHLSL }
        Pass { Name "Bilinear" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragBilinear
        ENDHLSL }
        Pass { Name "NearestQuad" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragNearest
        ENDHLSL }
        Pass { Name "BilinearQuad" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragBilinear
        ENDHLSL }
        Pass { Name "NearestQuadPadding" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragNearest
        ENDHLSL }
        Pass { Name "BilinearQuadPadding" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragBilinear
        ENDHLSL }
        Pass { Name "NearestQuadPaddingRepeat" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragNearest
        ENDHLSL }
        Pass { Name "BilinearQuadPaddingRepeat" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragBilinear
        ENDHLSL }
        Pass { Name "NearestQuadPaddingAlphaBlendRepeat" Blend SrcAlpha OneMinusSrcAlpha HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragNearest
        ENDHLSL }
        Pass { Name "BilinearQuadPaddingAlphaBlendRepeat" Blend SrcAlpha OneMinusSrcAlpha HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragBilinear
        ENDHLSL }
        Pass { Name "BilinearQuadPaddingAlphaBlendOctahedral" Blend SrcAlpha OneMinusSrcAlpha HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragBilinear
        ENDHLSL }
        Pass { Name "CubeToOctahedral" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragCubeOct
        ENDHLSL }
        Pass { Name "CubeToOctahedralLuminance" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragCubeOctLum
        ENDHLSL }
        Pass { Name "CubeToOctahedralAlpha" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragCubeOctAlpha
        ENDHLSL }
        Pass { Name "CubeToOctahedralRed" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragCubeOctRed
        ENDHLSL }
        Pass { Name "BilinearQuadLuminance" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragLuminance
        ENDHLSL }
        Pass { Name "BilinearQuadAlpha" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragAlpha
        ENDHLSL }
        Pass { Name "BilinearQuadRed" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragRed
        ENDHLSL }
        Pass
        {
            Name "NearestCubeToOctahedralPadding"
            HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragCubeOct
            #pragma multi_compile_local_fragment _ BLIT_DECODE_HDR
            ENDHLSL
        }
        Pass
        {
            Name "BilinearCubeToOctahedralPadding"
            HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragCubeOctPadded
            #pragma multi_compile_local_fragment _ BLIT_DECODE_HDR
            ENDHLSL
        }
        Pass { Name "BilinearDebugDraw" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragBilinear
        ENDHLSL }
        Pass { Name "NearestDebugDraw" HLSLPROGRAM
            #pragma vertex BlitVert
            #pragma fragment FragNearest
        ENDHLSL }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
