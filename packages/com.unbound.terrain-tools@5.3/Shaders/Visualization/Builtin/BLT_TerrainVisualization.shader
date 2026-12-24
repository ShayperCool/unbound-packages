Shader "Hidden/Builtin_TerrainVisualization"
{
    Properties
    {
        _HeatmapGradient ("Heatmap Gradient", 2D) = "grey" {}
        _HeatHeightmap ("Heat Heightmap", 2D) = "grey" {}
        _HeatmapData ("Heatmap Data", Vector) = (0,0,0,0)
        _SplatmapTex ("Splatmap Texture", 2D) = "grey" {}
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Main Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Packages/com.unity.terrain-tools/Shaders/Visualization/Builtin/BLT_TerrainVisualizationCommon.cginc"

        struct appdata
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct v2f
        {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 worldPos : TEXCOORD1;
            float3 localPos : TEXCOORD2;
            UNITY_FOG_COORDS(3)
        };

        v2f vertVis(appdata v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.uv;
            o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
            o.localPos = v.vertex.xyz;
            UNITY_TRANSFER_FOG(o, o.pos);
            return o;
        }

        fixed4 fragVis(v2f i) : SV_Target
        {
            fixed4 col = EvaluateTerrainVisualizationColor(i.uv, i.worldPos, i.localPos);
            UNITY_APPLY_FOG(i.fogCoord, col);
            return col;
        }
        ENDCG

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vertVis
            #pragma fragment fragVis
            #pragma multi_compile_fog
            #pragma multi_compile _ _HEATMAP _SPLATMAP_PREVIEW
            #pragma multi_compile _ LOCAL_SPACE WORLD_SPACE
            #pragma multi_compile _ EDITOR_VISUALIZATION
            ENDCG
        }

        Pass
        {
            Name "FORWARD_ADD"
            Tags { "LightMode" = "ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vertVis
            #pragma fragment fragAdd
            #pragma multi_compile_fog
            fixed4 fragAdd(v2f i) : SV_Target { return fixed4(0, 0, 0, 0); }
            ENDCG
        }

        Pass
        {
            Name "DEFERRED"
            Tags { "LightMode" = "Deferred" }
            CGPROGRAM
            #pragma vertex vertVis
            #pragma fragment fragVis
            #pragma multi_compile _ _HEATMAP _SPLATMAP_PREVIEW
            #pragma multi_compile _ LOCAL_SPACE WORLD_SPACE
            ENDCG
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vertVis
            #pragma fragment fragShadow
            fixed4 fragShadow(v2f i) : SV_Target { return fixed4(0, 0, 0, 1); }
            ENDCG
        }

        Pass
        {
            Name "META"
            Tags { "LightMode" = "Meta" }
            Cull Off
            CGPROGRAM
            #pragma vertex vertVis
            #pragma fragment fragVis
            #pragma multi_compile _ _HEATMAP _SPLATMAP_PREVIEW
            #pragma multi_compile _ LOCAL_SPACE WORLD_SPACE
            ENDCG
        }
    }
}
