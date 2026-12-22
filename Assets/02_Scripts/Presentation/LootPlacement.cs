using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 새로 놓는 장물이 제 동네의 어느 자리에 떨어질지 고른다.
public class LootPlacement : MonoBehaviour
{
    private const float WidthShare = 0.9f;
    private const float DepthShare = 0.8f; // 비스듬히 본 땅이라 앞뒤는 조금 겹쳐 보여도 된다
    private const float CrateGap = 0.6f;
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
        new(11.8f, -0.75f), new(11.8f, 2.1f), new(11.8f, -3.4f),
        new(17.4f, -0.75f), new(17.4f, 2.1f), new(17.4f, -3.4f),
        new(23f, -0.75f), new(23f, 2.1f), new(23f, -3.4f),
        new(4.6f, -2.6f), new(4.8f, 0f), new(11.2f, 5.2f)
    }; // 주차 칸의 가로줄. 뒤 셋은 거리를 다 열기 전에 칸이 모자랄 때의 풀밭과 길가다

    [SerializeField] private Vector2[] _moonHomes = { new(26f, 11.8f) }; // 밤 언덕 위의 하늘
    [SerializeField] private MapGoodsView _goods;
    [SerializeField] private Camera _camera;
    [SerializeField] private RectTransform _cardSlots; // 화면 왼쪽 위를 덮는 카드 칸의 바탕이다

    private readonly Vector3[] _corners = new Vector3[4]; // 왼쪽 아래부터 시계 방향이다

    // 제 동네가 찼으면 엔진의 자리 가운데 빈 곳에 놓는다. 칸이 남은 장물은 반드시 놓여야 한다.
    // 카드 칸에 가리는 자리는 다른 빈 곳이 없을 때만 쓴다.
    public Vector2 Find(LootBiteView loot, Transform[] spots, IReadOnlyList<LootBiteView> others, ZoneView zone)
    {
        Vector2? hiddenPoint = null;

        foreach (Vector2 point in FindHomes(loot.Loot.Kind).Concat(spots.Select(spot => (Vector2)spot.position)))
        {
            if (!IsFree(point, loot.WholeSize, others, zone))
            {
                continue;
            }

            if (!IsBehindCardSlots(point, loot.WholeSize))
            {
                return point;
            }

            hiddenPoint ??= point;
        }

        return hiddenPoint ?? spots[loot.Loot.SpotIndex].position;
    }

    private bool IsBehindCardSlots(Vector2 point, Vector2 size)
    {
        _cardSlots.GetWorldCorners(_corners);
        Vector2 corner = _camera.ScreenToWorldPoint(_corners[3]);

        return point.x - (size.x * 0.5f) < corner.x && point.y + size.y > corner.y;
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
            _ => System.Array.Empty<Vector2>()
        };
    }

    private bool IsFree(Vector2 point, Vector2 size, IReadOnlyList<LootBiteView> others, ZoneView zone)
    {
        if (point.x + (size.x * 0.5f) > zone.FindOpenRight(point.y + (size.y * EdgeHeightRatio)) - CrateGap
            || _goods.Covers(point, size))
        {
            return false;
        }

        foreach (LootBiteView other in others)
        {
            Vector2 gap = point - (Vector2)other.transform.position;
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
