// 뜯긴 부분은 버리고 뜯긴 가장자리는 어둡게 한다. 속 그림이 있으면 겉이 뜯긴 자리에 속을 보여 준다.
// 마스크는 빨강이 남은 겉, 초록이 겉의 단면, 파랑이 남은 속, 알파가 속의 단면이다.
Shader "AntMafia/BittenSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _BiteMask ("Bite Mask", 2D) = "white" {}
        [PerRendererData] _Shade ("Shade", Range(0, 1)) = 0
        [PerRendererData] _InnerTex ("Inner Sprite", 2D) = "white" {}
        [PerRendererData] _Gold ("Gold", Range(0, 1)) = 0
        [PerRendererData] _Flash ("Flash", Range(0, 1)) = 0
        _InnerTint ("Inner Tint", Color) = (0.74, 0.57, 0.47, 1)
        _GoldGlow ("Gold Glow", Range(0, 8)) = 0
        _MoonFace ("Moon Face Light", Range(0, 1)) = 0
        _MoonGlow ("Moon Limb Glow", Range(0, 8)) = 0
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
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "SceneLight2D.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BiteMask);
            SAMPLER(sampler_BiteMask);
            TEXTURE2D(_InnerTex);
            SAMPLER(sampler_InnerTex);
            float _Shade;
            float _Gold;
            float _Flash;
            half4 _InnerTint;
            half _GoldGlow;
            half _MoonFace;
            half _MoonGlow;
            half _Moonlight; // 달이 하늘에 걸려 있으면 1, 빠지면 0이다

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 lightUV : TEXCOORD1;
            };

            // 밝기만 남겨 금색을 입히고, 빛 한 줄이 비스듬히 훑고 지나간다.
            half3 Gild(half3 color, float2 uv)
            {
                half light = saturate(dot(color, half3(0.3, 0.59, 0.11)) * 1.15);
                half3 gold = lerp(half3(0.36, 0.19, 0.04), half3(0.96, 0.7, 0.16), smoothstep(0.05, 0.6, light));
                gold = lerp(gold, half3(1.0, 0.96, 0.72), smoothstep(0.6, 1.0, light));
                float sweep = frac((uv.x + (uv.y * 0.5) - (_Time.y * 0.6)) * 0.5);
                return gold + (half3(0.5, 0.42, 0.2) * smoothstep(0.08, 0.0, abs(sweep - 0.5)));
            }

            // 화면이 담는 밝기를 넘겨 번짐이 일게 하는 빛이다.
            half3 FindGlow(half3 color, float2 uv)
            {
                half gold = _Gold > 0.5 ? _GoldGlow * smoothstep(0.45, 0.9, color.g) : 0.0;
                // 달은 얼굴이 아니라 빛을 받는 가장자리만 넘치게 해 무늬와 급소가 바래지 않는다.
                half limb = smoothstep(0.28, 0.345, length(uv - 0.5));
                half moon = _Moonlight * smoothstep(0.5, 0.85, color.g) * lerp(_MoonFace, _MoonGlow, limb);
                return color * (gold + moon);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.lightUV = FindLightUV(output.positionCS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D(_BiteMask, sampler_BiteMask, input.uv);
                clip(max(mask.r, mask.b) - 0.5);
                half4 outer = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 inner = SAMPLE_TEXTURE2D(_InnerTex, sampler_InnerTex, input.uv);
                bool isOuter = mask.r >= 0.5;
                half4 color = isOuter ? outer : inner;
                color.rgb = _Gold > 0.5 ? Gild(color.rgb, input.uv) : color.rgb;
                half rim = isOuter ? mask.g : mask.a;
                color.rgb = lerp(color.rgb, color.rgb * _InnerTint.rgb, smoothstep(0.35, 0.65, rim));
                color.rgb *= lerp(1.0, half3(0.35, 0.25, 0.2), _Shade);
                half3 glow = FindGlow(color.rgb, input.uv);
                color = ApplySceneLight(color, input.lightUV);
                color.rgb = max(color.rgb, glow); // 등불 곁의 황금도 하얗게 날아가지 않는다
                color.rgb = lerp(color.rgb, half3(1.0, 0.96, 0.8), _Flash * 0.65);
                return color;
            }
            ENDHLSL
        }
    }
}
