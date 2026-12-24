Shader "Hidden/TerrainTools/Noise/NoiseBlit/NoiseBlitFbm"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Fbm/Perlin.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Fbm/Billow.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Fbm/Ridge.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Fbm/Value.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Fbm/Voronoi.hlsl"

        sampler2D _MainTex;
        sampler2D _NoiseTex;
        float _UVY;
        float4x4 _NoiseTransform;
        float4 _NoiseTranslation;
        float4 _NoiseScale;
        float4 _NoiseRotation;

        float _FbmOctaves;
        float _FbmAmplitude;
        float _FbmFrequency;
        float _FbmPersistence;
        float _FbmLacunarity;
        float _FbmWarpIterations;
        float _FbmWarpStrength;
        float4 _FbmWarpOffsets;
        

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
            Name "PerlinFbm1D"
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
                float n = PerlinFbm(pos.xz, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "PerlinFbm2D"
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
                float n = PerlinFbm(pos.xz, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "PerlinFbm3D"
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
                float n = PerlinFbm(pos, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "BillowFbm1D"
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
                float n = BillowFbm(pos.xz, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "BillowFbm2D"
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
                float n = BillowFbm(pos.xz, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "BillowFbm3D"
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
                float n = BillowFbm(pos, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "RidgeFbm1D"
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
                float n = RidgeFbm(pos.xz, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "RidgeFbm2D"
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
                float n = RidgeFbm(pos.xz, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "RidgeFbm3D"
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
                float n = RidgeFbm(pos, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ValueFbm1D"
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
                float n = ValueFbm(pos.xz, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ValueFbm2D"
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
                float n = ValueFbm(pos.xz, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ValueFbm3D"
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
                float n = ValueFbm(pos, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "VoronoiFbm1D"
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
                float n = VoronoiFbm(pos.xz, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "VoronoiFbm2D"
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
                float n = VoronoiFbm(pos.xz, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "VoronoiFbm3D"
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
                float n = VoronoiFbm(pos, max(_FbmOctaves, 1.0), _FbmAmplitude > 0.0 ? _FbmAmplitude : 0.5, _FbmFrequency > 0.0 ? _FbmFrequency : 1.0, _FbmPersistence > 0.0 ? _FbmPersistence : 0.5, _FbmLacunarity > 0.0 ? _FbmLacunarity : 2.0, _FbmWarpIterations, _FbmWarpStrength, _FbmWarpOffsets);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
    }
}
