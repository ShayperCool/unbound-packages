#ifndef UNBOUND_URP_INPUT_DATA_2D_INCLUDED
#define UNBOUND_URP_INPUT_DATA_2D_INCLUDED

struct InputData2D
{
    float2 uv;
    float2 lightingUV;
};

void InitializeInputData(float2 uv, float2 lightingUV, out InputData2D inputData)
{
    inputData.uv = uv;
    inputData.lightingUV = lightingUV;
}

void InitializeInputData(float2 uv, out InputData2D inputData)
{
    inputData.uv = uv;
    inputData.lightingUV = uv;
}

#endif
