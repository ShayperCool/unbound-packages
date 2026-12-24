#ifndef SHADERGRAPH_PREVIEW_VARYINGS_INCLUDED
#define SHADERGRAPH_PREVIEW_VARYINGS_INCLUDED

Varyings BuildVaryings(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float3 positionWS = TransformObjectToWorld(input.positionOS);
    output.positionCS = TransformWorldToHClip(positionWS);
#if defined(VARYINGS_NEED_POSITION_WS)
    output.positionWS = positionWS;
#endif
#if defined(VARYINGS_NEED_NORMAL_WS)
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
#endif
#if defined(VARYINGS_NEED_TANGENT_WS)
    output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
#endif
#if defined(VARYINGS_NEED_TEXCOORD0)
    output.texCoord0 = input.uv0;
#endif
#if defined(VARYINGS_NEED_TEXCOORD1)
    output.texCoord1 = input.uv1;
#endif
#if defined(VARYINGS_NEED_TEXCOORD2)
    output.texCoord2 = input.uv2;
#endif
#if defined(VARYINGS_NEED_TEXCOORD3)
    output.texCoord3 = input.uv3;
#endif
#if defined(VARYINGS_NEED_COLOR)
    output.color = input.color;
#endif
    return output;
}

#endif // SHADERGRAPH_PREVIEW_VARYINGS_INCLUDED
