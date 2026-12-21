using System;

// 단계 번호에 맞는 카메라 크기 배율을 계산한다.
public static class ZoomRule
{
    // 단계가 넘어갈 때마다 곱해지는 배율이다(줌아웃 스펙: 20%씩).
    public const float GrowthPerStage = 1.2f;

    public static float CalculateScale(int stageIndex)
    {
        if (stageIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stageIndex), "단계 번호는 0 이상이어야 합니다.");
        }

        return MathF.Pow(GrowthPerStage, stageIndex);
    }
}
