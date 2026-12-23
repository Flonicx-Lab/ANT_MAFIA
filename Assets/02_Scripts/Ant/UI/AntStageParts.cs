using UnityEngine;

// 개미 화면의 목록이 쓰는 장면의 부품을 묶어 넘긴다.
public class AntStageParts
{
    public Transform Parent { get; set; }
    public HeistAntView[] Prefabs { get; set; } // ColonyAntKind 순서다
    public LootStage Loots { get; set; }
    public CrumbView Crumbs { get; set; }
    public ZoneView Zone { get; set; }
}
