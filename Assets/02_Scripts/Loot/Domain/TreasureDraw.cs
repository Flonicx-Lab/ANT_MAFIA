using System;
using System.Collections.Generic;

// 종류마다 몇 번째로 놓은 것이 진짜 장물인지 뽑는다. 한 번 훔친 종류는 더 뽑지 않는다.
public class TreasureDraw
{
    // LootKind 순서다. 앞 번호부터 뒤 번호 사이에서 고르게 나오고, 뒤 번호에는 반드시 나온다. 달과 특수한 물건은 뽑지 않는다.
    private static readonly (int First, int Last)[] s_ranges = { (2, 4), (2, 4), (2, 3), (1, 2) };

    private readonly Random _random;
    private readonly HashSet<LootKind> _stolenKinds = new();
    private readonly Dictionary<LootKind, int> _placedCounts = new();

    public TreasureDraw(Random random)
    {
        _random = random;
    }

    public Dictionary<LootKind, int> CopyCounts() => new(_placedCounts);

    // 이 값이 생기기 전에 저장한 기록은 비어 있다.
    internal void Restore(IReadOnlyDictionary<LootKind, int> placedCounts)
    {
        _placedCounts.Clear();

        if (placedCounts == null)
        {
            return;
        }

        foreach (KeyValuePair<LootKind, int> pair in placedCounts)
        {
            _placedCounts[pair.Key] = pair.Value;
        }
    }

    internal void MarkStolen(LootKind kind) => _stolenKinds.Add(kind);

    // 놓을 때마다 한 번만 부른다. 훔치기 전에 부서져 없어지면 다시 뽑고, 뒤 번호를 지났으면 바로 나온다.
    internal bool Draw(LootKind kind, bool isAlreadyPlaced)
    {
        if (kind >= LootKind.Moon || _stolenKinds.Contains(kind))
        {
            return false;
        }

        _placedCounts.TryGetValue(kind, out int count);
        count++;
        _placedCounts[kind] = count;
        (int first, int last) = s_ranges[(int)kind];

        if (isAlreadyPlaced || count < first)
        {
            return false;
        }

        return count >= last || _random.Next(last - count + 1) == 0;
    }
}
