// 로그인 화면의 문 그림을 살린다. 자리는 모두 원화 Login_Door의 픽셀이고 왼쪽 위가 0이라 창 크기가 달라도 어긋나지 않는다.
Shader "AntMafia/LoginDoor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Door", 2D) = "black" {}
        _FlameTex ("Flame Without Wires, Wires In Alpha", 2D) = "black" {}
        _Seconds ("Seconds", Float) = 0
        _Flicker ("Flicker", Range(-1, 1)) = 0
        _Lid ("Lid Closed Ratio", Range(0, 1)) = 0
        _Wide ("Eye Wide Ratio", Range(0, 1)) = 0
        _Look ("Look Direction", Vector) = (0, 0, 0, 0)
        _Slot ("Slot Closed Ratio", Range(0, 1)) = 0
        _RingLift ("Ring Lift Pixels", Range(0, 20)) = 0
        _RingGlow ("Ring Glow Ratio", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend Off
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            static const float2 DoorSize = float2(3648.0, 1536.0);
            static const float2 LampCenter = float2(3368.0, 712.0);
            static const float LightRadius = 1150.0; // 입력칸이 놓이는 자리에는 닿지 않는다
            static const float3 LampColor = float3(1.0, 0.46, 0.13);

            // 불꽃 조각을 오린 자리다.
            static const float4 FlameRect = float4(3332.0, 656.0, 72.0, 112.0);
            static const float FlameBase = 738.0;
            static const float FlameHeight = 67.0;
            static const float GlassTop = 665.0;

            static const float InkWidth = 6.5;
            static const float LidEdge = 1.5; // 눈꺼풀 위끝의 붓 자국은 늘이지 않는다
            static const float BrowRoom = 14.0; // 크게 뜬 눈이 밀어 올리는 폭이다
            static const float WideRise = 7.0;
            static const float LookPixels = 4.5;
            static const float2 LeanPixels = float2(3.0, 2.0);

            // 눈마다 가로로 고르게 아홉 점이다. x 눈꺼풀 위끝, y 눈의 윗선, z 눈의 아랫선
            static const float3 LeftEye[9] =
            {
                float3(597.0, 605.3, 606.0), float3(595.0, 604.6, 614.5), float3(593.5, 603.5, 618.0),
                float3(593.5, 605.8, 620.3), float3(594.0, 608.3, 621.5), float3(596.0, 611.3, 622.5),
                float3(599.0, 615.0, 622.8), float3(603.0, 620.0, 623.0), float3(608.0, 623.0, 623.2)
            };
            static const float3 RightEye[9] =
            {
                float3(605.0, 621.3, 621.8), float3(598.0, 617.0, 621.8), float3(592.5, 611.5, 621.8),
                float3(590.0, 608.0, 621.3), float3(589.0, 605.0, 620.3), float3(589.0, 602.5, 618.0),
                float3(590.0, 602.0, 615.3), float3(592.0, 602.5, 609.5), float3(597.0, 605.5, 606.0)
            };
            static const float3 LeftSpan = float3(3046.0, 3063.5, 3079.0); // 왼쪽 끝, 눈동자, 오른쪽 끝
            static const float3 RightSpan = float3(3119.0, 3142.0, 3156.0);

            static const float4 Hole = float4(3024.5, 556.0, 3183.0, 646.0); // 왼쪽, 위, 오른쪽, 아래

            sampler2D _MainTex;
            sampler2D _FlameTex;
            float _Seconds;
            float _Flicker;
            float _Lid;
            float _Wide;
            float4 _Look;
            float _Slot;
            float _RingLift;
            float _RingGlow;

            struct Attributes
            {
                float4 positionOS : POSITION;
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
                output.positionCS = UnityObjectToClipPos(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            float3 SampleDoor(float2 position)
            {
                return tex2Dlod(_MainTex, float4(position.x / DoorSize.x, 1.0 - position.y / DoorSize.y, 0.0, 0.0)).rgb;
            }

            float Hash(float2 cell)
            {
                float3 mixed = frac(float3(cell.xyx) * 0.1031);
                mixed += dot(mixed, mixed.yzx + 33.33);
                return frac((mixed.x + mixed.y) * mixed.z);
            }

            // -1에서 1까지 매끄럽게 바뀌는 잡음이다.
            float Noise(float position, float row)
            {
                float cell = floor(position);
                float ratio = frac(position);
                ratio = ratio * ratio * (3.0 - 2.0 * ratio);
                return lerp(Hash(float2(cell, row)), Hash(float2(cell + 1.0, row)), ratio) * 2.0 - 1.0;
            }

            float Remap(float value, float fromStart, float fromEnd, float toStart, float toEnd)
            {
                return toStart + (toEnd - toStart) * saturate((value - fromStart) / max(fromEnd - fromStart, 0.001));
            }

            // 안쪽은 1이고 네 변으로 갈수록 0이다.
            float BoxMask(float2 position, float4 box, float2 softness)
            {
                float2 mask = smoothstep(box.xy, box.xy + softness, position)
                    * (1.0 - smoothstep(box.zw - softness, box.zw, position));
                return mask.x * mask.y;
            }

            float3 FindEyeLines(float x, float3 span, bool isLeft)
            {
                float place = saturate((x - span.x) / (span.z - span.x)) * 8.0;
                int index = min((int)place, 7);
                float3 before = isLeft ? LeftEye[index] : RightEye[index];
                float3 after = isLeft ? LeftEye[index + 1] : RightEye[index + 1];
                return lerp(before, after, place - index);
            }

            // 눈알은 제자리에 두고, 윗눈꺼풀의 살과 먹선을 내려 덮는다. 보이는 자리에서 원화의 자리를 거꾸로 찾는다.
            float2 WarpEye(float2 position, float3 span, bool isLeft)
            {
                if (position.x <= span.x || position.x >= span.z)
                {
                    return position;
                }

                float3 lines = FindEyeLines(position.x, span, isLeft);
                float across = (position.x - span.x) / (span.z - span.x);
                float rise = _Wide * WideRise * sqrt(4.0 * across * (1.0 - across));
                float openTop = lines.y - rise;
                float seam = saturate(_Lid * 8.0) * 1.2; // 다 감으면 눈의 밝은 가장자리까지 덮는다
                float top = lerp(openTop, lines.z + seam, _Lid);

                if (position.y > top)
                {
                    float height = (position.y - openTop) / max(lines.z - openTop, 0.001);

                    if (height > 1.0)
                    {
                        return position;
                    }

                    float pupil = span.y + _Look.x * LookPixels;
                    float x = position.x < pupil
                        ? Remap(position.x, span.x, pupil - 4.0, span.x, span.y - 4.0) + max(position.x - pupil + 4.0, 0.0)
                        : Remap(position.x, pupil + 4.0, span.z, span.y + 4.0, span.z) - max(pupil + 4.0 - position.x, 0.0);
                    float3 seen = FindEyeLines(x, span, isLeft);
                    return float2(x, lerp(seen.y, seen.z, height));
                }

                float inkTop = lines.y - InkWidth;

                if (position.y > top - InkWidth)
                {
                    return float2(position.x, position.y - top + lines.y - seam);
                }

                float lidTop = lines.x - rise * 0.7;

                if (position.y < lidTop)
                {
                    float y = Remap(position.y, lines.x - BrowRoom, lidTop, lines.x - BrowRoom, lines.x);
                    return float2(position.x, min(position.y, lines.x - BrowRoom) + y - (lines.x - BrowRoom));
                }

                float edge = min(position.y - lidTop, LidEdge);
                float skin = Remap(position.y, lidTop + LidEdge, top - InkWidth, 0.0, max(inkTop - lines.x - LidEdge, 0.0));
                return float2(position.x, lines.x + edge + skin);
            }

            float2 WarpFace(float2 position)
            {
                position -= _Look.xy * LeanPixels * BoxMask(position, float4(3030.0, 556.0, 3180.0, 649.0), float2(12.0, 7.0));
                position = WarpEye(position, LeftSpan, true);
                return WarpEye(position, RightSpan, false);
            }

            // 고리는 위쪽이 걸려 있어, 들리면 아래쪽이 짧아져 보인다. 고리 밑의 나뭇결이 세로라 늘어난 티가 나지 않는다.
            float2 WarpRing(float2 position)
            {
                float across = smoothstep(3199.0, 3207.0, position.x) * (1.0 - smoothstep(3299.0, 3307.0, position.x));
                float lift = _RingLift * across;

                if (position.y <= 872.0 || position.y >= 992.0)
                {
                    return position;
                }

                position.y = position.y < 942.0 - lift
                    ? Remap(position.y, 872.0, 942.0 - lift, 872.0, 942.0)
                    : Remap(position.y, 942.0 - lift, 992.0, 942.0, 992.0);
                return position;
            }

            float3 PaintFlame(float3 color, float2 position)
            {
                float2 inside = position - FlameRect.xy;

                if (any(inside < 0.0) || any(inside > FlameRect.zw))
                {
                    return color;
                }

                float calm = smoothstep(3335.0, 3345.0, position.x) * (1.0 - smoothstep(3392.0, 3400.0, position.x));
                float tip = FlameBase - FlameHeight;
                float movedTip = lerp(tip, FlameBase - FlameHeight * (0.97 + _Flicker * 0.05 + Noise(_Seconds * 4.1, 11.0) * 0.04), calm);
                float2 source = position;

                // 불꽃 끝 위의 빈 유리를 늘이고 줄여, 유리 위 테가 딸려 내려오지 않게 한다.
                if (position.y < FlameBase && position.y > GlassTop)
                {
                    source.y = position.y > movedTip
                        ? Remap(position.y, movedTip, FlameBase, tip, FlameBase)
                        : Remap(position.y, GlassTop, movedTip, GlassTop, tip);
                }

                float height = saturate((FlameBase - source.y) / FlameHeight) * smoothstep(GlassTop, tip, source.y);
                // 굽이가 밑에서 끝으로 타고 오른다.
                float bend = Noise(_Seconds * 2.3 - height * 1.1, 3.0) * 6.5 + Noise(_Seconds * 5.7 - height * 2.6, 7.0) * 3.2;
                source.x -= bend * height * height * calm;

                float2 uv = (source - FlameRect.xy) / FlameRect.zw;
                float3 flame = tex2Dlod(_FlameTex, float4(uv.x, 1.0 - uv.y, 0.0, 0.0)).rgb;
                float2 ownUv = inside / FlameRect.zw;
                float wire = tex2Dlod(_FlameTex, float4(ownUv.x, 1.0 - ownUv.y, 0.0, 0.0)).a;
                return lerp(color, flame, (1.0 - wire) * saturate(calm * 4.0));
            }

            // 문 아래 가로대의 나무를 옮겨 덮개로 쓴다. 구멍의 먹선은 남겨 이음매를 감춘다.
            float3 PaintSlot(float3 color, float2 position)
            {
                float lead = lerp(Hole.x - 4.0, Hole.z + 4.0, _Slot);
                float across = (position.x - Hole.x) / (Hole.z - Hole.x);
                float top = lerp(561.0, 554.5, across);
                float bottom = lerp(642.5, 647.0, across);
                float isBoard = smoothstep(Hole.x, Hole.x + 1.5, position.x) * (1.0 - smoothstep(Hole.z - 1.5, Hole.z, position.x))
                    * smoothstep(top, top + 1.5, position.y) * (1.0 - smoothstep(bottom - 1.5, bottom, position.y))
                    * (1.0 - smoothstep(lead - 1.0, lead, position.x)) * step(0.001, _Slot);

                if (isBoard <= 0.0)
                {
                    return color;
                }

                float x = 3128.0 - (lead - position.x);
                float middle = 1137.0 + (x - 2990.0) * 0.072;
                float3 wood = SampleDoor(float2(x, middle + (position.y - (top + bottom) * 0.5) * 0.7));
                wood *= lerp(float3(1.4, 1.2, 1.0), float3(2.3, 1.75, 1.2), across); // 등불 쪽이 밝다
                wood *= lerp(0.35, 1.0, smoothstep(top, top + 13.0, position.y)); // 위 나무 테의 그늘이다
                wood *= smoothstep(1.5, 4.5, lead - position.x); // 판의 앞 끝에 그은 먹선이다
                return lerp(color, wood, isBoard);
            }

            // 칸마다 먼지 하나가 떠돌고, 칸이 통째로 천천히 오른다.
            float FindDust(float2 position, float cellSize, float row)
            {
                float2 drift = float2(Noise(_Seconds * 0.07, row) * 60.0, _Seconds * (5.0 + row));
                float2 place = (position + drift) / cellSize;
                float2 cell = floor(place);
                float seed = Hash(cell + row * 17.0);
                float2 wander = float2(
                    sin(_Seconds * (0.35 + seed * 0.4) + seed * 40.0),
                    cos(_Seconds * (0.28 + seed * 0.5) + seed * 70.0)) * 0.2;
                float2 middle = 0.5 + (float2(Hash(cell + 5.3 + row), Hash(cell + 9.1 + row)) - 0.5) * 0.4 + wander;
                float size = lerp(2.4, 4.4, frac(seed * 13.0));
                float speck = saturate(1.0 - length((frac(place) - middle) * cellSize) / size);
                float shine = 0.5 + 0.5 * sin(_Seconds * (0.5 + seed) + seed * 90.0);
                return speck * shine * step(0.2, frac(seed * 7.0));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 position = float2(input.uv.x, 1.0 - input.uv.y) * DoorSize;
                float3 color = SampleDoor(WarpRing(WarpFace(position)));
                color = PaintFlame(color, position);
                color = PaintSlot(color, position);

                float lampDistance = length(position - LampCenter);
                float reach = saturate(1.0 - lampDistance / LightRadius);
                reach *= sqrt(reach); // 왼쪽 뿌리까지 옅게 닿는다
                color *= 1.0 + _Flicker * reach * float3(0.30, 0.27, 0.22);

                float halo = saturate(1.0 - lampDistance / 230.0);
                color += LampColor * halo * halo * (0.022 + 0.018 * _Flicker);

                float ring = 1.0 - smoothstep(30.0, 85.0, length((position - float2(3253.0, 890.0)) * float2(1.0, 0.75)));
                color *= 1.0 + ring * _RingGlow * float3(0.75, 0.6, 0.4);

                float dustLight = saturate(1.0 - lampDistance / 430.0);
                float dust = FindDust(position, 74.0, 1.0) + FindDust(position, 112.0, 2.0);
                dust *= 1.0 - BoxMask(position, Hole, float2(2.0, 2.0)); // 눈구멍 안은 문 뒤라 먼지가 앞을 지나면 얼굴의 얼룩으로 보인다
                color += float3(1.0, 0.62, 0.28) * dust * dustLight * (1.0 + 0.25 * _Flicker);

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
