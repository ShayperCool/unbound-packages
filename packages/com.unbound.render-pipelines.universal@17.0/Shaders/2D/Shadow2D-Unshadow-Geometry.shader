Shader "Hidden/Shadow2DUnshadowGeometry"
{
    Properties
    {
        _ShadowColorMask ("_ShadowColorMask", Int) = 15
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Shadow2DUnshadowGeometry"
            Cull Off
            ZWrite Off
            ZTest Always
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float3 pos : POSITION; };
            struct Varyings { float4 pos : SV_POSITION; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos);
                o.pos.z = 0.5 * o.pos.w;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Restore unshadowed value (1.0) inside non-self-shadowing caster silhouettes.
                return half4(1.0h, 1.0h, 1.0h, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
