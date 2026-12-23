using System.Collections.Generic;

// 황금 주문을 산 뒤 다 없앤 장물을 종류별로 세고, 다음에 놓을 장물이 황금인지 정한다.
public class GoldenOrder
{
    private readonly int _theftsToGold;
    private readonly Dictionary<LootKind, int> _theftsByLoot = new();

    public IReadOnlyDictionary<LootKind, int> TheftsByLoot => _theftsByLoot;

    public GoldenOrder(int theftsToGold)
    {
        _theftsToGold = theftsToGold;
    }

    internal void Restore(IReadOnlyDictionary<LootKind, int> theftsByLoot)
    {
        _theftsByLoot.Clear();

        foreach (KeyValuePair<LootKind, int> pair in theftsByLoot)
        {
            _theftsByLoot.Add(pair.Key, pair.Value);
        }
    }

    internal void AddTheft(LootKind kind) => _theftsByLoot[kind] = _theftsByLoot.GetValueOrDefault(kind) + 1;

    // 참이면 이번에 놓는 장물이 황금이고, 셈은 0부터 다시 시작한다.
    internal bool TryTakeGold(LootKind kind)
    {
        return _theftsByLoot.GetValueOrDefault(kind) >= _theftsToGold && _theftsByLoot.Remove(kind);
    }
}
