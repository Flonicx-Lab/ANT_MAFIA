using UnityEngine;

// 통째로 든 장물이 굴에 걸렸는데 넓힐 수 있으면 상인 옆의 값표를 가리켜 사게 이끈다.
public class UpgradeCallView : MonoBehaviour
{
    private const string HoleText = "개미굴을 넓혀라!";
    private static readonly Vector2 s_tagTouch = new(0.62f, 0.85f); // 값표에서 끈을 뺀 종이의 위 끝이다

    [SerializeField] private ZoneView _zone;
    [SerializeField] private Camera _camera;
    [SerializeField] private PriceTagView _holeTag;
    [SerializeField] private CallView _holeCall;

    private HeistManager _heist;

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

    // 장물을 훔치라고 부르는 동안에는 물러난다.
    public void Follow(bool isStealing)
    {
        bool isCalling = !isStealing && _zone.CanWidenHole && HasJam;
        _holeTag.Pulse(isCalling);

        if (!isCalling)
        {
            _holeCall.Hide();
            return;
        }

        bool isFirst = _heist.Shop.Levels.GetCount(HeistPurchase.HoleWidth) == 0;
        // 값표가 손보다 앞에 그려져, 손끝을 위 끝에 대야 손이 가려지지 않는다.
        Rect tag = TipBubbleView.FindArea((RectTransform)_holeTag.transform);
        Vector2 paperTop = _camera.ScreenToWorldPoint(Rect.NormalizedToPoint(tag, s_tagTouch));
        _holeCall.Show(paperTop, Vector2.zero, HoleText, isFirst);
    }
}
