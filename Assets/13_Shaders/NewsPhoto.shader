// 결산 신문에 실린 사진이다. 색을 갈색 먹 하나로 줄이고, 망점과 얼룩, 바랜 가장자리를 더한다.
Shader "AntMafia/NewsPhoto"
{
    Properties
    {
        [PerRendererData] _MainTex ("Photo", 2D) = "white" {}
        _Ink ("Ink", Color) = (0.12, 0.07, 0.06, 1)
        _Paper ("Paper", Color) = (0.93, 0.78, 0.56, 1)
        _Dark ("Dark Point", Range(0, 0.5)) = 0.1
        _Bright ("Bright Point", Range(0.3, 1)) = 0.78
        _DotCount ("Dots Across", Float) = 96
        _DotStrength ("Dot Strength", Range(0, 0.6)) = 0.22
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "BrushNoise.hlsl"

            sampler2D _MainTex;
            half4 _Ink;
            half4 _Paper;
            half _Dark;
            half _Bright;
            float _DotCount;
            half _DotStrength;

            static const float PhotoAspect = 1.5;

            struct Attributes
            {
                float4 positionOS : POSITION;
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
                output.positionCS = UnityObjectToClipPos(input.positionOS);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 푸른 밤하늘은 가라앉고 붉은 개미와 노란 달이 떠오르게 붉은빛을 많이 본다.
                half3 seen = sqrt(saturate(tex2D(_MainTex, input.uv).rgb));
                half light = dot(seen, half3(0.7, 0.28, 0.02));
                light = saturate((light - _Dark) / (_Bright - _Dark));

                float2 place = input.uv * float2(PhotoAspect, 1.0);
                float2 turned = float2(place.x + place.y, place.y - place.x) * _DotCount / PhotoAspect * 0.7071;
                half dots = cos(turned.x * 6.2832) * cos(turned.y * 6.2832);
                light += dots * _DotStrength * light * (1.0 - light) * 2.0;

                half stain = BrushNoise(place * 7.0) - 0.5;
                half grain = BrushNoise(place * 170.0) - 0.5;
                float2 edge = min(input.uv, 1.0 - input.uv) * float2(PhotoAspect, 1.0);
                half worn = 1.0 - smoothstep(0.0, 0.05, min(edge.x, edge.y) + (stain * 0.05));
                light = saturate(0.03 + (light * 0.95) + (stain * 0.07) + (grain * 0.09) + (worn * 0.4));

                half3 tone = lerp(sqrt(_Ink.rgb), sqrt(_Paper.rgb), light);
                return half4(tone * tone, 1.0) * input.color;
            }
            ENDHLSL
        }
    }
}
