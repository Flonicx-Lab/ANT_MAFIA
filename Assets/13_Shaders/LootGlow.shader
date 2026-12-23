// 그림 안에서 배어 나온 듯 굵기가 고르지 않은 붓 테와, 그 밖으로 번지는 등불 빛을 그린다. 장물과 주인 바로 뒤에 놓고 쓴다.
Shader "AntMafia/LootGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _BiteMask ("Bite Mask", 2D) = "white" {}
        [PerRendererData] _Strength ("Strength", Range(0, 1)) = 0
        [PerRendererData] _Reach ("Reach (UV)", Vector) = (0.1, 0.1, 0, 0)
        _Color ("Rim Color", Color) = (1, 0.773, 0.29, 1)
        _LightColor ("Light Color", Color) = (1, 0.66, 0.24, 0.6)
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
            #include "BrushNoise.hlsl"

            #define DIRECTIONS 20
            #define RINGS 7
            #define RIM_RINGS 3
            #define RIM_SHARE 0.17 // 번지는 폭 가운데 테가 차지하는 몫이다

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BiteMask);
            SAMPLER(sampler_BiteMask);
            float4 _MainTex_TexelSize;
            float _Strength;
            float4 _Reach;
            half4 _Color;
            half4 _LightColor;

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

            // 가까운 고리는 테, 먼 고리는 빛이다. 빛은 둘러싼 만큼의 평균이라 층이 지지 않는다.
            half4 Frag(Varyings input) : SV_Target
            {
                float2 place = input.uv * _Reach.zw / (_Reach.xx * _Reach.zz);
                float wobble = lerp(0.25, 1.9, smoothstep(0.2, 0.85, BrushNoise(place * 0.9))) * lerp(0.6, 1.3, BrushNoise(place * 5.3));
                half rim = 0.0;
                half light = 0.0;
                half weights = 0.0;

                for (int ring = 1; ring <= RINGS; ring++)
                {
                    float distance = (float)ring / RINGS;
                    float reach = ring <= RIM_RINGS ? RIM_SHARE * wobble * ring / RIM_RINGS : distance;
                    half covered = 0.0;
                    half strongest = 0.0;

                    for (int i = 0; i < DIRECTIONS; i++)
                    {
                        float angle = (i + (0.5 * (ring % 2))) * TWO_PI / DIRECTIONS;
                        float2 offset = float2(cos(angle), sin(angle)) * reach * _Reach.xy;
                        half solid = SampleSolid(input.uv + offset);
                        covered += solid / DIRECTIONS;
                        strongest = max(strongest, solid);
                    }

                    // 윤곽에 붙은 곳이 가장 짙고 밖으로 옅어진다.
                    rim = ring <= RIM_RINGS ? max(rim, strongest * (1.25 - (0.33 * ring))) : rim;
                    half weight = 1.2 - distance;
                    light += covered * weight;
                    weights += weight;
                }

                half dry = lerp(0.2, 1.0, smoothstep(0.2, 0.65, BrushNoise(place * float2(3.1, 7.3))));
                half pressed = lerp(0.35, 1.0, smoothstep(0.25, 0.7, BrushNoise((place * 1.3) + 17.0)));
                half rimAlpha = saturate(rim) * dry * pressed * _Color.a;
                half lightAlpha = saturate(light / weights * 1.5) * _LightColor.a;
                half alpha = rimAlpha + (lightAlpha * (1.0 - rimAlpha));
                half3 color = lerp(_LightColor.rgb, _Color.rgb, rimAlpha / max(alpha, 0.001));
                return half4(color, alpha * _Strength);
            }
            ENDHLSL
        }
    }
}
