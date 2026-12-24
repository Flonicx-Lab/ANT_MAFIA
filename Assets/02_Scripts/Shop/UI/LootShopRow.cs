using UnityEngine;

// 장물 하나를 열고 놓는 상점 줄이다.
public class LootShopRow : MonoBehaviour
{
    public const string PlacingClosedText = "달 해금 후 배치 불가";

    private static readonly string[] s_lootNames = { "각설탕", "도넛", "수박", "자동차", "달", "치즈", "포도주병", "벌집", "현금 가방" };

    [SerializeField] private ShopRow _row;
    [SerializeField] private HoldButton _button;
    [SerializeField] private LootKind _kind;

    private HeistManager _heist;
    private LootSpec _spec;
    private bool _isPlacing;
    private HeistTuning _tuning;

    private bool IsUnlocked => _heist.Loot.IsLootOpen(_kind);

    private bool IsSide => SideLoot.IsSide(_kind);

    private LootKind Home => SideLoot.GetHome(_kind);

    public static string FindName(LootKind kind) => s_lootNames[(int)kind];

    private void OnEnable()
    {
        _button.Pressed += OnButtonPressed;
    }

    private void Update()
    {
        // 누른 채 판을 멈추면 떼는 알림이 오지 않아, 멈춘 동안 저절로 놓일 수 있다.
        if (_isPlacing && _button.IsHeld && Time.timeScale > 0f)
        {
            _heist.Loot.PlaceLoot(_kind);
        }
    }

    private void OnDisable()
    {
        _button.Pressed -= OnButtonPressed;
    }

    public void Begin(HeistManager heist, HeistPriceTable prices)
    {
        _heist = heist;
        _spec = prices.Loots[(int)_kind];
        _tuning = prices.Tuning;
    }

    public void Refresh()
    {
        _row.Show(CreateContent());
    }

    // 여는 누름을 떼지 않았을 때 이어서 놓지 않도록, 누르는 순간에 할 일을 정한다.
    private void OnButtonPressed()
    {
        _isPlacing = IsUnlocked;

        if (_isPlacing)
        {
            // 놓인 장물은 땅에 닿을 때 소리를 낸다.
            if (_heist.Loot.PlaceLoot(_kind) != HeistFailure.None)
            {
                SoundPlayer.Instance.PlayRefusal();
            }

            return;
        }

        SoundPlayer.Instance.PlayPurchase(IsSide ? _heist.Loot.OpenSideLoot(_kind) : _heist.Loot.UnlockNextLoot());
    }

    private ShopRowContent CreateContent()
    {
        if (_heist.Zone.StageIndex < (int)Home)
        {
            // 바로 위의 원래 장물 줄이 같은 까닭을 이미 적어 이름만 적는다.
            return IsSide
                ? new ShopRowContent { Notice = s_lootNames[(int)_kind], IsLocked = true }
                : CreateLockedContent(ShopRowContent.DescribeStageLock((int)Home));
        }

        // 특수한 물건은 제 구역의 원래 장물 뒤에, 원래 장물은 앞 구역의 장물 뒤에 연다.
        LootKind previous = IsSide ? Home : _kind - 1;

        if (_kind != LootKind.Sugar && !_heist.Loot.IsLootOpen(previous))
        {
            return CreateLockedContent($"{FindName(previous)} 해금 필요");
        }

        if (_heist.Loot.IsPlacingClosed && _kind != LootKind.Moon)
        {
            return CreateLockedContent(PlacingClosedText);
        }

        if (!IsUnlocked && _heist.Loot.NeedsWiderHole(_kind))
        {
            return CreateLockedContent("굴 확장 필요");
        }

        ShopRowContent content = new()
        {
            Name = s_lootNames[(int)_kind],
            Detail = IsSide ? SideLootGuide.DescribeUse(_kind, _tuning) : $"총 판매가 ${_spec.Pieces * _spec.PiecePrice:#,##0.##}",
            Tip = IsSide ? SideLootGuide.DescribeEffect(_kind, _spec, _tuning) : DescribeCarry()
        };

        if (IsUnlocked && _kind == LootKind.Moon)
        {
            content.PriceText = "보유 중";
            return content;
        }

        ApplyOffer(content);

        return content;
    }

    // 달은 진화를 만들지 않아 무게만 알린다.
    private string DescribeCarry()
    {
        string weight = _spec.PieceWeightRatio > 1d ? "이동 속도 감소" : null;

        if (_kind == LootKind.Moon)
        {
            return weight;
        }

        // 진화 순서는 장물 순서와 같고 앞에 None이 하나 있다.
        string evolution = AntGuide.FindName((AntEvolution)((int)_kind + 1));
        string reward = $"운반 {_tuning.CarriesToEvolve}번\n{evolution}로 진화";

        return weight == null ? reward : $"{reward}\n{weight}";
    }

    private void ApplyOffer(ShopRowContent content)
    {
        // 원래 장물은 자리가 없어도 열고, 첫 하나를 나중에 놓는다.
        bool hasRoom = (!IsUnlocked && !IsSide) || _heist.Loot.HasRoom(_kind);
        bool isPlaced = _heist.Loot.IsAlreadyPlaced(_kind);
        decimal cost = IsUnlocked ? _spec.PlaceCost : _spec.OpenCost;

        content.Cost = cost;
        content.IsAffordable = _heist.Money.CanPay(new Money(cost));
        bool isOnCredit = IsUnlocked && _heist.Loot.CanPlaceOnCredit(_kind);
        content.IsAvailable = (content.IsAffordable || isOnCredit) && hasRoom && !isPlaced;
        content.CountText = isOnCredit ? "외상" : IsUnlocked ? "배치" : "해금";

        if (isPlaced || !hasRoom)
        {
            content.CountText = isPlaced ? "배치됨" : "빈자리 없음";
        }
    }

    private ShopRowContent CreateLockedContent(string reason)
    {
        return new ShopRowContent { Name = s_lootNames[(int)_kind], Detail = reason, IsLocked = true };
    }
}
