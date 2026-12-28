using System.Collections.Generic;
using UnityEngine;

// 새 돈이 누울 자리를 다른 돈과 겹치지 않게 고른다.
public class CoinPlaces
{
    private const int MaxCoins = 60;
    private const int LandingTries = 8;

    private readonly CoinGround _land;
    private readonly IReadOnlyList<CoinView> _coins;
    private readonly IReadOnlyList<CoinView> _lying;

    // 두 목록은 동전 화면의 것이다. 보기만 한다.
    public CoinPlaces(CoinGround land, IReadOnlyList<CoinView> coins, IReadOnlyList<CoinView> lying)
    {
        _land = land;
        _coins = coins;
        _lying = lying;
    }

    // 바닥이 가득 차면 가까이 누운 동전의 자리를 준다. 받은 쪽이 그 동전에 합친다.
    public Vector2 PickLanding()
    {
        CoinView lying = CountStaying() > MaxCoins ? FindNearestLying(_land.Pick(0f)) : null;

        return lying != null ? lying.Landing : PickEmptiest(0f);
    }

    // 여러 자리 가운데 다른 동전과 가장 먼 곳을 골라 고르게 흩는다. margin은 땅 끝에서 띄울 거리다.
    public Vector2 PickEmptiest(float margin)
    {
        Vector2 best = _land.Pick(margin);
        float bestGap = MeasureGap(best);

        for (int i = 1; i < LandingTries; i++)
        {
            Vector2 point = _land.Pick(margin);
            float gap = MeasureGap(point);

            if (gap > bestGap)
            {
                best = point;
                bestGap = gap;
            }
        }

        return best;
    }

    public CoinView FindNearestLying(Vector2 point)
    {
        CoinView nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (CoinView coin in _lying)
        {
            if (coin.IsBundle)
            {
                continue;
            }

            float distance = Vector2.Distance(coin.Landing, point);

            if (distance < nearestDistance)
            {
                nearest = coin;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    // 주워져 사라지는 중인 동전과 따로 두는 돈다발은 자리를 차지하지 않는다.
    private int CountStaying()
    {
        int count = 0;

        foreach (CoinView coin in _coins)
        {
            count += coin.State == CoinState.Leaving || coin.IsBundle ? 0 : 1;
        }

        return count;
    }

    private float MeasureGap(Vector2 point)
    {
        float gap = float.MaxValue;

        foreach (CoinView coin in _coins)
        {
            gap = Mathf.Min(gap, Vector2.Distance(coin.Landing, point));
        }

        return gap;
    }
}
