using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 새로 놓는 장물이 제 동네의 어느 자리에 떨어질지 고른다.
public class LootPlacement : MonoBehaviour
{
    private const float WidthShare = 0.9f;
    private const float DepthShare = 0.8f; // 비스듬히 본 땅이라 앞뒤는 조금 겹쳐 보여도 된다
    private const float BorderGap = 0.6f;
    private const float EdgeHeightRatio = 0.3f;

    // 앞에서부터 채운다. 앞쪽 자리는 그 장물이 처음 열리는 구역 안에 있어야 한다.
    [SerializeField]
    private Vector2[] _donutHomes =
    {
        new(-2.6f, 2.2f), new(-0.8f, 2.4f), new(-3.6f, 3.8f), new(-1.8f, 4f), new(0f, 4f),
        new(-0.4f, 0.8f), new(-4.4f, 2.2f), new(-5.4f, 3.9f), new(-2.2f, 0.6f), new(-7.2f, 3.6f)
    }; // 체크무늬 천

    [SerializeField]
    private Vector2[] _melonHomes =
    {
        new(2.8f, 5.2f), new(5.1f, 4.3f), new(0.6f, 6.1f), new(-1.7f, 6.3f),
        new(6.3f, 2.1f), new(-4f, 6.4f), new(-6.3f, 6.2f), new(-8.6f, 6f),
        new(-3.2f, 8.7f), new(-0.8f, 8.3f), new(1.7f, 7.7f), new(4.3f, 6.8f),
        new(-5.6f, 9f), new(-8f, 8.8f), new(6.8f, 5.6f), new(4.6f, 9.2f)
    }; // 덩굴에 둘러싸인 흙자리

    [SerializeField]
    private Vector2[] _carHomes =
    {
        new(12f, -0.75f), new(12f, 2.1f), new(12f, -3.6f),
        new(20.6f, -3.6f), new(20.6f, -0.75f),
        new(3.2f, -3.4f), new(3.2f, -0.4f), new(9f, 5.2f)
    }; // 주차 칸의 가로줄. 뒤 셋은 거리를 다 열기 전에 칸이 모자랄 때의 풀밭과 길가다

    // 특수한 물건은 원래 장물 사이에 섞이되 줄을 맞추지 않는다. 냄새와 꿀이 곁의 장물에 닿는 자리다.
    [SerializeField] private Vector2[] _cheeseHomes = { new(-4.6f, 1.2f) };
    [SerializeField] private Vector2[] _wineHomes = { new(0.9f, 2.9f), new(-5.6f, 2.6f) };
    [SerializeField] private Vector2[] _hiveHomes = { new(3.6f, 2.6f), new(-0.2f, 7.2f) };
    [SerializeField] private Vector2[] _bagHomes = { new(6.2f, 4.2f), new(7f, 6.6f) };

    [SerializeField] private Vector2[] _moonHomes = { new(23.4f, 11.8f) }; // 밤 언덕 위의 하늘
    [SerializeField] private MapGoodsView _goods;

    // 제 동네가 찼으면 엔진의 자리 가운데 빈 곳에 놓는다. 칸이 남은 장물은 반드시 놓여야 한다.
    public Vector2 Find(LootBiteView loot, Transform[] spots, IReadOnlyList<LootBiteView> others, ZoneView zone)
    {
        foreach (Vector2 point in FindHomes(loot.Loot.Kind).Concat(spots.Select(spot => (Vector2)spot.position)))
        {
            if (IsFree(point, loot.WholeSize, others, zone))
            {
                return point;
            }
        }

        return spots[loot.Loot.SpotIndex].position;
    }

    // 각설탕은 제 동네가 따로 없어 엔진의 자리 순서를 그대로 쓴다.
    private Vector2[] FindHomes(LootKind kind)
    {
        return kind switch
        {
            LootKind.Donut => _donutHomes,
            LootKind.Watermelon => _melonHomes,
            LootKind.Car => _carHomes,
            LootKind.Moon => _moonHomes,
            LootKind.Cheese => _cheeseHomes,
            LootKind.Wine => _wineHomes,
            LootKind.Hive => _hiveHomes,
            LootKind.CashBag => _bagHomes,
            _ => System.Array.Empty<Vector2>()
        };
    }

    private bool IsFree(Vector2 point, Vector2 size, IReadOnlyList<LootBiteView> others, ZoneView zone)
    {
        var seen = Vector2.Scale(size, new Vector2(WidthShare, DepthShare));
        var area = new Rect(point - new Vector2(seen.x * 0.5f, 0f), seen);

        if (point.x + (size.x * 0.5f) > zone.FindOpenRight(point.y + (size.y * EdgeHeightRatio)) - BorderGap
            || _goods.Covers(point, size)
            || zone.HidesOwner(area))
        {
            return false;
        }

        foreach (LootBiteView other in others)
        {
            Vector2 gap = point - other.Lift.HomePoint; // 들려 갔어도 되돌아올 자리를 비워 둔다
            float depth = gap.y > 0f ? other.WholeSize.y : size.y; // 앞에 선 쪽의 키만큼 떨어져야 한다

            if (Mathf.Abs(gap.x) < (size.x + other.WholeSize.x) * 0.5f * WidthShare
                && Mathf.Abs(gap.y) < depth * DepthShare)
            {
                return false;
            }
        }

        return true;
    }
}
