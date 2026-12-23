// 자리에 붙은 등불 빛을 받는 상점의 종이와 그림이다. 글에는 입히지 않아 어두운 줄의 값도 읽힌다.
Shader "AntMafia/UiLampLit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _LightTex ("Light", 2D) = "white" {}
        _LightWidthRatio ("Light Width / Screen Height", Float) = 0.5148 // 화면 오른쪽 끝에서 빛 그림이 덮는 폭이다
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
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            sampler2D _LightTex;
            float _LightWidthRatio;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;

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
                float4 mask : TEXCOORD1;
                float4 screen : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = UnityObjectToClipPos(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                output.screen = ComputeScreenPos(output.positionCS);
                float2 pixelSize = output.positionCS.w;
                pixelSize /= abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 clipRect = clamp(_ClipRect, -2e10, 2e10);
                float2 softness = 0.25 * float2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize);
                output.mask = float4(input.positionOS.xy * 2 - clipRect.xy - clipRect.zw, 0.25 / softness);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = tex2D(_MainTex, input.uv) * input.color;
                float2 screen = input.screen.xy / input.screen.w;
                float fromRight = (1.0 - screen.x) * _ScreenParams.x / _ScreenParams.y;
                color.rgb *= tex2D(_LightTex, float2(saturate(1.0 - fromRight / _LightWidthRatio), screen.y)).rgb;

                #ifdef UNITY_UI_CLIP_RECT
                half2 mask = saturate((_ClipRect.zw - _ClipRect.xy - abs(input.mask.xy)) * input.mask.zw);
                color.a *= mask.x * mask.y;
                #endif

                return color;
            }
            ENDHLSL
        }
    }
}
