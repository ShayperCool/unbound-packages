#ifndef UNBOUND_CORE_MACROS_INCLUDED
#define UNBOUND_CORE_MACROS_INCLUDED

#define MERGE_NAME(X, Y) X##Y
#define CALL_MERGE_NAME(X, Y) MERGE_NAME(X, Y)

#ifndef UNITY_BRANCH
#define UNITY_BRANCH [branch]
#endif
#ifndef UNITY_FLATTEN
#define UNITY_FLATTEN [flatten]
#endif
#ifndef UNITY_UNROLL
#define UNITY_UNROLL [unroll]
#endif
#ifndef UNITY_UNROLLX
#define UNITY_UNROLLX(n) [unroll(n)]
#endif
#ifndef UNITY_LOOP
#define UNITY_LOOP [loop]
#endif
#ifndef UNITY_FORCE_INLINE
#define UNITY_FORCE_INLINE
#endif

#ifndef CBUFFER_START
#define CBUFFER_START(name) cbuffer name {
#define CBUFFER_END }
#endif

#ifndef ZERO_INITIALIZE
#define ZERO_INITIALIZE(type, name) name = (type)0
#endif

#ifndef UNITY_INITIALIZE_OUTPUT
#define UNITY_INITIALIZE_OUTPUT(type, name) name = (type)0
#endif

#ifndef TRANSFORM_TEX
#define TRANSFORM_TEX(tex, name) ((tex.xy) * name##_ST.xy + name##_ST.zw)
#endif

#ifndef ZERO_INITIALIZE_ARRAY
#define ZERO_INITIALIZE_ARRAY(type, name, arraySize) { for (int _z_idx = 0; _z_idx < arraySize; _z_idx++) { name[_z_idx] = (type)0; } }
#endif

#ifndef SAFE_DIV
#define SAFE_DIV(a, b) ((b) != 0 ? (a) / (b) : 0)
#endif

#ifndef INTRINSIC_BITFIELD_EXTRACT
#define INTRINSIC_BITFIELD_EXTRACT(val, offset, count) (((val) >> (offset)) & ((1u << (count)) - 1u))
#endif

#ifndef UNITY_MATRIX_M
#define UNITY_MATRIX_M unity_ObjectToWorld
#endif
#ifndef UNITY_MATRIX_I_M
#define UNITY_MATRIX_I_M unity_WorldToObject
#endif
#ifndef UNITY_MATRIX_V
#define UNITY_MATRIX_V unity_MatrixV
#endif
#ifndef UNITY_MATRIX_I_V
#define UNITY_MATRIX_I_V unity_MatrixInvV
#endif
#ifndef UNITY_MATRIX_P
#define UNITY_MATRIX_P glstate_matrix_projection
#endif
#ifndef UNITY_MATRIX_VP
#define UNITY_MATRIX_VP unity_MatrixVP
#endif
#ifndef UNITY_MATRIX_MVP
#define UNITY_MATRIX_MVP mul(UNITY_MATRIX_VP, UNITY_MATRIX_M)
#endif
#ifndef UNITY_PREV_MATRIX_M
#define UNITY_PREV_MATRIX_M unity_MatrixPreviousM
#endif
#ifndef UNITY_PREV_MATRIX_I_M
#define UNITY_PREV_MATRIX_I_M unity_MatrixPreviousMI
#endif
#ifndef UNITY_MATRIX_MV
#define UNITY_MATRIX_MV mul(UNITY_MATRIX_V, UNITY_MATRIX_M)
#endif
#ifndef UNITY_MATRIX_T_MV
#define UNITY_MATRIX_T_MV transpose(UNITY_MATRIX_MV)
#endif
#ifndef UNITY_MATRIX_IT_MV
#define UNITY_MATRIX_IT_MV transpose(mul(UNITY_MATRIX_I_M, UNITY_MATRIX_I_V))
#endif

#ifndef REAL_IS_HALF
#define REAL_IS_HALF 0
#endif

#ifndef UNITY_UNIFORM
#define UNITY_UNIFORM
#endif
#ifndef EARLYDEPTHSTENCIL
#define EARLYDEPTHSTENCIL [earlydepthstencil]
#endif
#ifndef FRONT_FACE_TYPE
#define FRONT_FACE_TYPE bool
#endif
#ifndef FRONT_FACE_SEMATIC
#define FRONT_FACE_SEMATIC SV_IsFrontFace
#endif
#ifndef FRONT_FACE_SEMANTIC
#define FRONT_FACE_SEMANTIC SV_IsFrontFace
#endif
#ifndef IS_FRONT_VFACE
#define IS_FRONT_VFACE(VAL, FRONT, BACK) ((VAL) ? (FRONT) : (BACK))
#endif

