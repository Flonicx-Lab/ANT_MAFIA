// 땅의 앞면이다. 잠긴 구간의 어둠을 위쪽 땅에서 이어받고, 아래로 갈수록 풀어 지하 벽과 섞는다.
Shader "AntMafia/LandFront"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _FogColor ("Fog Color", Color) = (0, 0, 0, 0)
        [PerRendererData] _FogArea ("Fog Edge X, Feather, Top Y, Depth", Vector) = (0, 1, 0, 1)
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
            half4 _FogColor;
            float4 _FogArea;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 positionWS : TEXCOORD1;
                float2 lightUV : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = input.uv;
                output.positionWS = positionWS.xy;
                output.lightUV = FindLightUV(output.positionCS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float across = smoothstep(0.0, 1.0, (input.positionWS.x - _FogArea.x) / _FogArea.y);
                float down = saturate(1.0 - ((_FogArea.z - input.positionWS.y) / _FogArea.w));
                color.rgb = lerp(color.rgb, _FogColor.rgb, _FogColor.a * across * down);
                return ApplySceneLight(color, input.lightUV);
            }
            ENDHLSL
        }
    }
}
