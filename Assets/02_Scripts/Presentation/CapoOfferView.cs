using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 일개미를 간부로 합치는 단추를 합칠 수 있을 때만 띄우고, 가리키면 간부를 설명한다.
public class CapoOfferView : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private Button _button;
    [SerializeField] private OfferButtonView _offer; // 스스로 다시 켜야 하므로 이 아래만 끄고 켠다
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private TurfOfferView _turfOffer;
    [SerializeField] private HideoutTipView _tip;

    private HeistGame _game;
    private string _tipText;

    // 구역 단추 둘이 다 떠 있으면 셋째 큰 단추가 되지 않게 물러난다.
    private bool CanMerge => !_game.IsFinished
        && _game.Capos.Count < _game.Capos.Limit
        && _game.Capos.MissingCount == 0
        && !_turfOffer.IsFull;

    private void OnEnable()
    {
        _button.onClick.AddListener(OnButtonClicked);
    }

    private void LateUpdate()
    {
        Refresh();
    }

    private void OnDisable()
    {
        _button.onClick.RemoveListener(OnButtonClicked);
        _tip.Show(null, Vector2.zero);
    }

    public void Begin(HeistGame game, HeistTuning tuning)
    {
        _game = game;
        _titleLabel.text = $"일개미 {tuning.CapoMergeCount}마리 합치기";
        _tipText = HideoutTipView.Compose(AntGuide.CapoName, AntGuide.DescribeCapo(tuning));
        _offer.Hide();
        Refresh();
    }

    private void Refresh()
    {
        _offer.Follow(CanMerge, _turfOffer.IsQuiet);
        ShowTip();
    }

    private void ShowTip()
    {
        var area = (RectTransform)_offer.transform;
        Pointer pointer = Pointer.current;
        bool isPointing = _offer.isActiveAndEnabled && pointer != null
            && RectTransformUtility.RectangleContainsScreenPoint(area, pointer.position.ReadValue());
        Vector2 top = (Vector2)area.position + (Vector2.up * (area.rect.height * area.lossyScale.y * 0.5f));
        _tip.Show(isPointing ? _tipText : null, _camera.ScreenToWorldPoint(top));
    }

    private void OnButtonClicked() => _game.MergeCapo();
}
