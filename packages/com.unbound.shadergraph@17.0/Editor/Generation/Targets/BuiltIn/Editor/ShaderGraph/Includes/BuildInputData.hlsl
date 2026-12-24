#ifndef BUILTIN_SG_BUILD_INPUT_DATA_INCLUDED
#define BUILTIN_SG_BUILD_INPUT_DATA_INCLUDED

void InitializeInputData(Varyings input, half3 normalTS, out InputData inputData)
{
    inputData = (InputData)0;
    inputData.normalWS = half3(0.0h, 1.0h, 0.0h);
    inputData.viewDirectionWS = half3(0.0h, 0.0h, 1.0h);
    inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
}

#endif // BUILTIN_SG_BUILD_INPUT_DATA_INCLUDED
