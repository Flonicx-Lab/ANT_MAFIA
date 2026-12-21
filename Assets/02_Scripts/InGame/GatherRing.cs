using UnityEngine;

// 집결한 개미가 본체를 둘러싸고 설 자리를 계산한다.
public static class GatherRing
{
    // 한 고리가 차면 바깥에 새 고리를 만든다.
    private const int SlotsPerRing = 8;
    private const float RingAngle = 2f * Mathf.PI / SlotsPerRing;
    private const float RingSpacing = 0.6f;

    public static Vector3 CalculateSlot(Vector3 center, float firstRadius, int index)
    {
        int ring = index / SlotsPerRing;
        float angle = (index % SlotsPerRing) * RingAngle;
        var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

        return center + (direction * (firstRadius + (ring * RingSpacing)));
    }
}
