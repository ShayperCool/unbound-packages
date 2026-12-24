Shader "Hidden/LookDev/Compositor"
{
    Properties
    {
        _Tex0MainView ("_Tex0MainView", 2D) = "white" {}
        _Tex0Shadows ("_Tex0Shadows", 2D) = "white" {}
        _ShadowColor0 ("_ShadowColor0", Color) = (1, 1, 1, 1)
        _Tex1MainView ("_Tex1MainView", 2D) = "white" {}
        _Tex1Shadows ("_Tex1Shadows", 2D) = "white" {}
        _ShadowColor1 ("_ShadowColor1", Color) = (1, 1, 1, 1)
        _CompositingParams ("_CompositingParams", Vector) = (0, 1, 1, 1)
        _CompositingParams2 ("_CompositingParams2", Vector) = (0, 1, 1, 1)
        _FirstViewColor ("_FirstViewColor", Color) = (0.5, 0.5, 0.5, 0.5)
        _SecondViewColor ("_SecondViewColor", Color) = (0.5, 0.5, 0.5, 0.5)
        _GizmoPosition ("_GizmoPosition", Vector) = (0.5, 0.5, 0, 0)
        _GizmoZoneCenter ("_GizmoZoneCenter", Vector) = (0.5, 0.5, 0, 0)
        _GizmoSplitPlane ("_GizmoSplitPlane", Vector) = (1, 1, 0, 0)
        _GizmoSplitPlaneOrtho ("_GizmoSplitPlaneOrtho", Vector) = (1, 1, 0, 0)
        _GizmoLength ("_GizmoLength", Float) = 0.2
        _GizmoThickness ("_GizmoThickness", Vector) = (0.01, 0.08, 0, 0)
        _GizmoCircleRadius ("_GizmoCircleRadius", Vector) = (0.05, 0.4, 0, 0)
        _GizmoRenderMode ("_GizmoRenderMode", Float) = 0
        _GetBlendFactorMaxGizmoDistance ("_GetBlendFactorMaxGizmoDistance", Float) = 0.2
        _BlendFactorCircleRadius ("_BlendFactorCircleRadius", Float) = 0.01
        _ScreenRatio ("_ScreenRatio", Vector) = (1, 1, 0, 0)
        _ToneMapCoeffs1 ("_ToneMapCoeffs1", Vector) = (0, 0, 0, 0)
        _ToneMapCoeffs2 ("_ToneMapCoeffs2", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag


            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

            TEXTURE2D(_Tex0MainView);
            TEXTURE2D(_Tex0Shadows);
            float4 _ShadowColor0;
            TEXTURE2D(_Tex1MainView);
            TEXTURE2D(_Tex1Shadows);
            float4 _ShadowColor1;
            float4 _CompositingParams;
            float4 _CompositingParams2;
            float4 _FirstViewColor;
            float4 _SecondViewColor;
            float4 _GizmoPosition;
            float4 _GizmoZoneCenter;
            float4 _GizmoSplitPlane;
            float4 _GizmoSplitPlaneOrtho;
            float _GizmoLength;
            float4 _GizmoThickness;
            float4 _GizmoCircleRadius;
            float _GizmoRenderMode;
            float _GetBlendFactorMaxGizmoDistance;
            float _BlendFactorCircleRadius;
            float4 _ScreenRatio;
            float4 _ToneMapCoeffs1;
            float4 _ToneMapCoeffs2;

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                output.uv = GetFullScreenTriangleTexCoord(input.vertexID);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float4 outColor = float4(1.0, 1.0, 1.0, 1.0);
                return outColor;
            }
            ENDHLSL
        }
    }
}
