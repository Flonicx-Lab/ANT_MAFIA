// 개미 부품의 명암과 윤곽선은 남기고 진화 색을 입힌다. Halo를 켜면 부품 둘레의 은은한 빛만 그린다.
Shader "AntMafia/EvolvedAnt"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [Toggle] _Halo ("Halo", Float) = 0
        _HaloWidth ("Halo Width", Float) = 0.07
        _HaloStrength ("Halo Strength", Range(0, 2)) = 0.75
        _BreathSpeed ("Breath Speed", Float) = 2.2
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
            float4 _MainTex_TexelSize;
            float _Halo;
            float _HaloWidth;
            float _HaloStrength;
            float _BreathSpeed;

            // 부품마다 MaterialPropertyBlock으로 넘긴다.
            half4 _ShadowColor;
            half4 _MidColor;
            half4 _LightColor;
            half4 _GlowColor;
            float4 _Center;
            float _Radius;
            float _Flash;
            float _PixelsPerUnit;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 positionWS : TEXCOORD1;
                float2 lightUV : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 position = input.positionOS;
                float2 uv = input.uv;

                // 빛은 그림 밖으로 번지므로 네 모서리를 바깥으로 민다. 스프라이트가 Full Rect여야 한다.
                if (_Halo > 0.5)
                {
                    float2 outward = sign(uv - 0.5);
                    position.xy += outward * _HaloWidth;
                    uv += outward * _HaloWidth * _PixelsPerUnit * _MainTex_TexelSize.xy;
                }

                output.positionCS = TransformObjectToHClip(position);
                output.positionWS = TransformObjectToWorld(position).xy;
                output.uv = uv;
                output.lightUV = FindLightUV(output.positionCS);
                output.color = input.color;
                return output;
            }

            half SampleAlpha(float2 uv)
            {
                float2 inside = step(0.0, uv) * step(uv, 1.0);
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * inside.x * inside.y;
            }

            half4 DrawHalo(float2 uv, half alpha, float spread)
            {
                float2 reach = _HaloWidth * _PixelsPerUnit * _MainTex_TexelSize.xy;
                half glow = 0.0;

                for (int i = 0; i < 12; i++)
                {
                    float2 direction;
                    sincos(i * 0.5235988, direction.y, direction.x);
                    glow += SampleAlpha(uv + direction * reach * 0.45);
                    glow += SampleAlpha(uv + direction * reach * 0.9) * 0.6;
                }

                half breath = 1.0 + 0.2 * sin(_Time.y * _BreathSpeed);
                half strength = _HaloStrength * breath + _Flash * 1.2;
                half3 color = lerp(_GlowColor.rgb, half3(1.0, 1.0, 1.0), _Flash * 0.5);
                return half4(color, saturate(glow / 12.0 * strength) * alpha * spread);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float fromCenter = distance(input.positionWS, _Center.xy);
                half spread = 1.0 - smoothstep(_Radius - 0.15, _Radius, fromCenter);

                if (_Halo > 0.5)
                {
                    return DrawHalo(input.uv, input.color.a, spread);
                }

                half4 original = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half tone = pow(saturate(dot(original.rgb, half3(0.299, 0.587, 0.114))), 0.4545);
                half level = saturate((tone - 0.1) / 0.5);
                half3 dyed = level < 0.5
                    ? lerp(_ShadowColor.rgb, _MidColor.rgb, level * 2.0)
                    : lerp(_MidColor.rgb, _LightColor.rgb, level * 2.0 - 1.0);

                // 윤곽선처럼 아주 어두운 곳은 원화를 남기고, 흰 눈빛은 밝게 둔다.
                dyed = lerp(original.rgb + _ShadowColor.rgb * 0.12, dyed, smoothstep(0.08, 0.22, tone));
                dyed = lerp(dyed, original.rgb, smoothstep(0.75, 0.9, tone));

                // 번지는 앞줄과 번쩍임은 희게 빛난다.
                half edge = spread * smoothstep(_Radius - 0.3, _Radius - 0.1, fromCenter);
                half3 result = lerp(original.rgb, dyed, spread);
                result = lerp(result, half3(1.0, 1.0, 1.0), saturate(edge + _Flash * 0.75));

                half4 color = half4(result * input.color.rgb, original.a * input.color.a);
                return ApplySceneLight(color, input.lightUV);
            }
            ENDHLSL
        }
    }
}
