// 등불의 불꽃과 금화의 빛나는 곳만 화면이 담는 밝기보다 밝게 그려 번짐(Bloom)이 그곳에서만 일게 한다.
Shader "AntMafia/GlowSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _MaskTex ("Mask", 2D) = "white" {}
        [HideInInspector] _NormalMap ("Normal Map", 2D) = "bump" {}
        _GlowPick ("Glow Color Weights", Vector) = (1, 0, -1, 0)
        _GlowFrom ("Glow From", Float) = 0.55
        _GlowTo ("Glow To", Float) = 0.8
        _GlowPalest ("Palest Glow (B / R)", Float) = 2 // 금빛보다 물 빠진 지폐를 거른다
        _GlowPower ("Glow Power", Range(0, 8)) = 3
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlowPick;
                half _GlowFrom;
                half _GlowTo;
                half _GlowPalest;
                half _GlowPower;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonLitVertex(input);
                output.color = input.color * unity_SpriteColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = CommonLitFragment(input, input.color);
                half3 art = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb * input.color.rgb;
                half glow = smoothstep(_GlowFrom, _GlowTo, dot(art, _GlowPick.rgb));
                glow *= smoothstep(_GlowPalest + 0.08, _GlowPalest, art.b / max(art.r, 0.001));
                color.rgb += art * (_GlowPower * glow);
                return color;
            }
            ENDHLSL
        }
    }
}
