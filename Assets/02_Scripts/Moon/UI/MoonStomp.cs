using UnityEngine;

// 구멍에 걸린 달을 개미들이 뛰며 밟을 때, 그 순간 뛰는 자리와 달이 잠긴 깊이를 셈한다.
public readonly struct MoonStomp
{
    public const int AntCount = 7; // 달 위에 올라 뛰는 개미의 수다
    public const float JumpHeight = 0.9f;
    private const float Spread = 0.7f; // 달 폭의 이만큼에 늘어선다
    private const float StompShare = 0.75f; // 밟는 동안이고, 나머지는 빠져 내려가는 동안이다
    private const float SinkRatio = 0.35f;
    // 밟을 때마다 달이 잠기는 깊이다. 마지막 값부터 저절로 빠진다.
    private static readonly float[] s_depths = { 0f, 0.28f, 0.42f, 0.55f };

    private readonly float _ratio;

    public bool IsStomping => _ratio < StompShare;

    // 지금까지 발이 달에 닿은 횟수다.
    public int LandedCount => Mathf.Min(s_depths.Length - 1, (int)(_ratio / StompShare * (s_depths.Length - 1)));

    // 밟을 때마다 0에서 떠올랐다 0으로 내려온다.
    public float Hop
    {
        get
        {
            float beat = Mathf.Repeat(_ratio / StompShare * (s_depths.Length - 1), 1f);

            return 4f * beat * (1f - beat);
        }
    }

    // 발이 닿는 순간마다 쑥 내려가고, 다 밟으면 그대로 빠진다.
    public float Depth
    {
        get
        {
            int last = s_depths.Length - 1;

            if (!IsStomping)
            {
                return Mathf.Lerp(s_depths[last], 1f, (_ratio - StompShare) / (1f - StompShare));
            }

            float stomps = _ratio / StompShare * last;
            int landed = (int)stomps;
            float push = Mathf.SmoothStep(0f, 1f, (stomps - landed) / SinkRatio);

            return Mathf.Lerp(s_depths[Mathf.Max(0, landed - 1)], s_depths[landed], push);
        }
    }

    // ratio는 밟아 넣기 전체에서 지난 비율이다.
    public MoonStomp(float ratio) => _ratio = ratio;

    // 달의 윗면에 어깨를 맞대고 올라 함께 뛴다. half는 달의 폭과 높이의 절반이다.
    public Vector2 FindPoint(int index, Vector2 center, Vector2 half)
    {
        float side = Mathf.Lerp(-Spread, Spread, index / (AntCount - 1f));
        float top = half.y * Mathf.Sqrt(1f - (side * side));

        return center + new Vector2(side * half.x, top + (JumpHeight * Hop));
    }
}
