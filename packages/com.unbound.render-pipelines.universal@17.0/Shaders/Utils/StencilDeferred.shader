Shader "Hidden/Universal Render Pipeline/StencilDeferred"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"

        TEXTURE2D(_GBuffer0); SAMPLER(sampler_GBuffer0);
        TEXTURE2D(_DeferredMaterial); SAMPLER(sampler_DeferredMaterial);
        TEXTURE2D(_GBuffer1); SAMPLER(sampler_GBuffer1);
        TEXTURE2D(_GBuffer2); SAMPLER(sampler_GBuffer2);
        TEXTURE2D(_GBuffer3); SAMPLER(sampler_GBuffer3);
        TEXTURE2D(_DeferredDepthTexture); SAMPLER(sampler_DeferredDepthTexture);
        float4x4 _DeferredInvVP;
        float _DeferredReversedZ;
        float4 _DeferredCameraPos;
        float4 _DeferredOrthoView;
        float _DeferredSingleLightIndex;
        float4 _DeferredLightPos;
        float4 _DeferredLightColor;
        float4 _DeferredLightAtten;
        float4 _DeferredLightSpotDir;

        struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

        Varyings DeferredVert(Attributes v)
        {
            Varyings o;
            o.pos = TransformObjectToHClip(v.pos.xyz);
            o.uv = v.uv;
            return o;
        }

        float3 ReconstructDeferredWorldPos(float2 uv, float rawDepth)
        {
            float2 ndcXY = uv * 2.0 - 1.0;
            float ndcZ = _DeferredReversedZ > 0.5 ? (1.0 - rawDepth) * 2.0 - 1.0 : rawDepth * 2.0 - 1.0;
            float4 worldPosH = mul(_DeferredInvVP, float4(ndcXY, ndcZ, 1.0));
            return worldPosH.xyz / max(abs(worldPosH.w), 1e-6) * (worldPosH.w < 0.0 ? -1.0 : 1.0);
        }

        // GBuffer3 already includes the material occlusion. Match Forward's
        // min(material, screen) without applying the material a second time.
        half IndirectVisibility(half materialAO, half screenAO)
        {
            return screenAO < materialAO ? screenAO / max(materialAO, 1e-4h) : 1.0h;
        }

        ENDHLSL

        // Pass 0: Deferred base composite (GBuffer3 GI + residual SSAO + directional main light + fog)
        Pass
        {
            Name "DeferredComposite"
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex DeferredVert
            #pragma fragment DeferredFrag
            #pragma multi_compile_fog
            #pragma multi_compile_local _ _DIRECTIONAL
            #pragma multi_compile_local _ _DEFERRED_FIRST_LIGHT
            #pragma multi_compile_local _ _DEFERRED_MAIN_LIGHT
            #pragma multi_compile_local _ _DEFERRED_MIXED_LIGHTING
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ _RENDER_PASS_ENABLED

            half4 DeferredFrag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float rawDepth = SAMPLE_TEXTURE2D(_DeferredDepthTexture, sampler_DeferredDepthTexture, uv).r;

                // Skybox/background pixel: keep clear/sky color intact
                if (_DeferredReversedZ > 0.5 ? (rawDepth <= 1e-6) : (rawDepth >= 1.0 - 1e-6))
                    discard;

                half4 gb0 = SAMPLE_TEXTURE2D(_GBuffer0, sampler_GBuffer0, uv);
                half4 gb1 = SAMPLE_TEXTURE2D(_DeferredMaterial, sampler_DeferredMaterial, uv);
                half4 gb2 = SAMPLE_TEXTURE2D(_GBuffer2, sampler_GBuffer2, uv);
                half4 gb3 = SAMPLE_TEXTURE2D(_GBuffer3, sampler_GBuffer3, uv);

                float3 positionWS = ReconstructDeferredWorldPos(uv, rawDepth);
                half3 normalWS = SafeNormalize(UrpDecodeCameraNormal(gb2.rgb));
                half3 viewDirWS = (half3)SafeNormalize(_DeferredOrthoView.w > 0.5 ? _DeferredOrthoView.xyz : _DeferredCameraPos.xyz - positionWS);

                BRDFData brdf;
                UnpackGBufferToBRDF(gb0, gb1, gb2.a, brdf);

                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(uv);
                half3 color = gb3.rgb;

                // Residual indirect SSAO modulation for Deferred (SPEC_PROTOCOLS_ADDENDUM.md §2.2):
                // GBuffer3 already contains baked occlusion (gb1.a); modulate by residual SSAO when SSAO is tighter.
                #if defined(_SCREEN_SPACE_OCCLUSION) && defined(_DEFERRED_FIRST_LIGHT)
                    color *= IndirectVisibility(gb1.a, aoFactor.indirectAmbientOcclusion);
                #endif

                #if defined(_DIRECTIONAL) && defined(_DEFERRED_MAIN_LIGHT)
                    float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
                    Light mainLight = GetMainLight(shadowCoord, positionWS, half4(1, 1, 1, 1));
                    mainLight.distanceAttenuation = 1.0;
                    mainLight.color *= aoFactor.directAmbientOcclusion;
                    color += LightingPhysicallyBased(brdf, mainLight, normalWS, viewDirWS);
                #endif

                float viewDist = length(_DeferredCameraPos.xyz - positionWS);
                half fogCoord = (half)ComputeFogFactorZ0ToFar(viewDist);
                color = MixFog(color, fogCoord);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        // Pass 1: Additive single-light deferred accumulation for _POINT, _SPOT, and secondary directional lights
        Pass
        {
            Name "DeferredSingleLight"
            Cull Off
            ZWrite Off
            ZTest Always
            Blend One One

            HLSLPROGRAM
            #pragma vertex DeferredVert
            #pragma fragment DeferredSingleLightFrag
            #pragma multi_compile_fog
            #pragma multi_compile_local _ _POINT _SPOT _DIRECTIONAL
            #pragma multi_compile_local _ _DEFERRED_MIXED_LIGHTING
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ _RENDER_PASS_ENABLED

            half4 DeferredSingleLightFrag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float rawDepth = SAMPLE_TEXTURE2D(_DeferredDepthTexture, sampler_DeferredDepthTexture, uv).r;
                if (_DeferredReversedZ > 0.5 ? (rawDepth <= 1e-6) : (rawDepth >= 1.0 - 1e-6))
                    discard;

                half4 gb0 = SAMPLE_TEXTURE2D(_GBuffer0, sampler_GBuffer0, uv);
                half4 gb1 = SAMPLE_TEXTURE2D(_DeferredMaterial, sampler_DeferredMaterial, uv);
                half4 gb2 = SAMPLE_TEXTURE2D(_GBuffer2, sampler_GBuffer2, uv);

                float3 positionWS = ReconstructDeferredWorldPos(uv, rawDepth);
                half3 normalWS = SafeNormalize(UrpDecodeCameraNormal(gb2.rgb));
                half3 viewDirWS = (half3)SafeNormalize(_DeferredOrthoView.w > 0.5 ? _DeferredOrthoView.xyz : _DeferredCameraPos.xyz - positionWS);

                BRDFData brdf;
                UnpackGBufferToBRDF(gb0, gb1, gb2.a, brdf);

                Light singleLight = EvaluateAdditionalLight(positionWS, _DeferredLightPos,
                    _DeferredLightColor.rgb, _DeferredLightAtten, _DeferredLightSpotDir.xyz);
                int shadowSlotIdx = (int)_DeferredSingleLightIndex;
                singleLight.shadowAttenuation = shadowSlotIdx >= 0
                    ? AdditionalLightShadow(shadowSlotIdx, positionWS, singleLight.direction, half4(1, 1, 1, 1), half4(0, 0, 0, 0))
                    : 1.0h;

                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(uv);
                singleLight.color *= aoFactor.directAmbientOcclusion;

                half3 contrib = LightingPhysicallyBased(brdf, singleLight, normalWS, viewDirWS);

                float viewDist = length(_DeferredCameraPos.xyz - positionWS);
                half fogCoord = (half)ComputeFogFactorZ0ToFar(viewDist);
                half fogIntensity = ComputeFogIntensity(fogCoord);
                return half4(contrib * fogIntensity, 0.0h);
            }
            ENDHLSL
        }

        // Pass 2: SSAOOnly base composite when zero realtime directional lights are visible (SPEC_PROTOCOLS_ADDENDUM_V6.md §4.2)
        // Composites GBuffer3 GI + emission + residual indirect SSAO + fog WITHOUT _DIRECTIONAL / _DEFERRED_FIRST_LIGHT.
        Pass
        {
            Name "SSAOOnly"
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex DeferredVert
            #pragma fragment DeferredSSAOOnlyFrag
            #pragma multi_compile_fog
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ _RENDER_PASS_ENABLED

            half4 DeferredSSAOOnlyFrag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float rawDepth = SAMPLE_TEXTURE2D(_DeferredDepthTexture, sampler_DeferredDepthTexture, uv).r;
                if (_DeferredReversedZ > 0.5 ? (rawDepth <= 1e-6) : (rawDepth >= 1.0 - 1e-6))
                    discard;

                // In the absence of a directional draw, the fullscreen resolve
                // uses the global texture (including its unbound gray default).
                half4 gb1 = SAMPLE_TEXTURE2D(_GBuffer1, sampler_GBuffer1, uv);
                half4 gb3 = SAMPLE_TEXTURE2D(_GBuffer3, sampler_GBuffer3, uv);
                half3 color = gb3.rgb;

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(uv);
                    color *= IndirectVisibility(gb1.a, aoFactor.indirectAmbientOcclusion);
                #endif

                float3 positionWS = ReconstructDeferredWorldPos(uv, rawDepth);
                float viewDist = length(_DeferredCameraPos.xyz - positionWS);
                half fogCoord = (half)ComputeFogFactorZ0ToFar(viewDist);
                color = MixFog(color, fogCoord);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
