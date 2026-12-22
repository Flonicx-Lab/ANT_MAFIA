// 꿀 그림을 선이 아니라 땅의 좌표로 입혀, 큰 길과 갈래가 겹친 곳에도 이음새가 보이지 않게 한다.
Shader "AntMafia/HoneyRoad"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Honey", 2D) = "white" {}
        _PatchSize ("Patch Size In Units", Vector) = (7, 1.85, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _PatchSize;

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 place : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(world);
                // 비스듬히 밀어 입혀, 위아래로 되풀이되는 무늬가 나란히 서지 않게 한다.
                output.place = float2(world.x + (world.y * 1.3), world.y) / _PatchSize.xy;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.place) * input.color;
            }
            ENDHLSL
        }
    }
}
