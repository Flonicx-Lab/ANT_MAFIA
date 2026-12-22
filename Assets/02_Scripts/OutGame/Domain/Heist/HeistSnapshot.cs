using System.Collections.Generic;

// 저장할 한 판의 상태를 한 시점에 복사해 담는다.
public class HeistSnapshot
{
    public int StageIndex { get; set; }
    public Money Balance { get; set; }

    // 개미가 물고 있던 짐과 미끄럼틀 위 짐의 값까지 더한 값이다.
    public Money GroundMoney { get; set; }

    // 외상 장부로 놓고 아직 갚지 않은 돈이다.
    public Money Debt { get; set; }

    // 금고에서 꺼내지 않은 상납금과 거기에 붙은 이자다.
    public Money SafeTribute { get; set; }
    public Money SafeInterest { get; set; }
    public LootKind UnlockedLoot { get; set; }

    // 구역마다 더 있는 물건 가운데 연 것이다.
    public IReadOnlyList<LootKind> OpenedSideLoots { get; set; }
    public LootKind? ErrandLoot { get; set; }

    // 열었지만 자리가 없어 아직 놓지 못한 첫 장물이다. 없으면 null이다.
    public LootKind? OwedLoot { get; set; }
    public bool IsFinished { get; set; }

    // 한 번이라도 통째로 옮긴 장물 종류다. 처음 옮길 때만 박자를 맞춘다.
    public IReadOnlyList<LootKind> LiftedKinds { get; set; }

    // 아직 훔치지 않은 종류를 놓은 횟수다. 진짜 장물이 늦어도 언제 나올지 정한다.
    public IReadOnlyDictionary<LootKind, int> PlacedCounts { get; set; }
    public IReadOnlyDictionary<HeistPurchase, int> CountsByPurchase { get; set; }
    public IReadOnlyList<HeistAntSnapshot> Ants { get; set; }
    public IReadOnlyList<HeistLootSnapshot> Loots { get; set; }
    public IReadOnlyDictionary<ShopItem, int> CountsByItem { get; set; }
    public IReadOnlyDictionary<ColonyAntKind, ShopItem> EquipmentByKind { get; set; }

    // 황금 주문을 산 뒤 다 없앤 횟수다.
    public IReadOnlyDictionary<LootKind, int> TheftsByLoot { get; set; }

    // 암시장 규칙 칸에 나와 있던 물건이다. 다 팔렸으면 null이다.
    public ShopItem? RuleOffer { get; set; }

    public CardSnapshot Cards { get; set; }
}
