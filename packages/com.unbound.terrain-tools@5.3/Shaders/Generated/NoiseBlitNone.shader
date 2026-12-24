Shader "Hidden/TerrainTools/Noise/NoiseBlit/NoiseBlitNone"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/None/Perlin.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/None/Billow.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/None/Ridge.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/None/Value.hlsl"
        #include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/None/Voronoi.hlsl"

        sampler2D _MainTex;
        sampler2D _NoiseTex;
        float _UVY;
        float4x4 _NoiseTransform;
        float4 _NoiseTranslation;
        float4 _NoiseScale;
        float4 _NoiseRotation;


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
            Name "PerlinNone1D"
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
                float n = PerlinNone(pos.xz);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "PerlinNone2D"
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
                float n = PerlinNone(pos.xz);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "PerlinNone3D"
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
                float n = PerlinNone(pos);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "BillowNone1D"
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
                float n = BillowNone(pos.xz);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "BillowNone2D"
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
                float n = BillowNone(pos.xz);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "BillowNone3D"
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
                float n = BillowNone(pos);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "RidgeNone1D"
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
                float n = RidgeNone(pos.xz);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "RidgeNone2D"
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
                float n = RidgeNone(pos.xz);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "RidgeNone3D"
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
                float n = RidgeNone(pos);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ValueNone1D"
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
                float n = ValueNone(pos.xz);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ValueNone2D"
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
                float n = ValueNone(pos.xz);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ValueNone3D"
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
                float n = ValueNone(pos);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "VoronoiNone1D"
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
                float n = VoronoiNone(pos.xz);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "VoronoiNone2D"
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
                float n = VoronoiNone(pos.xz);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "VoronoiNone3D"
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
                float n = VoronoiNone(pos);
                return float4(n, n, n, 1.0);
            }
            ENDCG
        }
    }
}
