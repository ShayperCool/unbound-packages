Shader "Hidden/CoreSRP/Tests/V8AcesProbe"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragAcesProbe

            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/ACES.hlsl"

            float4 _ProbeColor;

            float4 FragAcesProbe(Varyings input) : SV_Target
            {
                float3 aces = unity_to_ACES(_ProbeColor.rgb);
                float3 mapped = AcesTonemap(aces);
                return float4(mapped, 1.0);
            }
            ENDHLSL
        }
    }
}
