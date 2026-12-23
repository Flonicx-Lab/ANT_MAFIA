using UnityEngine;

// 일개미를 간부로 합치는 상점 줄이다. 합칠 수 있을 때만 비워 둔 제자리에 나타나 다른 줄을 밀지 않는다.
public class CapoShopRow : MonoBehaviour
{
    [SerializeField] private ShopRow _row;
    [SerializeField] private HoldButton _button;

    private HeistGame _game;
    private HeistTuning _tuning;
    private int _shownCount;

    private void OnEnable()
    {
        _button.Pressed += OnButtonPressed;
    }

    private void OnDisable()
    {
        _button.Pressed -= OnButtonPressed;
    }

    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _tuning = prices.Tuning;
        _shownCount = -1;
        Refresh();
    }

    // 다치거나 싸우는 일개미는 수가 그대로여도 합칠 수 없어 매 프레임 확인한다.
    public void Refresh()
    {
        bool canMerge = !_game.IsFinished && _game.Capos.Count < _game.Capos.Limit && _game.Capos.MissingCount == 0;
        gameObject.SetActive(canMerge);

        if (!canMerge || _shownCount == _game.Capos.Count)
        {
            return;
        }

        _shownCount = _game.Capos.Count;

        _row.Show(new ShopRowContent
        {
            Name = "간부로 승진",
            Detail = $"일개미 {_tuning.CapoMergeCount}마리",
            Tip = AntGuide.DescribeCapo(_tuning),
            CountText = $"{_shownCount}/{_game.Capos.Limit}",
            IsAvailable = true
        });
    }

    private void OnButtonPressed() => _game.MergeCapo();
}
