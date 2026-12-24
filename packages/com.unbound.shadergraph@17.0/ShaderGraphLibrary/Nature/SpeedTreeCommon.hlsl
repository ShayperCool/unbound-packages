#ifndef SPEEDTREE_COMMON_INCLUDED
#define SPEEDTREE_COMMON_INCLUDED

// Clean-room Unbound SpeedTree common shader graph helpers.

#define ST_GEOM_TYPE_BRANCH 0
#define ST_GEOM_TYPE_FROND 1
#define ST_GEOM_TYPE_LEAF 2
#define ST_GEOM_TYPE_FACINGLEAF 3

int GetGeometryType(float geomTypeFlag)
{
    int t = (int)round(geomTypeFlag);
    return clamp(t, ST_GEOM_TYPE_BRANCH, ST_GEOM_TYPE_FACINGLEAF);
}

float3 TransformWindVectorFromWorldToLocalSpace(float3 worldWind)
{
    return mul((float3x3)UNITY_MATRIX_I_M, worldWind);
}

float3 DoLeafFacing(float3 positionOS, float3 anchorOS, float3 viewRightOS, float3 viewUpOS, float3 viewForwardOS)
{
    float3 offset = positionOS - anchorOS;
    return anchorOS + offset.x * viewRightOS + offset.y * viewUpOS + offset.z * viewForwardOS;
}

void SpeedTree8LeafFacing_float(
    float3 positionOS,
    float3 normalOS,
    float3 tangentOS,
    float3 anchorOS,
    float geomType,
    out float3 outPositionOS,
    out float3 outNormalOS,
    out float3 outTangentOS)
{
    outPositionOS = positionOS;
    outNormalOS = normalOS;
    outTangentOS = tangentOS;
    if (GetGeometryType(geomType) == ST_GEOM_TYPE_FACINGLEAF)
    {
        float3 rightOS = normalize(mul((float3x3)UNITY_MATRIX_I_M, UNITY_MATRIX_I_V._m00_m10_m20));
        float3 upOS = normalize(mul((float3x3)UNITY_MATRIX_I_M, UNITY_MATRIX_I_V._m01_m11_m21));
        float3 fwdOS = normalize(cross(rightOS, upOS));
        outPositionOS = DoLeafFacing(positionOS, anchorOS, rightOS, upOS, fwdOS);
        outNormalOS = normalize(normalOS.x * rightOS + normalOS.y * upOS + normalOS.z * fwdOS);
        outTangentOS = normalize(tangentOS.x * rightOS + tangentOS.y * upOS + tangentOS.z * fwdOS);
    }
}

void SpeedTree8LeafFacing_half(
    half3 positionOS,
    half3 normalOS,
    half3 tangentOS,
    half3 anchorOS,
    half geomType,
    out half3 outPositionOS,
    out half3 outNormalOS,
    out half3 outTangentOS)
{
    float3 p, n, t;
    SpeedTree8LeafFacing_float((float3)positionOS, (float3)normalOS, (float3)tangentOS, (float3)anchorOS, (float)geomType, p, n, t);
    outPositionOS = (half3)p;
    outNormalOS = (half3)n;
    outTangentOS = (half3)t;
}

void SpeedTree9LeafFacing_float(
    float3 positionOS,
    float3 normalOS,
    float3 tangentOS,
    float3 anchorOS,
    float isFacingLeaf,
    out float3 outPositionOS,
    out float3 outNormalOS,
    out float3 outTangentOS)
{
    float geomType = isFacingLeaf > 0.5f ? (float)ST_GEOM_TYPE_FACINGLEAF : (float)ST_GEOM_TYPE_LEAF;
    SpeedTree8LeafFacing_float(positionOS, normalOS, tangentOS, anchorOS, geomType, outPositionOS, outNormalOS, outTangentOS);
}

void SpeedTree9LeafFacing_half(
    half3 positionOS,
    half3 normalOS,
    half3 tangentOS,
    half3 anchorOS,
    half isFacingLeaf,
    out half3 outPositionOS,
    out half3 outNormalOS,
    out half3 outTangentOS)
{
    float3 p, n, t;
    SpeedTree9LeafFacing_float((float3)positionOS, (float3)normalOS, (float3)tangentOS, (float3)anchorOS, (float)isFacingLeaf, p, n, t);
    outPositionOS = (half3)p;
    outNormalOS = (half3)n;
    outTangentOS = (half3)t;
}

void SpeedTreeLODTransition_float(float3 positionOS, float3 lodPositionOS, float lodFade, out float3 outPositionOS)
{
    outPositionOS = lerp(positionOS, lodPositionOS, saturate(lodFade));
}

void SpeedTreeLODTransition_half(half3 positionOS, half3 lodPositionOS, half lodFade, out half3 outPositionOS)
{
    outPositionOS = lerp(positionOS, lodPositionOS, saturate(lodFade));
}

#endif // SPEEDTREE_COMMON_INCLUDED
