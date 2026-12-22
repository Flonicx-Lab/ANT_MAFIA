// 뜯긴 부분은 버리고, 뜯긴 가장자리에는 속 그림이나 어둡게 한 겉 그림을 단면으로 보여 준다.
Shader "AntMafia/BittenSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _BiteMask ("Bite Mask", 2D) = "white" {}
        [PerRendererData] _Shade ("Shade", Range(0, 1)) = 0
        _InnerTex ("Inner Sprite", 2D) = "white" {}
        [Toggle] _HasInner ("Has Inner Sprite", Float) = 0
        _InnerTint ("Inner Tint", Color) = (0.74, 0.57, 0.47, 1)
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
            TEXTURE2D(_BiteMask);
            SAMPLER(sampler_BiteMask);
            TEXTURE2D(_InnerTex);
            SAMPLER(sampler_InnerTex);
            float _Shade;
            float _HasInner;
            half4 _InnerTint;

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

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D(_BiteMask, sampler_BiteMask, input.uv);
                clip(mask.r - 0.5);
                half4 outer = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 inner = SAMPLE_TEXTURE2D(_InnerTex, sampler_InnerTex, input.uv);
                half3 section = lerp(outer.rgb, inner.rgb, _HasInner) * _InnerTint.rgb;
                outer.rgb = lerp(outer.rgb, section, smoothstep(0.35, 0.65, mask.g));
                outer.rgb *= lerp(1.0, half3(0.35, 0.25, 0.2), _Shade);
                return outer;
            }
            ENDHLSL
        }
    }
}
