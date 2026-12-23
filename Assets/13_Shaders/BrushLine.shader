// 선 렌더러의 매끈한 띠를, 가장자리가 거칠고 군데군데 갈라진 붓 자국으로 그린다.
Shader "AntMafia/BrushLine"
{
    Properties
    {
        _Grain ("Strokes Along The Line", Float) = 46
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

            float _Grain;

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float along = input.uv.x * _Grain;
                float inside = 0.5 - abs(input.uv.y - 0.5);
                // 굵기는 천천히, 가장자리는 잘게 흔들린다.
                float margin = 0.06 + (0.2 * BrushNoise(float2(along * 0.5, 3.0)))
                    + (0.1 * BrushNoise(float2(along * 3.0, input.uv.y > 0.5 ? 9.0 : 17.0)));
                float body = smoothstep(margin, margin + 0.09, inside);
                float dry = smoothstep(0.2, 0.55, BrushNoise(float2(along * 0.7, input.uv.y * 9.0)));
                return half4(input.color.rgb, input.color.a * body * lerp(0.35, 1.0, dry));
            }
            ENDHLSL
        }
    }
}
