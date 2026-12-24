Shader "ProBuilder/Diffuse Texture Blend"
{
    Properties
    {
        _FirstTex ("Texture 1 (R)", 2D) = "white" {}
        _SecondTex ("Texture 2 (G)", 2D) = "white" {}
        _ThirdTex ("Texture 3 (B)", 2D) = "white" {}
        _FourthTex ("Texture 4 (A)", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _FirstTex;
            sampler2D _SecondTex;
            sampler2D _ThirdTex;
            sampler2D _FourthTex;
            float4 _MainLightPosition;
            fixed4 _MainLightColor;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 worldNormal : TEXCOORD1; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c0 = tex2D(_FirstTex, i.uv);
                fixed4 c1 = tex2D(_SecondTex, i.uv);
                fixed4 c2 = tex2D(_ThirdTex, i.uv);
                fixed4 c3 = tex2D(_FourthTex, i.uv);
                float sum = max(0.0001, i.color.r + i.color.g + i.color.b + i.color.a);
                fixed3 albedo = (c0.rgb * i.color.r + c1.rgb * i.color.g + c2.rgb * i.color.b + c3.rgb * i.color.a) / sum;
                float nSq = dot(i.worldNormal, i.worldNormal);
                float3 n = nSq > 1e-8 ? i.worldNormal * rsqrt(nSq) : float3(0.0, 1.0, 0.0);
                float3 rawLight = _MainLightPosition.xyz;
                float lSq = dot(rawLight, rawLight);
                float ndotl = lSq > 1e-8 ? max(0.0, dot(n, rawLight * rsqrt(lSq))) : 0.0;
                return fixed4(albedo * (UNITY_LIGHTMODEL_AMBIENT.rgb + _MainLightColor.rgb * ndotl), 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; };
            v2f vertShadow(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); return o; }
            fixed4 fragShadow(v2f i) : SV_Target { return 0; }
            ENDCG
        }
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardBase"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _FirstTex;
            sampler2D _SecondTex;
            sampler2D _ThirdTex;
            sampler2D _FourthTex;
            fixed4 _LightColor0;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 worldNormal : TEXCOORD1; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c0 = tex2D(_FirstTex, i.uv);
                fixed4 c1 = tex2D(_SecondTex, i.uv);
                fixed4 c2 = tex2D(_ThirdTex, i.uv);
                fixed4 c3 = tex2D(_FourthTex, i.uv);
                float sum = max(0.0001, i.color.r + i.color.g + i.color.b + i.color.a);
                fixed3 albedo = (c0.rgb * i.color.r + c1.rgb * i.color.g + c2.rgb * i.color.b + c3.rgb * i.color.a) / sum;
                float nSq = dot(i.worldNormal, i.worldNormal);
                float3 n = nSq > 1e-8 ? i.worldNormal * rsqrt(nSq) : float3(0.0, 1.0, 0.0);
                float3 rawLight = _WorldSpaceLightPos0.xyz;
                float lSq = dot(rawLight, rawLight);
                float ndotl = lSq > 1e-8 ? max(0.0, dot(n, rawLight * rsqrt(lSq))) : 0.0;
                return fixed4(albedo * (UNITY_LIGHTMODEL_AMBIENT.rgb + _LightColor0.rgb * ndotl), 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; };
            v2f vertShadow(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); return o; }
            fixed4 fragShadow(v2f i) : SV_Target { return 0; }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
