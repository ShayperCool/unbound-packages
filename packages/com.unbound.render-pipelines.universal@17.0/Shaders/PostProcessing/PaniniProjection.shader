Shader "Hidden/Universal Render Pipeline/PaniniProjection"
{
    Properties
    {

    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "Panini Projection"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _GENERIC _UNIT_DISTANCE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            // xy: rectilinear half-extents at z=1, z: projection distance d in (0, 1], w: cropToFit scale
            float4 _Params;

            struct Attributes
            {
                float4 pos : POSITION;
                float2 uv  : TEXCOORD0;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.uv = v.uv;
                return o;
            }

            // Generic cylindrical-stereographic inverse projection (0 < d < 1).
            float2 Panini_Generic(float2 view_pos, float d)
            {
                float view_dist = 1.0 + d;
                float view_hyp_sq = view_pos.x * view_pos.x + view_dist * view_dist;

                float isect_D = view_pos.x * d;
                float isect_discrim = max(view_hyp_sq - isect_D * isect_D, 0.0);

                float cyl_dist_minus_d = (-isect_D * view_pos.x + view_dist * sqrt(isect_discrim)) / view_hyp_sq;
                float cyl_dist = cyl_dist_minus_d + d;

                float2 cyl_pos = view_pos * (cyl_dist / view_dist);
                float denom = cyl_dist - d;
                if (abs(denom) < 1e-6)
                    denom = denom >= 0.0 ? 1e-6 : -1e-6;
                return cyl_pos / denom;
            }

            // Stereographic cylindrical fast path (d == 1).
            float2 Panini_UnitDistance(float2 view_pos)
            {
                const float d = 1.0;
                const float view_dist = 2.0;
                const float view_dist_sq = 4.0;

                float view_hyp = sqrt(view_pos.x * view_pos.x + view_dist_sq);
                float cyl_hyp = view_hyp - (view_pos.x * view_pos.x) / view_hyp;
                float cyl_hyp_frac = cyl_hyp / view_hyp;
                float cyl_dist = view_dist * cyl_hyp_frac;

                float2 cyl_pos = view_pos * cyl_hyp_frac;
                float denom = cyl_dist - d;
                if (abs(denom) < 1e-6)
                    denom = denom >= 0.0 ? 1e-6 : -1e-6;
                return cyl_pos / denom;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                #if defined(_GENERIC) || defined(_UNIT_DISTANCE)
                    float2 view_pos = (2.0 * i.uv - 1.0) * _Params.xy * _Params.w;
                    #if defined(_UNIT_DISTANCE)
                        float2 proj_pos = Panini_UnitDistance(view_pos);
                    #else
                        float2 proj_pos = Panini_Generic(view_pos, _Params.z);
                    #endif
                    float2 proj_ndc = proj_pos / max(_Params.xy, float2(1e-6, 1e-6));
                    float2 coords = proj_ndc * 0.5 + 0.5;
                    return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, coords);
                #else
                    return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
