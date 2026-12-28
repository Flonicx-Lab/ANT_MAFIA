using UnityEngine;

// 달 부하 하나가 이번 프레임에 서는 자리와 자세다.
public struct HenchmanPose
{
    public Vector2 Foot { get; set; }

    // 발을 축으로 기운 정도다.
    public float Degrees { get; set; }

    // 0보다 크면 키가 늘고 작으면 눌린다.
    public float Stretch { get; set; }

    public bool IsFacingRight { get; set; }

    public int Order { get; set; }
}
