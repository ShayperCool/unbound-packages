Shader "Hidden/TerrainTools/Filters"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        sampler2D _Splatmap;
        float _Add;
        float4 _ClampRange;
        float _Complement;
        float _Max;
        float _Min;
        float _Multiply;
        float _Pow;
        float4 _RemapRanges;
        float4 _SharpnessRanges;
        int _LayerIndex;

        struct appdata
        {
            float4 vertex : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct v2f
        {
            float4 vertex : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        v2f vert(appdata v)
        {
            v2f o;
            o.vertex = UnityObjectToClipPos(v.vertex);
            o.uv = v.uv;
            return o;
        }
        ENDCG

        // Pass 0: Abs
        Pass
        {
            Name "Abs"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float v = abs(tex2D(_MainTex, i.uv).r);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        // Pass 1: Add
        Pass
        {
            Name "Add"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float v = tex2D(_MainTex, i.uv).r + _Add;
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        // Pass 2: Clamp
        Pass
        {
            Name "Clamp"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float v = clamp(tex2D(_MainTex, i.uv).r, _ClampRange.x, _ClampRange.y);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        // Pass 3: Complement
        Pass
        {
            Name "Complement"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float x = tex2D(_MainTex, i.uv).r;
                float v = lerp(x, 1.0 - x, _Complement);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        // Pass 4: Max
        Pass
        {
            Name "Max"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float v = max(tex2D(_MainTex, i.uv).r, _Max);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        // Pass 5: Min
        Pass
        {
            Name "Min"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float v = min(tex2D(_MainTex, i.uv).r, _Min);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        // Pass 6: Negate
        Pass
        {
            Name "Negate"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float v = -tex2D(_MainTex, i.uv).r;
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        // Pass 7: Power
        Pass
        {
            Name "Power"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float v = pow(max(tex2D(_MainTex, i.uv).r, 0.0), _Pow);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        // Pass 8: Remap
        Pass
        {
            Name "Remap"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float x = tex2D(_MainTex, i.uv).r;
                float denom = _RemapRanges.y - _RemapRanges.x;
                float t = abs(denom) > 1e-6 ? (x - _RemapRanges.x) / denom : 0.0;
                float v = lerp(_RemapRanges.z, _RemapRanges.w, t);
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        // Pass 9: Multiply
        Pass
        {
            Name "Multiply"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float v = tex2D(_MainTex, i.uv).r * _Multiply;
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }

        // Pass 10: Layer
        Pass
        {
            Name "Layer"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float baseMask = tex2D(_MainTex, i.uv).r;
                float4 splat = tex2D(_Splatmap, i.uv);
                float ch = (_LayerIndex == 0) ? splat.r : ((_LayerIndex == 1) ? splat.g : ((_LayerIndex == 2) ? splat.b : splat.a));
                float lo = _SharpnessRanges.x;
                float hi = max(_SharpnessRanges.y, lo + 1e-5);
                float m = saturate((ch - lo) / (hi - lo));
                float v = baseMask * m;
                return float4(v, v, v, 1.0);
            }
            ENDCG
        }
    }
}
