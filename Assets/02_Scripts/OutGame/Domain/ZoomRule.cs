using System;

// 단계 번호에 맞는 카메라 크기 배율을 계산한다.
public static class ZoomRule
{
    // 단계별 화면 배율이다(기획서 5.7). 단계 수는 서버 기획표의 단계 수와 같아야 한다.
    private static readonly float[] s_screenScales = { 1.00f, 0.80f, 0.60f, 0.40f, 0.25f };

    public static int StageCount => s_screenScales.Length;

    // 화면 배율의 역수다. 카메라 크기에 곱하면 화면이 그 배율로 줄어 보인다.
    public static float CalculateScale(int stageIndex)
    {
        if (stageIndex < 0 || stageIndex >= StageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(stageIndex), "단계 번호가 배율표에 없습니다.");
        }

        return 1f / s_screenScales[stageIndex];
    }
}
