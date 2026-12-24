using UnityEngine;

// 통째로 든 장물이 굴에 걸리면 상인 옆의 값표를 가리켜 넓히게 이끈다. 돈이 모자라면 모자란 값을 알린다.
public class UpgradeCallView : MonoBehaviour
{
    private const string HoleText = "개미굴을 넓혀라!";
    private static readonly Vector2 s_tagTouch = new(0.62f, 0.85f); // 값표에서 끈을 뺀 종이의 위 끝이다

    [SerializeField] private ZoneView _zone;
    [SerializeField] private Camera _camera;
    [SerializeField] private PriceTagView _holeTag;
    [SerializeField] private CallView _holeCall;

    private HeistManager _heist;

    public bool IsCalling { get; private set; }

    private bool HasJam
    {
        get
        {
            foreach (Loot loot in _heist.Loot.Loots)
            {
                if (loot.IsJammed)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public void Begin(HeistManager heist) => _heist = heist;

    // 장물을 훔치라고 부르는 동안에는 물러나되, 걸린 달은 먼저 알린다.
    public void Follow(bool isStealing)
    {
        IsCalling = (!isStealing || _heist.Lift.IsMoonJammed) && !_heist.IsFinished && _zone.HasHoleTag && HasJam;
        bool canBuy = IsCalling && _heist.Money.CanPay(_heist.Shop.GetCost(HeistPurchase.HoleWidth));
        _holeTag.Pulse(canBuy);

        if (!IsCalling)
        {
            _holeCall.Hide();
            return;
        }

        bool hasHand = canBuy && _heist.Shop.Levels.GetCount(HeistPurchase.HoleWidth) == 0;
        // 값표가 손보다 앞에 그려져, 손끝을 위 끝에 대야 손이 가려지지 않는다.
        Rect tag = TipBubbleView.FindArea((RectTransform)_holeTag.transform);
        Vector2 paperTop = _camera.ScreenToWorldPoint(Rect.NormalizedToPoint(tag, s_tagTouch));
        _holeCall.Show(paperTop, Vector2.zero, canBuy ? HoleText : DescribeShortage(), hasHand);
    }

    private string DescribeShortage()
    {
        Money shortage = _heist.Shop.GetCost(HeistPurchase.HoleWidth).Subtract(_heist.Money.Balance);

        return $"{shortage.ToCostText()} 더 모아 {HoleText}";
    }
}
