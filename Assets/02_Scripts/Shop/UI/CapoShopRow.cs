using UnityEngine;

// 일개미를 간부로 올리는 상점 줄이다. 조를 짤 일개미가 있을 때만 비워 둔 제자리에 나타나 다른 줄을 밀지 않는다.
public class CapoShopRow : MonoBehaviour
{
    [SerializeField] private ShopRow _row;
    [SerializeField] private HoldButton _button;

    private HeistManager _heist;
    private HeistTuning _tuning;
    private (int Count, bool IsAffordable) _shown;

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
        _tuning = prices.Tuning;
        _shown = (-1, false);
        Refresh();
    }

    // 다치거나 싸우는 일개미는 수가 그대로여도 조에 넣을 수 없어 매 프레임 확인한다.
    public void Refresh()
    {
        bool isOffered = !_heist.IsFinished && _heist.Shop.Capos.CheckOffer() == HeistFailure.None;
        gameObject.SetActive(isOffered);
        Money cost = _heist.Shop.Capos.Cost;
        (int Count, bool IsAffordable) state = (_heist.Shop.Capos.Count, _heist.Money.CanPay(cost));

        if (!isOffered || _shown == state)
        {
            return;
        }

        _shown = state;

        _row.Show(new ShopRowContent
        {
            Name = "간부 승진",
            Detail = $"일개미 {_tuning.CapoMergeCount}마리 한 조",
            Tip = AntGuide.DescribeCapo(_tuning),
            CountText = $"{state.Count}/{_heist.Shop.Capos.Limit}",
            Cost = cost.Amount,
            IsAffordable = state.IsAffordable,
            IsAvailable = state.IsAffordable
        });
    }

    // 승진하는 소리는 도는 개미가 낸다.
    private void OnButtonPressed()
    {
        if (_heist.Shop.PromoteCapo() != HeistFailure.None)
        {
            SoundPlayer.Instance.PlayRefusal();
        }
    }
}
