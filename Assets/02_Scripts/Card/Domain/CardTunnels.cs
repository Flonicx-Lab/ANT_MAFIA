using System;
using System.Collections.Generic;

// 장물 옆에 열린 작은 구멍과 구멍마다 받을 수 있는 짐의 수다.
public class CardTunnels
{
    private readonly Dictionary<Loot, (double RemainingSeconds, double Room)> _holesByLoot = new();
    private readonly List<Loot> _openLoots = new();
    private readonly double _perSecond;

    public IReadOnlyList<Loot> OpenLoots => _openLoots;

    public CardTunnels(double perSecond)
    {
        _perSecond = perSecond;
    }

    // 이미 열려 있으면 남은 시간만 늘린다. 처음 열 때는 한 마리를 바로 받는다.
    internal void Open(Loot loot, double seconds)
    {
        if (!_holesByLoot.TryGetValue(loot, out (double RemainingSeconds, double Room) hole))
        {
            _openLoots.Add(loot);
            hole = (0d, 1d);
        }

        _holesByLoot[loot] = (Math.Max(hole.RemainingSeconds, seconds), hole.Room);
    }

    // 들린 장물은 자리를 떠나므로 그 옆의 구멍도 닫는다.
    internal void Advance(double seconds)
    {
        for (int i = _openLoots.Count - 1; i >= 0; i--)
        {
            Loot loot = _openLoots[i];
            (double remainingSeconds, double room) = _holesByLoot[loot];
            remainingSeconds -= seconds;

            if (remainingSeconds <= 0d || loot.IsBeingLifted || loot.RemainingPieces == 0)
            {
                _openLoots.RemoveAt(i);
                _holesByLoot.Remove(loot);
                continue;
            }

            _holesByLoot[loot] = (remainingSeconds, Math.Min(1d, room + (_perSecond * seconds)));
        }
    }

    internal bool TryEnter(Loot loot)
    {
        if (!_holesByLoot.TryGetValue(loot, out (double RemainingSeconds, double Room) hole) || hole.Room < 1d)
        {
            return false;
        }

        _holesByLoot[loot] = (hole.RemainingSeconds, hole.Room - 1d);

        return true;
    }
}
