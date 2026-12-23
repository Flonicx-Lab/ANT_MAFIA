using UnityEngine;
using UnityEngine.Serialization;

// 개미나 강화 하나를 사는 상점 줄이다.
public class CrewShopRow : MonoBehaviour
{
    [SerializeField] private ShopRow _row;
    [SerializeField] private HoldButton _button;
    [SerializeField] private HeistPurchase _purchase;
    [SerializeField] private string _name; // 개미 줄의 이름과 설명은 AntGuide가 정하므로 비워 둔다
    [FormerlySerializedAs("_tip")]
    [SerializeField] private string _detail;

    private HeistManager _heist;
    private PurchaseSpec _spec;
    private HeistTuning _tuning;
    private EffectMeter _meter;
    private bool _isRetired;

    private void OnEnable()
    {
        _button.Pressed += OnButtonPressed;
    }

    private void OnDisable()
    {
        _button.Pressed -= OnButtonPressed;
    }

    public void Begin(HeistManager heist, HeistPriceTable prices)
    {
        _heist = heist;
        _spec = prices.Purchases[_purchase];
        _tuning = prices.Tuning;
        _meter = new EffectMeter(heist, prices);
    }

    // 다 산 줄을 치운다. 누르던 줄이 사라져 아랫줄이 대신 눌리지 않게, 묶음을 열거나 구역이 바뀔 때만 부른다.
    public void Retire()
    {
        _isRetired = _heist.Shop.Levels.CheckOffer(_purchase, _heist.Zone.StageIndex) == HeistFailure.MaxReached;
    }

    // 지금 살 수 있는 것과 다음 구역에 열릴 것만 보여 줄이 길어지지 않게 한다.
    public void Refresh()
    {
        bool isShown = !_isRetired && IsNear();
        gameObject.SetActive(isShown);

        if (isShown)
        {
            _row.Show(CreateContent());
        }
    }

    private bool IsNear()
    {
        CrewLevels levels = _heist.Shop.Levels;

        return levels.CheckOffer(_purchase, _heist.Zone.StageIndex) == HeistFailure.MaxReached
            || (levels.IsTraineeHired(_purchase)
                && levels.FindOpenStageIndex(_purchase) <= _heist.Zone.StageIndex + 1);
    }

    private void OnButtonPressed()
    {
        SoundPlayer.Instance.PlayPurchase(_heist.Shop.Buy(_purchase));
    }

    private ShopRowContent CreateContent()
    {
        HeistFailure offer = _heist.Shop.Levels.CheckOffer(_purchase, _heist.Zone.StageIndex);

        int count = _heist.Shop.Levels.GetCappedCount(_purchase);
        bool isKnown = count > 0 || CrewLevels.FindTrainee(_purchase) != null;

        if (offer == HeistFailure.NotUnlocked && !isKnown)
        {
            return new ShopRowContent { Notice = DescribeNextLock(), IsLocked = true };
        }

        ShopRowContent content = new()
        {
            Name = AntGuide.FindName(_purchase) ?? _name,
            Detail = AntGuide.DescribeJob(_purchase, _tuning) ?? _detail,
            Tip = AntGuide.DescribeBenefit(_purchase, _tuning)
                ?? EffectGuide.Describe(_purchase, _meter, offer == HeistFailure.MaxReached),
            CountText = $"{count}/{_spec.MaxCount}"
        };

        if (offer == HeistFailure.MaxReached)
        {
            content.PriceText = "MAX";
            return content;
        }

        // 이미 샀거나 그 개미가 있는 것은 이름을 남기고 다음 하나가 열릴 구역만 알린다.
        if (offer == HeistFailure.NotUnlocked)
        {
            content.Detail = DescribeNextLock();
            return content;
        }

        Money cost = _heist.Shop.Levels.GetCost(_purchase);
        content.Cost = cost.Amount;
        content.IsAffordable = _heist.Money.CanPay(cost);
        content.IsAvailable = content.IsAffordable;

        return content;
    }

    // 최대까지 샀으면 다음에 열릴 구역이 없어 부르지 않는다.
    private string DescribeNextLock() => ShopRowContent.DescribeStageLock(
        _heist.Shop.Levels.FindOpenStageIndex(_purchase));
}
