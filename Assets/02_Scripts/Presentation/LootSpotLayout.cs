using System.Collections.Generic;
using UnityEngine;

// 장물의 왼쪽, 오른쪽, 앞쪽에 개미가 겹치지 않게 붙어 설 자리를 나눈다. 하늘의 장물은 겉에 고루 매단다.
public class LootSpotLayout
{
    private const float SideRowGap = 0.44f;
    private const float SideHeightRatio = 0.55f; // 옆 개미가 이보다 높으면 떠 보인다
    private const float FrontColumnGap = 0.95f;
    private const float FrontRowGap = 0.48f;
    private const float FrontBodyLength = 0.75f; // 입에서 뒤로 뻗는 몸이 왼쪽 개미를 덮지 않게 한다
    private const float FrontFirstX = 0.08f;
    private const int OrdersPerUnit = 4;
    private const int SideOrder = 2;
    private const int FrontOrder = 3;
    private const float HangReachRatio = 0.86f; // 가장자리를 물되 몸은 장물 안쪽에 둔다
    private const float HangTurnRadians = 2.4f; // 이만큼씩 돌며 놓으면 원 안에 고르게 퍼진다

    private readonly List<Spot> _spots = new();
    private readonly float _height;

    private struct Spot
    {
        public Vector2 Goal; // 장물 바닥 가운데에서 본 입의 자리다
        public bool IsFront;
        public bool IsRightSide;
    }

    public LootSpotLayout(int count, Vector2 size, bool isHanging)
    {
        _height = size.y;

        if (isHanging)
        {
            AddHanging(count, size);
            return;
        }

        List<Spot> left = BuildSide(size, false);
        List<Spot> right = BuildSide(size, true);
        List<Spot> front = BuildFront(size, count);

        // 개미가 적을 때도 사방에 퍼지게 번갈아 담는다.
        for (int i = 0; _spots.Count < count; i++)
        {
            TryAdd(left, i, count);
            TryAdd(right, i, count);
            TryAdd(front, i, count);
        }
    }

    public Vector2 FindGoal(int index) => _spots[index].Goal;

    public bool IsFront(int index) => _spots[index].IsFront;

    public bool IsRightSide(int index) => _spots[index].IsRightSide;

    // 낮게 선 개미일수록 앞에 그린다.
    public int FindOrder(int index)
    {
        Spot spot = _spots[index];
        int depth = Mathf.Max(0, Mathf.RoundToInt((_height - spot.Goal.y) * OrdersPerUnit));

        return (spot.IsFront ? FrontOrder : SideOrder) + depth;
    }

    // 몸이 장물 가운데 쪽에 오도록 왼쪽 자리는 왼쪽을, 오른쪽 자리는 오른쪽을 본다.
    private void AddHanging(int count, Vector2 size)
    {
        var middle = new Vector2(0f, size.y * 0.5f);

        for (int i = 0; i < count; i++)
        {
            float reach = Mathf.Sqrt((i + 0.5f) / count) * HangReachRatio * 0.5f;
            float angle = i * HangTurnRadians;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
            Vector2 goal = middle + (offset * size);
            _spots.Add(new Spot { Goal = goal, IsFront = true, IsRightSide = goal.x < 0f });
        }
    }

    private static List<Spot> BuildSide(Vector2 size, bool isRightSide)
    {
        float x = (isRightSide ? 0.5f : -0.5f) * size.x;
        float first = isRightSide ? 0.56f : 0.62f;
        float highest = Mathf.Max(first, size.y * SideHeightRatio);
        List<Spot> spots = new()
        {
            new Spot { Goal = new Vector2(x, first), IsRightSide = isRightSide },
            new Spot { Goal = new Vector2(x, first - SideRowGap), IsRightSide = isRightSide }
        };

        for (float y = first + SideRowGap; y <= highest; y += SideRowGap)
        {
            spots.Add(new Spot { Goal = new Vector2(x, y), IsRightSide = isRightSide });
        }

        return spots;
    }

    // 아래 줄부터 가운데에서 바깥으로 채운다. 홀수 줄은 반 칸 어긋난다.
    private static List<Spot> BuildFront(Vector2 size, int count)
    {
        List<Spot> spots = new();
        float leftLimit = (size.x * -0.5f) + FrontBodyLength;
        float rightLimit = size.x * 0.5f;

        for (int row = 0; spots.Count < count; row++)
        {
            float middle = FrontFirstX - (row % 2 * FrontColumnGap * 0.5f);
            float y = 0.16f + (row * FrontRowGap);
            float x = row % 2 == 0 ? middle : Mathf.Max(middle, Mathf.Min(leftLimit, FrontFirstX));
            spots.Add(new Spot { Goal = new Vector2(x, y), IsFront = true });

            for (int step = 1; step * FrontColumnGap < size.x; step++)
            {
                TryAddFront(spots, new Vector2(x + (step * FrontColumnGap), y), leftLimit, rightLimit);
                TryAddFront(spots, new Vector2(x - (step * FrontColumnGap), y), leftLimit, rightLimit);
            }
        }

        return spots;
    }

    private static void TryAddFront(List<Spot> spots, Vector2 goal, float leftLimit, float rightLimit)
    {
        if (goal.x >= leftLimit && goal.x <= rightLimit)
        {
            spots.Add(new Spot { Goal = goal, IsFront = true });
        }
    }

    private void TryAdd(List<Spot> source, int index, int count)
    {
        if (index < source.Count && _spots.Count < count)
        {
            _spots.Add(source[index]);
        }
    }
}
