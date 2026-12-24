Shader "Hidden/Light2D"
{
    Properties
    {
        _LightCookieTex ("Cookie", 2D) = "white" {}
        _ShadowTex ("Shadow Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        _SrcBlend ("SrcBlend", Float) = 1
        _DstBlend ("DstBlend", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend [_SrcBlend] [_DstBlend]

        // Pass 0: Global Light2D (fullscreen fill into active blend style buffer)
        Pass
        {
            Name "GlobalLight2D"
            Blend One One
            HLSLPROGRAM
            #pragma vertex GlobalVert
            #pragma fragment GlobalFrag
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_0
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_1
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_2
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_3
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            float4 _LightColor;

            struct Attributes { float3 pos : POSITION; };
            struct Varyings   { float4 pos : SV_POSITION; };

            Varyings GlobalVert(Attributes v)
            {
                Varyings o;
                o.pos = float4(v.pos.xy, 0.5, 1.0);
                return o;
            }

            FragmentOutput GlobalFrag(Varyings i)
            {
                return ToFragmentOutput(half4((half3)_LightColor.rgb, 1.0h));
            }
            ENDHLSL
        }

        // Pass 1: Point / Spot / Sprite Light2D (radial + cone angle + _FalloffLookup + optional cookie + optional normal map + optional 2D shadow + optional volumetric)
        Pass
        {
            Name "PointLight2D"
            HLSLPROGRAM
            #pragma vertex PointVert
            #pragma fragment PointFrag
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_0
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_1
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_2
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_3
            #pragma multi_compile_local _ USE_POINT_LIGHT_COOKIES
            #pragma multi_compile_local _ USE_ADDITIVE_BLENDING
            #pragma multi_compile_local _ USE_NORMAL_MAP
            #pragma multi_compile_local _ LIGHT_QUALITY_FAST
            #pragma multi_compile_local _ USE_SHADOW_MAP
            #pragma multi_compile_local _ USE_VOLUMETRIC
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            TEXTURE2D(_LightCookieTex); SAMPLER(sampler_LightCookieTex);
            TEXTURE2D(_ShadowTex);      SAMPLER(sampler_ShadowTex);
            TEXTURE2D(_NormalMap);      SAMPLER(sampler_NormalMap);
            TEXTURE2D(_LightLookup); SAMPLER(sampler_LightLookup);
            TEXTURE2D(_FalloffLookup);  SAMPLER(sampler_FalloffLookup);

            float4 _LightColor;
            float4 _LightPos;          // xyz: world pos, w: normalMapDistance
            float4 _LightRadii;        // x: inner, y: outer, z: outer-inner, w: falloffIntensity
            float4 _LightAngles;       // x: inner/2 radians, y: outer/2 radians, z: outerAngleDeg, w: hasConeAngle
            float4 _LightCookieUVRect; // xy: offset, zw: scale
            float4 _Light2DParams;     // x: shadowIntensity, y: volumeOpacity, z: isSpriteLight, w: normalMapDistance

            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 pos       : SV_POSITION;
                float2 localXY   : TEXCOORD0;
                float2 uv        : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float3 posWS     : TEXCOORD3;
                #if defined(USE_NORMAL_MAP) && defined(LIGHT_QUALITY_FAST) && !defined(USE_VOLUMETRIC)
                    float3 lightDirFast : TEXCOORD4;
                #endif
            };

            Varyings PointVert(Attributes v)
            {
                Varyings o;
                o.posWS = TransformObjectToWorld(v.pos);
                o.pos = TransformObjectToHClip(v.pos);
                o.pos.z = 0.5 * o.pos.w;
                o.localXY = v.pos.xy;
                o.uv = v.uv;
                float4 ndc = o.pos * 0.5;
                o.screenPos.xy = float2(ndc.x, ndc.y * _ProjectionParams.x) + ndc.w;
                o.screenPos.zw = o.pos.zw;
                #if defined(USE_NORMAL_MAP) && defined(LIGHT_QUALITY_FAST) && !defined(USE_VOLUMETRIC)
                    float3 planeNormal = -GetViewForwardDir();
                    float3 lightDelta = _LightPos.xyz - o.posWS;
                    float3 projectedLight = _LightPos.xyz - (dot(lightDelta, planeNormal) - max(_Light2DParams.w, 0.001)) * planeNormal;
                    o.lightDirFast = projectedLight - o.posWS;
                #endif
                return o;
            }

            float2 PointLookupUV(float2 local)
            {
                // Integer-centered 256x256 light lookup, including point cookies.
                return 0.5 * (local + 1.0) + 0.5 / 256.0;
            }

            FragmentOutput PointFrag(Varyings i)
            {
                float atten = 1.0;
                if (_Light2DParams.z < 0.5)
                {
                    float2 uv = PointLookupUV(i.localXY);
                    float2 lookup = SAMPLE_TEXTURE2D(_LightLookup, sampler_LightLookup, uv).rg;
                    float innerNorm = saturate(_LightRadii.x / max(_LightRadii.y, 0.0001));
                    float radialAtten = saturate(lookup.r / max(1.0 - innerNorm, 0.0001));
                    float angleAtten = 1.0;
                    if (_LightAngles.w > 0.5 && _LightAngles.x < 3.14159265359)
                    {
                        float angle = lookup.g * 3.14159265359;
                        angleAtten = saturate((_LightAngles.y - angle) / max(_LightAngles.y - _LightAngles.x, 0.0001));
                    }

                    // Sample URP 17 _FalloffLookup (R8G8B8A8_SRGB -> GPU linear)
                    float linearAtten = saturate(radialAtten * angleAtten);
                    atten = SAMPLE_TEXTURE2D(_FalloffLookup, sampler_FalloffLookup, float2(linearAtten, saturate(_LightRadii.w))).r;
                }

                half3 lightRgb = (half3)_LightColor.rgb;

                // Sprite lights always sample _LightCookieTex without requiring USE_POINT_LIGHT_COOKIES;
                // Point lights only enable USE_POINT_LIGHT_COOKIES when lightCookieSprite != null.
                if (_Light2DParams.z > 0.5)
                {
                    float2 cookieUV = i.uv * _LightCookieUVRect.zw + _LightCookieUVRect.xy;
                    half4 cookie = SAMPLE_TEXTURE2D(_LightCookieTex, sampler_LightCookieTex, cookieUV);
                    lightRgb *= cookie.rgb;
                    atten *= (float)cookie.a;
                }
                #if defined(USE_POINT_LIGHT_COOKIES)
                else
                {
                    float2 cookieUV = PointLookupUV(i.localXY) * _LightCookieUVRect.zw + _LightCookieUVRect.xy;
                    half4 cookie = SAMPLE_TEXTURE2D(_LightCookieTex, sampler_LightCookieTex, cookieUV);
                    lightRgb *= cookie.rgb;
                    atten *= (float)cookie.a;
                }
                #endif

                float2 screenUV = i.screenPos.xy / max(i.screenPos.w, 1e-5);

                #if defined(USE_NORMAL_MAP) && !defined(USE_VOLUMETRIC)
                    half3 surfNormal = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, screenUV).rgb * 2.0h - 1.0h;
                    float3 planeNormal = -GetViewForwardDir();
                    #if defined(LIGHT_QUALITY_FAST)
                        half3 lightDir = (half3)SafeNormalize(i.lightDirFast);
                    #else
                        float3 lightDelta = _LightPos.xyz - i.posWS;
                        float3 projectedLight = _LightPos.xyz - (dot(lightDelta, planeNormal) - max(_Light2DParams.w, 0.001)) * planeNormal;
                        half3 lightDir = (half3)SafeNormalize(projectedLight - i.posWS);
                    #endif
                    lightRgb *= saturate(dot(lightDir, surfNormal));
                #endif

                #if defined(USE_SHADOW_MAP)
                    half rem = saturate(1.0h - (half)_Light2DParams.x);
                    if (rem < 1.0h)
                    {
                        half vis = SAMPLE_TEXTURE2D(_ShadowTex, sampler_ShadowTex, screenUV).r;
                        lightRgb = lightRgb * vis + lightRgb * rem * (1.0h - vis);
                    }
                #endif

                #if defined(USE_VOLUMETRIC)
                    if (_Light2DParams.z > 0.5)
                    {
                        // Non-Point (Sprite) volumetric uses Blend SrcAlpha One with un-premultiplied RGB
                        return ToFragmentOutput(half4(lightRgb, saturate((half)(atten * saturate(_Light2DParams.y)))));
                    }
                    atten *= saturate(_Light2DParams.y);
                    return ToFragmentOutput(half4(lightRgb * (half)atten, 1.0h));
                #elif defined(USE_ADDITIVE_BLENDING)
                    return ToFragmentOutput(half4(lightRgb * (half)atten, 1.0h));
                #else
                    return ToFragmentOutput(half4(lightRgb, saturate((half)atten)));
                #endif
            }
            ENDHLSL
        }

        // Pass 2: Freeform / Parametric polygon Light2D (vertex color alpha encodes core=1 -> outer falloff rim=0)
        Pass
        {
            Name "ShapeLight2D"
            HLSLPROGRAM
            #pragma vertex ShapeVert
            #pragma fragment ShapeFrag
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_0
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_1
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_2
            #pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_3
            #pragma multi_compile_local _ USE_ADDITIVE_BLENDING
            #pragma multi_compile_local _ USE_NORMAL_MAP
            #pragma multi_compile_local _ LIGHT_QUALITY_FAST
            #pragma multi_compile_local _ USE_SHADOW_MAP
            #pragma multi_compile_local _ USE_VOLUMETRIC
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            TEXTURE2D(_ShadowTex);     SAMPLER(sampler_ShadowTex);
            TEXTURE2D(_NormalMap);     SAMPLER(sampler_NormalMap);
            TEXTURE2D(_FalloffLookup); SAMPLER(sampler_FalloffLookup);

            float4 _LightColor;
            float4 _LightPos;
            float4 _LightRadii;
            float4 _Light2DParams; // x: shadowIntensity, y: volumeOpacity, z: unused, w: normalMapDistance

            struct Attributes
            {
                float3 pos   : POSITION;
                half4  color : COLOR;
            };

            struct Varyings
            {
                float4 pos       : SV_POSITION;
                half   falloff   : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float3 posWS     : TEXCOORD2;
                #if defined(USE_NORMAL_MAP) && defined(LIGHT_QUALITY_FAST) && !defined(USE_VOLUMETRIC)
                    float3 lightDirFast : TEXCOORD3;
                #endif
            };

            Varyings ShapeVert(Attributes v)
            {
                Varyings o;
                o.posWS = TransformObjectToWorld(v.pos);
                o.pos = TransformObjectToHClip(v.pos);
                o.pos.z = 0.5 * o.pos.w;
                o.falloff = v.color.a;
                float4 ndc = o.pos * 0.5;
                o.screenPos.xy = float2(ndc.x, ndc.y * _ProjectionParams.x) + ndc.w;
                o.screenPos.zw = o.pos.zw;
                #if defined(USE_NORMAL_MAP) && defined(LIGHT_QUALITY_FAST) && !defined(USE_VOLUMETRIC)
                    float3 planeNormal = -GetViewForwardDir();
                    float3 lightDelta = _LightPos.xyz - o.posWS;
                    float3 projectedLight = _LightPos.xyz - (dot(lightDelta, planeNormal) - max(_Light2DParams.w, 0.001)) * planeNormal;
                    o.lightDirFast = projectedLight - o.posWS;
                #endif
                return o;
            }

            FragmentOutput ShapeFrag(Varyings i)
            {
                float linearAtten = saturate((float)i.falloff);
                float atten = SAMPLE_TEXTURE2D(_FalloffLookup, sampler_FalloffLookup, float2(linearAtten, saturate(_LightRadii.w))).r;

                half3 lightRgb = (half3)_LightColor.rgb;
                float2 screenUV = i.screenPos.xy / max(i.screenPos.w, 1e-5);

                #if defined(USE_NORMAL_MAP) && !defined(USE_VOLUMETRIC)
                    half3 surfNormal = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, screenUV).rgb * 2.0h - 1.0h;
                    float3 planeNormal = -GetViewForwardDir();
                    #if defined(LIGHT_QUALITY_FAST)
                        half3 lightDir = (half3)SafeNormalize(i.lightDirFast);
                    #else
                        float3 lightDelta = _LightPos.xyz - i.posWS;
                        float3 projectedLight = _LightPos.xyz - (dot(lightDelta, planeNormal) - max(_Light2DParams.w, 0.001)) * planeNormal;
                        half3 lightDir = (half3)SafeNormalize(projectedLight - i.posWS);
                    #endif
                    lightRgb *= saturate(dot(lightDir, surfNormal));
                #endif

                #if defined(USE_SHADOW_MAP)
                    half rem = saturate(1.0h - (half)_Light2DParams.x);
                    if (rem < 1.0h)
                    {
                        half vis = SAMPLE_TEXTURE2D(_ShadowTex, sampler_ShadowTex, screenUV).r;
                        lightRgb = lightRgb * vis + lightRgb * rem * (1.0h - vis);
                    }
                #endif

                #if defined(USE_VOLUMETRIC)
                    // Non-Point (Freeform/Parametric) volumetric uses Blend SrcAlpha One with un-premultiplied RGB
                    return ToFragmentOutput(half4(lightRgb, saturate((half)(atten * saturate(_Light2DParams.y)))));
                #elif defined(USE_ADDITIVE_BLENDING)
                    return ToFragmentOutput(half4(lightRgb * (half)atten, 1.0h));
                #else
                    return ToFragmentOutput(half4(lightRgb, saturate((half)atten)));
                #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
