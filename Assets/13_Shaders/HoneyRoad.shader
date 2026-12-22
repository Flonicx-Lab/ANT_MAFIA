// 꿀 그림을 선이 아니라 땅의 좌표로 입혀, 큰 길과 갈래가 겹친 곳에도 이음새가 보이지 않게 한다.
// 속(_IsEdge 0)을 모두 그린 뒤 가장자리(1)를 그리고, 스텐실로 한 점에 한 번만 발라 겹친 곳이 진해지지 않게 한다.
Shader "AntMafia/HoneyRoad"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Honey", 2D) = "white" {}
        _PatchSize ("Patch Size In Units", Vector) = (7, 1.85, 0, 0)
        _Tint ("Ground Light Tint", Color) = (1, 0.88, 0.66, 0.85)
        _Softness ("Edge Softness", Range(0.05, 1)) = 0.3
        _IsEdge ("Is Edge", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Stencil
        {
            Ref 8
            ReadMask 8
            WriteMask 8
            Comp NotEqual
            Pass Replace
        }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "SceneLight2D.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _PatchSize;
            half4 _Tint;
            float _Softness;
            float _IsEdge;

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 place : TEXCOORD0;
                float2 world : TEXCOORD1;
                float across : TEXCOORD2;
                half4 color : COLOR;
                float2 lightUV : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(world);
                // 비스듬히 밀어 입혀, 위아래로 되풀이되는 무늬가 나란히 서지 않게 한다.
                output.place = float2(world.x + (world.y * 1.3), world.y) / _PatchSize.xy;
                output.world = world.xy;
                output.across = input.uv.y;
                output.color = input.color;
                output.lightUV = FindLightUV(output.positionCS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 가장자리가 자로 그은 선이 되지 않게 땅 좌표로 일렁이게 한다.
                float ripple = (sin(input.world.x * 9.0 + input.world.y * 5.0) +
                    sin(input.world.x * 4.0 - input.world.y * 13.0)) * 0.07;
                float inside = 1.0 - abs(input.across * 2.0 - 1.0) + ripple;
                float cover = smoothstep(0.0, _Softness, inside);
                // 속은 다 덮은 곳만, 가장자리는 덜 덮은 곳만 그린다.
                clip(_IsEdge > 0.5 ? min(cover - 0.02, 0.999 - cover) : cover - 0.999);

                half4 honey = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.place);
                // 밝은 윤기만 더 진하게 남기고 나머지는 바닥 결이 비친다.
                float gloss = smoothstep(0.72, 0.92, dot(honey.rgb, half3(0.299, 0.587, 0.114)));
                half alpha = saturate(_Tint.a + gloss * 0.2) * cover * input.color.a;
                // 가장자리 안쪽을 살짝 어둡게 해 선 없이도 두께가 읽히게 한다.
                half body = smoothstep(_Softness, _Softness + 0.3, inside);
                half4 color = half4(honey.rgb * _Tint.rgb * lerp(0.8, 1.04, body) + gloss * 0.15, alpha);
                return ApplySceneLight(color, input.lightUV);
            }
            ENDHLSL
        }
    }
}
