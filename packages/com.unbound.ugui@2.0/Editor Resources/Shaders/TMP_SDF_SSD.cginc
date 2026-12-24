// Clean-room Unbound screen-space derivative SDF helpers (MIT License)
#ifndef UNBOUND_TMP_SDF_SSD_CGINC
#define UNBOUND_TMP_SDF_SSD_CGINC

#include "UnityCG.cginc"
#include "TMP_Properties.cginc"

struct UnboundSdfAppdata
{
    float4 vertex : POSITION;
    fixed4 color : COLOR;
    float2 texcoord0 : TEXCOORD0;
    float2 texcoord1 : TEXCOORD1;
};

struct UnboundSdfV2f
{
    float4 vertex : SV_POSITION;
    fixed4 faceColor : COLOR;
    float2 uv : TEXCOORD0;
    float4 param : TEXCOORD1;
};

UnboundSdfV2f UnboundSdfVert(UnboundSdfAppdata v)
{
    UnboundSdfV2f o;
    float4 pos = v.vertex;
    pos.x += _VertexOffsetX;
    pos.y += _VertexOffsetY;
    o.vertex = UnityObjectToClipPos(pos);
    o.faceColor = v.color * _FaceColor;
    o.uv = TRANSFORM_TEX(v.texcoord0, _MainTex);
    float bias = (0.5 - _FaceDilate * 0.5);
    o.param = float4(bias, _OutlineWidth * 0.5, _OutlineSoftness * 0.5, _Sharpness);
    return o;
}

fixed4 UnboundSdfFrag(UnboundSdfV2f i) : SV_Target
{
    float d = tex2D(_MainTex, i.uv).a;
    float fw = max(fwidth(d), 1e-4);
    float edge = i.param.x;
    float softness = max(fw * (1.0 - saturate(i.param.w) * 0.5), 1e-4);
    float alpha = smoothstep(edge - softness, edge + softness, d);
    fixed4 col = i.faceColor;

    #ifdef OUTLINE_ON
    float outlineEdge = edge - i.param.y;
    float outlineSoft = max(softness + i.param.z, 1e-4);
    float outlineAlpha = smoothstep(outlineEdge - outlineSoft, outlineEdge + outlineSoft, d);
    col = lerp(_OutlineColor, col, alpha);
    col.a *= outlineAlpha;
    #else
    col.a *= alpha;
    #endif

    #if defined(UNDERLAY_ON) || defined(UNDERLAY_INNER)
    float2 underlayUv = i.uv - float2(_UnderlayOffsetX, _UnderlayOffsetY) * 0.01;
    float ud = tex2D(_MainTex, underlayUv).a;
    float uEdge = 0.5 - _UnderlayDilate * 0.5;
    float uSoft = max(fw + _UnderlaySoftness * 0.5, 1e-4);
    float uAlpha = smoothstep(uEdge - uSoft, uEdge + uSoft, ud) * _UnderlayColor.a;
    fixed4 uCol = fixed4(_UnderlayColor.rgb, uAlpha);
    col = col + uCol * (1.0 - col.a);
    #endif

    return col;
}

#endif
