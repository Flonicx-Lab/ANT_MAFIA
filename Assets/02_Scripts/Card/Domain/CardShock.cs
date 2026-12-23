using System;
using System.Collections.Generic;

// 통째로 든 장물이 떨어질 때 다른 장물이 부서지고, 연쇄가 이어지는 것을 맡는다.
public class CardShock
{
    private readonly CardLoadout _cards;
    private readonly LootTable _table;
    private readonly LiftYard _lifts;
    private readonly Dictionary<Loot, int> _depthsByLoot = new();

    public CardShock(CardLoadout cards, LootTable table, LiftYard lifts)
    {
        _cards = cards;
        _table = table;
        _lifts = lifts;
    }

    // 부서진 장물마다 떼어 낸 조각 수를 알린다. 연쇄가 한 번 이어질 때마다 비율이 절반이 된다.
    internal void Strike(Loot arrived, StageSpec stage, Action<Loot, int> onBroken)
    {
        _depthsByLoot.TryGetValue(arrived, out int depth);
        _depthsByLoot.Remove(arrived);

        if (!_cards.Has(CardKind.Domino))
        {
            return;
        }

        bool isQuake = _cards.Has(SynergyKind.Earthquake);
        double ratio = isQuake ? _cards.Tuning.QuakePieceRatio : _cards.Tuning.DominoPieceRatio;
        ratio /= Math.Pow(2d, depth);

        foreach (Loot loot in FindTargets(arrived, isQuake))
        {
            int pieces = loot.TakePieces((int)(loot.RemainingPieces * ratio));

            if (pieces == 0)
            {
                continue;
            }

            onBroken(loot, pieces);
            Chain(loot, stage, depth + 1);
        }
    }

    // 달은 저절로 팔리지 않게, 드러난 진짜 장물은 누르기 전에 없어지지 않게 건드리지 않는다. 병과 가방은 부서지지 않는다.
    private List<Loot> FindTargets(Loot arrived, bool isQuake)
    {
        List<Loot> targets = new();

        foreach (Loot loot in _table.Loots)
        {
            bool isSafe = loot.Kind == LootKind.Moon || loot.IsKept || loot.IsBeingLifted
                || SideLoot.IsSealed(loot.Kind);

            if (loot != arrived && !isSafe && loot.RemainingPieces > 0)
            {
                targets.Add(loot);
            }
        }

        if (!isQuake && targets.Count > 1)
        {
            targets.Sort((first, second) => Math.Abs(first.SpotIndex - arrived.SpotIndex)
                .CompareTo(Math.Abs(second.SpotIndex - arrived.SpotIndex)));
            targets.RemoveRange(1, targets.Count - 1);
        }

        return targets;
    }

    private void Chain(Loot loot, StageSpec stage, int depth)
    {
        if (_cards.Has(CardKind.ChainHeist) && _lifts.StartChained(loot, stage))
        {
            _depthsByLoot[loot] = depth;
        }
    }
}
