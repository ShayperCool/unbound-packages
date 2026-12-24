Shader "Universal Render Pipeline/Nature/SpeedTree7"
{
    Properties
    {
        _Color ("_Color", Color) = (1, 1, 1, 1)
        _HueVariation ("_HueVariation", Color) = (1, 0.5, 0, 0.1)
        _MainTex ("_MainTex", 2D) = "white" {}
        _DetailTex ("_DetailTex", 2D) = "black" {}
        _BumpMap ("_BumpMap", 2D) = "bump" {}
        _Cutoff ("_Cutoff", Range(0.0, 1.0)) = 0.333
        _Cull ("_Cull", Int) = 2
        _WindQuality ("_WindQuality", Range(0.0, 1.0)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "SceneSelectionPass"
            Tags { "LightMode" = "SceneSelectionPass" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Color;
            CBUFFER_END
            struct Attributes { float4 pos : POSITION; float3 norm : NORMAL; half4 col : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float3 normWS : TEXCOORD0; half4 col : COLOR; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; o.pos = TransformObjectToHClip(v.pos.xyz); o.normWS = TransformObjectToWorldNormal(v.norm); o.col = v.col; o.uv = v.uv; return o; }
            half4 Frag(Varyings i) : SV_Target {
                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half4 tint = (length(_BaseColor.rgb) > 0.0001h) ? _BaseColor : ((length(_Color.rgb) > 0.0001h) ? _Color : half4(1,1,1,1));
                half4 c = baseTex * tint;
                
                return c;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Color;
            CBUFFER_END
            struct Attributes { float4 pos : POSITION; float3 norm : NORMAL; half4 col : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float3 normWS : TEXCOORD0; half4 col : COLOR; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; o.pos = TransformObjectToHClip(v.pos.xyz); o.normWS = TransformObjectToWorldNormal(v.norm); o.col = v.col; o.uv = v.uv; return o; }
            half4 Frag(Varyings i) : SV_Target {
                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half4 tint = (length(_BaseColor.rgb) > 0.0001h) ? _BaseColor : ((length(_Color.rgb) > 0.0001h) ? _Color : half4(1,1,1,1));
                half4 c = baseTex * tint;
                
                return c;
            }
            ENDHLSL
        }
        Pass
        {
            Name "UniversalGBuffer"
            Tags { "LightMode" = "UniversalGBuffer" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Color;
            CBUFFER_END
            struct Attributes { float4 pos : POSITION; float3 norm : NORMAL; half4 col : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float3 normWS : TEXCOORD0; half4 col : COLOR; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; o.pos = TransformObjectToHClip(v.pos.xyz); o.normWS = TransformObjectToWorldNormal(v.norm); o.col = v.col; o.uv = v.uv; return o; }
            half4 Frag(Varyings i) : SV_Target {
                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half4 tint = (length(_BaseColor.rgb) > 0.0001h) ? _BaseColor : ((length(_Color.rgb) > 0.0001h) ? _Color : half4(1,1,1,1));
                half4 c = baseTex * tint;
                
                return c;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