#define TEMPLATE_1_FLT(FunctionName, ParamName, Body) \
    float FunctionName(float ParamName) Body \
    float2 FunctionName(float2 ParamName) Body \
    float3 FunctionName(float3 ParamName) Body \
    float4 FunctionName(float4 ParamName) Body

#define TEMPLATE_2_FLT(FunctionName, ParamName0, ParamName1, Body) \
    float FunctionName(float ParamName0, float ParamName1) Body \
    float2 FunctionName(float2 ParamName0, float2 ParamName1) Body \
    float3 FunctionName(float3 ParamName0, float3 ParamName1) Body \
    float4 FunctionName(float4 ParamName0, float4 ParamName1) Body

#define TEMPLATE_3_FLT(FunctionName, ParamName0, ParamName1, ParamName2, Body) \
    float FunctionName(float ParamName0, float ParamName1, float ParamName2) Body \
    float2 FunctionName(float2 ParamName0, float2 ParamName1, float2 ParamName2) Body \
    float3 FunctionName(float3 ParamName0, float3 ParamName1, float3 ParamName2) Body \
    float4 FunctionName(float4 ParamName0, float4 ParamName1, float4 ParamName2) Body

#define TEMPLATE_1_INT(FunctionName, ParamName, Body) \
    int FunctionName(int ParamName) Body \
    int2 FunctionName(int2 ParamName) Body \
    int3 FunctionName(int3 ParamName) Body \
    int4 FunctionName(int4 ParamName) Body

#define TEMPLATE_2_INT(FunctionName, ParamName0, ParamName1, Body) \
    int FunctionName(int ParamName0, int ParamName1) Body \
    int2 FunctionName(int2 ParamName0, int2 ParamName1) Body \
    int3 FunctionName(int3 ParamName0, int3 ParamName1) Body \
    int4 FunctionName(int4 ParamName0, int4 ParamName1) Body

#define TEMPLATE_3_INT(FunctionName, ParamName0, ParamName1, ParamName2, Body) \
    int FunctionName(int ParamName0, int ParamName1, int ParamName2) Body \
    int2 FunctionName(int2 ParamName0, int2 ParamName1, int2 ParamName2) Body \
    int3 FunctionName(int3 ParamName0, int3 ParamName1, int3 ParamName2) Body \
    int4 FunctionName(int4 ParamName0, int4 ParamName1, int4 ParamName2) Body

#define TEMPLATE_1_UINT(FunctionName, ParamName, Body) \
    uint FunctionName(uint ParamName) Body \
    uint2 FunctionName(uint2 ParamName) Body \
    uint3 FunctionName(uint3 ParamName) Body \
    uint4 FunctionName(uint4 ParamName) Body

#define TEMPLATE_2_UINT(FunctionName, ParamName0, ParamName1, Body) \
    uint FunctionName(uint ParamName0, uint ParamName1) Body \
    uint2 FunctionName(uint2 ParamName0, uint2 ParamName1) Body \
    uint3 FunctionName(uint3 ParamName0, uint3 ParamName1) Body \
    uint4 FunctionName(uint4 ParamName0, uint4 ParamName1) Body

#define TEMPLATE_3_UINT(FunctionName, ParamName0, ParamName1, ParamName2, Body) \
    uint FunctionName(uint ParamName0, uint ParamName1, uint ParamName2) Body \
    uint2 FunctionName(uint2 ParamName0, uint2 ParamName1, uint2 ParamName2) Body \
    uint3 FunctionName(uint3 ParamName0, uint3 ParamName1, uint3 ParamName2) Body \
    uint4 FunctionName(uint4 ParamName0, uint4 ParamName1, uint4 ParamName2) Body

#define TEMPLATE_1_HALF(FunctionName, ParamName, Body) \
    TEMPLATE_1_FLT(FunctionName, ParamName, Body)

#define TEMPLATE_2_HALF(FunctionName, ParamName0, ParamName1, Body) \
    TEMPLATE_2_FLT(FunctionName, ParamName0, ParamName1, Body)

#define TEMPLATE_3_HALF(FunctionName, ParamName0, ParamName1, ParamName2, Body) \
    TEMPLATE_3_FLT(FunctionName, ParamName0, ParamName1, ParamName2, Body)

#define TEMPLATE_1_REAL(FunctionName, ParamName, Body) \
    TEMPLATE_1_FLT(FunctionName, ParamName, Body)

#define TEMPLATE_2_REAL(FunctionName, ParamName0, ParamName1, Body) \
    TEMPLATE_2_FLT(FunctionName, ParamName0, ParamName1, Body)

#define TEMPLATE_3_REAL(FunctionName, ParamName0, ParamName1, ParamName2, Body) \
    TEMPLATE_3_FLT(FunctionName, ParamName0, ParamName1, ParamName2, Body)

#endif
