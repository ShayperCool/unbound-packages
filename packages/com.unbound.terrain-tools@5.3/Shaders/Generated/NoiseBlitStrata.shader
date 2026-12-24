Shader "Hidden/TerrainTools/Noise/NoiseBlit/NoiseBlitStrata"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Strata/Perlin.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Strata/Billow.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Strata/Ridge.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Strata/Value.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Strata/Voronoi.hlsl"

        sampler2D _MainTex;
        sampler2D _NoiseTex;
        float _UVY;
        float4x4 _NoiseTransform;
        float4 _NoiseTranslation;
        float4 _NoiseScale;
        float4 _NoiseRotation;

        float _StrataOctaves;
        float _StrataAmplitude;
        float _StrataFrequency;
        float _StrataPersistence;
        float _StrataLacunarity;
        float _StrataWarpIterations;
        float _StrataWarpStrength;
        float4 _StrataWarpOffsets;
        float _StrataStrataOffset;
        float _StrataStrataScale;
        

        struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
        struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

        v2f vert(appdata v)
        {
            v2f o;
            o.vertex = UnityObjectToClipPos(v.vertex);
            o.uv = v.uv;
            return o;
        }
        ENDCG

        Pass
        {
            Name "PerlinStrata1D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = PerlinStrata(pos.xz, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "PerlinStrata2D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = PerlinStrata(pos.xz, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "PerlinStrata3D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = PerlinStrata(pos, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "BillowStrata1D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = BillowStrata(pos.xz, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "BillowStrata2D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = BillowStrata(pos.xz, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "BillowStrata3D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = BillowStrata(pos, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "RidgeStrata1D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = RidgeStrata(pos.xz, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "RidgeStrata2D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = RidgeStrata(pos.xz, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "RidgeStrata3D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = RidgeStrata(pos, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ValueStrata1D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = ValueStrata(pos.xz, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ValueStrata2D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = ValueStrata(pos.xz, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ValueStrata3D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = ValueStrata(pos, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "VoronoiStrata1D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = VoronoiStrata(pos.xz, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "VoronoiStrata2D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = VoronoiStrata(pos.xz, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "VoronoiStrata3D"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ USE_NOISE_TEXTURE USE_HEIGHTMAP_Y
            float4 frag(v2f i) : SV_Target
            {
                float3 p = float3(i.uv.x, _UVY, i.uv.y);
            #ifdef USE_NOISE_TEXTURE
                p = tex2D(_NoiseTex, i.uv).rgb;
            #elif defined(USE_HEIGHTMAP_Y)
                p.y = tex2D(_NoiseTex, i.uv).r;
            #endif
                float3 pos = mul(_NoiseTransform, float4(p, 1.0)).xyz;
                float n = VoronoiStrata(pos, max(_StrataOctaves, 1.0), _StrataAmplitude > 0.0 ? _StrataAmplitude : 0.5, _StrataFrequency > 0.0 ? _StrataFrequency : 1.0, _StrataPersistence > 0.0 ? _StrataPersistence : 0.5, _StrataLacunarity > 0.0 ? _StrataLacunarity : 2.0, _StrataWarpIterations, _StrataWarpStrength, _StrataWarpOffsets, _StrataStrataOffset, _StrataStrataScale);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
    }
}
