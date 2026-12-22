// 직접 만든 셰이더도 기본 스프라이트와 같은 2D 빛을 받게 한다. 빠지면 밤에 그 그림만 환하게 떠 보인다.
#ifndef ANT_MAFIA_SCENE_LIGHT_2D
#define ANT_MAFIA_SCENE_LIGHT_2D

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/SurfaceData2D.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/InputData2D.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

float2 FindLightUV(float4 positionCS)
{
    return ComputeScreenPos(positionCS / positionCS.w).xy;
}

half4 ApplySceneLight(half4 color, float2 lightUV)
{
    SurfaceData2D surfaceData;
    InputData2D inputData;
    InitializeSurfaceData(color.rgb, color.a, surfaceData);
    InitializeInputData(lightUV, lightUV, inputData);
    return CombinedShapeLightShared(surfaceData, inputData);
}

#endif
