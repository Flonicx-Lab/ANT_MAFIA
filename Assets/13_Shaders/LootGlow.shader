// 장물의 남은 부분을 따라 바깥으로 번지는 빛을 그린다. 장물 바로 뒤에 놓고 쓴다.
Shader "AntMafia/LootGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _BiteMask ("Bite Mask", 2D) = "white" {}
        [PerRendererData] _Strength ("Strength", Range(0, 1)) = 0
        [PerRendererData] _Reach ("Reach (UV)", Vector) = (0.1, 0.1, 0, 0)
        _Color ("Color", Color) = (1, 0.12, 0.06, 1)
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

            #define DIRECTIONS 20
            #define RINGS 5

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BiteMask);
            SAMPLER(sampler_BiteMask);
            float4 _MainTex_TexelSize;
            float _Strength;
            float4 _Reach;
            half4 _Color;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            // 빛이 그림 밖으로 번질 자리가 생기게 그림 조각을 한 배율로 키운다. 그림과 좌표를 함께 키워 어긋나지 않는다.
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float2 unitsPerUv = _Reach.zw;
                float2 grown = (input.uv - 0.5) * (1.0 + (4.0 * _Reach.xy)) + 0.5;
                input.positionOS.xy += (grown - input.uv) * unitsPerUv;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = grown;
                return output;
            }

            half SampleSolid(float2 uv)
            {
                half2 inside = step(0.0, uv) * step(uv, 1.0);
                half alpha = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 2).a;
                half2 solid = SAMPLE_TEXTURE2D_LOD(_BiteMask, sampler_BiteMask, uv, 0).rb;
                return inside.x * inside.y * alpha * step(0.5, max(solid.x, solid.y));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half glow = 0.0;

                for (int ring = 1; ring <= RINGS; ring++)
                {
                    float distance = (float)ring / RINGS;
                    half covered = 0.0;

                    for (int i = 0; i < DIRECTIONS; i++)
                    {
                        float angle = (i + (0.5 * (ring % 2))) * TWO_PI / DIRECTIONS;
                        float2 offset = float2(cos(angle), sin(angle)) * distance * _Reach.xy;
                        covered = max(covered, SampleSolid(input.uv + offset));
                    }

                    // 안쪽은 진한 테두리, 바깥은 옅은 번짐이다.
                    half weight = distance <= 0.45 ? 1.0 : 0.75 * (1.0 - distance) + 0.1;
                    glow = max(glow, covered * weight);
                }

                return half4(_Color.rgb, glow * _Strength * _Color.a);
            }
            ENDHLSL
        }
    }
}
