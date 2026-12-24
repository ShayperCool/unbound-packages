Shader "Hidden/Universal Render Pipeline/ScreenSpaceAmbientOcclusion"
{
    Properties {}
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);              SAMPLER(sampler_MainTex);
        TEXTURE2D(_SSAODepthTexture);     SAMPLER(sampler_SSAODepthTexture);
        TEXTURE2D(_CameraNormalsTexture); SAMPLER(sampler_CameraNormalsTexture);
        float4 _SSAOParams;       // x: intensity, y: radius, z: falloff, w: reversedZ
        float4 _SSAOCameraParams; // x: near, y: far, z: isOrtho, w: tanHalfFovY (or orthoHalfH)
        float4 _SSAOProjParams;   // x: tanHalfFovX (or orthoHalfW), y: tanHalfFovY (or orthoHalfH), z: useNormals, w: signed (-1), remapped (0) or oct (1)
        float4 _SSAOTexelSize;    // xy: 1/w, 1/h, zw: w, h
        float4 _SSAODepthTexelSize; // xy: 1/dw, 1/dh, zw: dw, dh
        float4x4 _SSAOViewMatrix;

        struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

        Varyings SSAOVert(Attributes v)
        {
            Varyings o;
            o.pos = TransformObjectToHClip(v.pos.xyz);
            o.uv = v.uv;
            return o;
        }

        float SampleLinearDepthCommon(float2 uv, bool isOrtho)
        {
            float d = SAMPLE_TEXTURE2D(_SSAODepthTexture, sampler_SSAODepthTexture, uv).r;
            if (_SSAOParams.w > 0.5)
                d = 1.0 - d;
            float nearP = max(_SSAOCameraParams.x, 0.01);
            float farP = max(_SSAOCameraParams.y, nearP + 0.1);
            if (isOrtho)
                return lerp(nearP, farP, d);
            return (nearP * farP) / max(farP - d * (farP - nearP), 0.0001);
        }

        // Bilateral intermediate layout from the SSAO protocol, section 2.3.
        // R stores obscurance, GBA the world-space normal of the center pixel.
        half4 BilateralBlur(float2 uv, float2 stride, bool resolve)
        {
            float4 center = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
            float3 normal = center.gba * 2.0 - 1.0;
            float weight = resolve ? 1.0 : 0.227027027;
            float sum = center.r * weight;
            const float offsets[4] = { -1.3846153846, 1.3846153846, -3.2307692308, 3.2307692308 };
            [unroll] for (int j = 0; j < 4; ++j)
            {
                float2 diagonal = float2((j & 1) ? 1 : -1, (j & 2) ? 1 : -1);
                float2 offset = resolve ? diagonal : offsets[j].xx;
                float4 tap = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + offset * stride);
                float w = resolve ? 1.0 : (j < 2 ? 0.3162162162 : 0.0702702703);
                w *= smoothstep(0.8, 1.0, dot(normal, tap.gba * 2.0 - 1.0));
                sum += tap.r * w;
                weight += w;
            }
            float ao = sum / weight;
            return resolve ? half4((1.0 - ao).xxx, 1.0) : half4(ao, center.gba);
        }

        float GaussianBlur(float2 uv, float2 stride)
        {
            float2 nearOffset = 0.53805 * stride;
            float2 farOffset = 2.06278 * stride;
            return 0.44908 * (SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + nearOffset).r
                            + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - nearOffset).r)
                 + 0.05092 * (SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + farOffset).r
                            + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - farOffset).r);
        }
        ENDHLSL

        // Pass 0: View-space ambient obscurance (Alchemy estimator)
        Pass
        {
            Name "SSAO_Occlusion"
            HLSLPROGRAM
            #pragma vertex SSAOVert
            #pragma fragment SSAOFrag
            #pragma multi_compile_local _ _BLUE_NOISE _INTERLEAVED_GRADIENT
            #pragma multi_compile_local _ _SOURCE_DEPTH_NORMALS _SOURCE_DEPTH_LOW _SOURCE_DEPTH_MEDIUM _SOURCE_DEPTH_HIGH
            #pragma multi_compile_local _ _SAMPLE_COUNT_LOW _SAMPLE_COUNT_MEDIUM _SAMPLE_COUNT_HIGH
            #pragma multi_compile_local _ _ORTHOGRAPHIC
            #pragma multi_compile _ _GBUFFER_NORMALS_OCT

            float SampleLinearDepth(float2 uv)
            {
                #if defined(_ORTHOGRAPHIC)
                    return SampleLinearDepthCommon(uv, true);
                #else
                    return SampleLinearDepthCommon(uv, _SSAOCameraParams.z > 0.5);
                #endif
            }

            float3 ReconstructViewPos(float2 uv, float linearDepth)
            {
                float2 ndc = uv * 2.0 - 1.0;
                #if defined(_ORTHOGRAPHIC)
                    return float3(ndc.x * _SSAOProjParams.x, ndc.y * _SSAOProjParams.y, -linearDepth);
                #else
                    if (_SSAOCameraParams.z > 0.5)
                        return float3(ndc.x * _SSAOProjParams.x, ndc.y * _SSAOProjParams.y, -linearDepth);
                    return float3(ndc.x * _SSAOProjParams.x * linearDepth, ndc.y * _SSAOProjParams.y * linearDepth, -linearDepth);
                #endif
            }

            float HashNoise(float2 pix)
            {
                #if defined(_BLUE_NOISE)
                    // Low-discrepancy R2-sequence spatial rotation approximating blue noise
                    return frac(dot(pix, float2(0.754877666, 0.569840291)));
                #else
                    // Interleaved gradient noise (Jimenez 2014)
                    return frac(52.9829189 * frac(dot(pix, float2(0.06711056, 0.00583715))));
                #endif
            }

            float3 ReconstructNormalVS(float2 uv, float3 centerPosVS, float centerDepth)
            {
                #if defined(_SOURCE_DEPTH_NORMALS)
                    half3 packedN = SAMPLE_TEXTURE2D(_CameraNormalsTexture, sampler_CameraNormalsTexture, uv).rgb;
                    half3 nWS = _SSAOProjParams.w == 0.0
                        ? packedN * 2.0h - 1.0h
                        : UrpDecodeCameraNormal(packedN);
                    return SafeNormalize(mul((float3x3)_SSAOViewMatrix, (float3)nWS));
                #else
                    float2 dt = _SSAODepthTexelSize.xy;
                    float2 uvR = uv + float2(dt.x, 0.0);
                    float2 uvL = uv - float2(dt.x, 0.0);
                    float2 uvU = uv + float2(0.0, dt.y);
                    float2 uvD = uv - float2(0.0, dt.y);
                    float dR = SampleLinearDepth(uvR);
                    float dL = SampleLinearDepth(uvL);
                    float dU = SampleLinearDepth(uvU);
                    float dD = SampleLinearDepth(uvD);
                    float3 pR = ReconstructViewPos(uvR, dR);
                    float3 pL = ReconstructViewPos(uvL, dL);
                    float3 pU = ReconstructViewPos(uvU, dU);
                    float3 pD = ReconstructViewPos(uvD, dD);
                    float3 dPdx = abs(dR - centerDepth) < abs(centerDepth - dL) ? (pR - centerPosVS) : (centerPosVS - pL);
                    float3 dPdy = abs(dU - centerDepth) < abs(centerDepth - dD) ? (pU - centerPosVS) : (centerPosVS - pD);
                    return SafeNormalize(cross(dPdx, dPdy));
                #endif
            }

            half4 SSAOFrag(Varyings i) : SV_Target
            {
                // At half resolution a fragment lies between four source texels.
                // Depth and its reconstructed position use the center of the
                // selected full-resolution texel. Normals use the original UV.
                float2 centerUV = i.uv;
                if (_SSAOTexelSize.z < _SSAODepthTexelSize.z)
                    centerUV += 0.5 * _SSAODepthTexelSize.xy;
                float centerDepth = SampleLinearDepth(centerUV);
                float farP = max(_SSAOCameraParams.y, 10.0);
                if (centerDepth >= farP * 0.99)
                    return half4(0.0h, 0.5h, 0.5h, 0.5h);

                float falloffDist = max(_SSAOParams.z, 0.1);
                float falloff = saturate(1.0 - centerDepth / falloffDist);
                if (falloff == 0.0)
                    return half4(0.0h, 0.5h, 0.5h, 0.5h);

                float3 P_vs = ReconstructViewPos(centerUV, centerDepth);
                #if defined(_SOURCE_DEPTH_NORMALS)
                    float3 N_vs = ReconstructNormalVS(i.uv, P_vs, centerDepth);
                #else
                    float3 N_vs = ReconstructNormalVS(centerUV, P_vs, centerDepth);
                #endif
                // Keep the hemisphere in world axes, independent of the camera's
                // roll. Only the final projection needs a view-space offset.
                float3 normalWS = mul(N_vs, (float3x3)_SSAOViewMatrix);
                float radius = max(_SSAOParams.y, 0.01);
                float2 invSpan = 0.5 / max(_SSAOProjParams.xy, 1e-5);

                #if defined(_SAMPLE_COUNT_LOW)
                    static const int kSampleCount = 4;
                #elif defined(_SAMPLE_COUNT_HIGH)
                    static const int kSampleCount = 12;
                #else
                    static const int kSampleCount = 8;
                #endif

                // Rotate a stratified sphere per pixel. Reflect samples into the
                // visible hemisphere, then project the actual 3D sample, including z.
                #if defined(_INTERLEAVED_GRADIENT) && defined(_SAMPLE_COUNT_LOW)
                    // Polar and azimuthal phases measured on a rotating tangent
                    // plane. Each ray has a separate interleaved gradient phase.
                    const float2 phases[4] = {
                        float2(0, 238), float2(87, 195), float2(193, 34), float2(145, 4)
                    };
                #else
                    float rotation = HashNoise(floor(i.pos.xy));
                    const float goldenTurn = 0.38196601125;
                #endif
                const float beta = 0.004;
                const float epsilon = 0.0001;
                float aoSum = 0.0;
                for (int k = 0; k < kSampleCount; ++k)
                {
                    float t = (float)k / kSampleCount;
                    #if defined(_INTERLEAVED_GRADIENT) && defined(_SAMPLE_COUNT_LOW)
                        float noise = HashNoise(i.pos.xy + k * float2(2.083, 4.867));
                        float2 phase = frac(noise + phases[k] * (1.0 / 256.0));
                        float z = 2.0 * phase.x - 1.0;
                        float theta = phase.y * 6.28318530718;
                    #else
                        float z = 2.0 * ((k + 0.5) / kSampleCount) - 1.0;
                        float theta = (rotation + k * goldenTurn) * 6.28318530718;
                    #endif
                    float3 ray = float3(sqrt(saturate(1.0 - z * z)) * float2(cos(theta), sin(theta)), z);
                    ray = dot(ray, normalWS) < 0.0 ? -ray : ray;
                    ray = mul((float3x3)_SSAOViewMatrix, ray);
                    #if defined(_BLUE_NOISE)
                        float extent = lerp(0.1, 1.0, t * t);
                    #else
                        float extent = sqrt((k + 1.0) / kSampleCount);
                    #endif
                    float3 target = P_vs + ray * (radius * extent);
                    float divisor = _SSAOCameraParams.z > 0.5 ? 1.0 : max(-target.z, 1e-5);
                    float2 sampleUV = 0.5 + target.xy * invSpan / divisor;
                    // Reconstruct at the same viewport point as the depth fetch.
                    // Older direct blits with remapped normals (mode zero) expose
                    // extended rays, while the camera pass supplies a bounded view.
                    float2 depthUV = saturate(sampleUV);
                    if (_SSAOProjParams.w != 0.0)
                        sampleUV = depthUV;
                    float sampleDepth = SampleLinearDepth(depthUV);
                    if (sampleDepth >= farP * 0.99 || abs(target.z + sampleDepth) >= radius)
                        continue;
                    float3 v = ReconstructViewPos(sampleUV, sampleDepth) - P_vs;
                    aoSum += max(dot(v, N_vs) - beta * centerDepth, 0.0) / (dot(v, v) + epsilon);
                }

                float obscurance = aoSum * radius * _SSAOParams.x * (falloff * falloff) / kSampleCount;
                return half4(pow(saturate(obscurance), 0.6), 0.5 * normalWS + 0.5);
            }
            ENDHLSL
        }

        // Pass 1: 5-tap Bilateral Horizontal Blur (BlurQuality.High, no keywords)
        Pass
        {
            Name "SSAO_Bilateral_HorizontalBlur"
            HLSLPROGRAM
            #pragma vertex SSAOVert
            #pragma fragment FragBilateralH

            half4 FragBilateralH(Varyings i) : SV_Target
            {
                return BilateralBlur(i.uv, float2(_SSAOTexelSize.x, 0.0), false);
            }
            ENDHLSL
        }

        // Pass 2: 5-tap Bilateral Vertical Blur (BlurQuality.High, no keywords)
        Pass
        {
            Name "SSAO_Bilateral_VerticalBlur"
            HLSLPROGRAM
            #pragma vertex SSAOVert
            #pragma fragment FragBilateralV

            half4 FragBilateralV(Varyings i) : SV_Target
            {
                return BilateralBlur(i.uv, float2(0.0, _SSAOTexelSize.y), false);
            }
            ENDHLSL
        }

        // Pass 3: Bilateral Final Upsample/Resolve (BlurQuality.High, no keywords)
        Pass
        {
            Name "SSAO_Bilateral_FinalBlur"
            HLSLPROGRAM
            #pragma vertex SSAOVert
            #pragma fragment FragBilateralFinal

            half4 FragBilateralFinal(Varyings i) : SV_Target
            {
                return BilateralBlur(i.uv, _SSAOTexelSize.xy, true);
            }
            ENDHLSL
        }

        // Pass 4: 4-tap Gaussian Horizontal Blur (BlurQuality.Medium, no keywords)
        Pass
        {
            Name "SSAO_Gaussian_HorizontalBlur"
            HLSLPROGRAM
            #pragma vertex SSAOVert
            #pragma fragment FragGaussH

            half4 FragGaussH(Varyings i) : SV_Target
            {
                return GaussianBlur(i.uv, float2(_SSAOTexelSize.x, 0)).xxxx;
            }
            ENDHLSL
        }

        // Pass 5: 4-tap Gaussian Vertical Blur (BlurQuality.Medium, no keywords)
        Pass
        {
            Name "SSAO_Gaussian_VerticalBlur"
            HLSLPROGRAM
            #pragma vertex SSAOVert
            #pragma fragment FragGaussV

            half4 FragGaussV(Varyings i) : SV_Target
            {
                return (1.0 - GaussianBlur(i.uv, float2(0, _SSAOTexelSize.y))).xxxx;
            }
            ENDHLSL
        }

        // Pass 6: Kawase Blur (BlurQuality.Low, no keywords)
        Pass
        {
            Name "SSAO_Kawase"
            HLSLPROGRAM
            #pragma vertex SSAOVert
            #pragma fragment FragKawase

            half4 FragKawase(Varyings i) : SV_Target
            {
                float2 step = _SSAOTexelSize.xy * 0.5;
                float ao = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + step).r
                         + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv - step).r
                         + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + float2(step.x, -step.y)).r
                         + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + float2(-step.x, step.y)).r;
                return (1.0 - 0.25 * ao).xxxx;
            }
            ENDHLSL
        }

        // Pass 7: Multiplicative AfterOpaque Composite (Blend Zero SrcColor, no keywords)
        Pass
        {
            Name "SSAO_Bilateral_AfterOpaque"
            Blend Zero SrcColor
            HLSLPROGRAM
            #pragma vertex SSAOVert
            #pragma fragment FragAfterOpaque

            half4 FragAfterOpaque(Varyings i) : SV_Target
            {
                half ao = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                return half4(ao, ao, ao, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
