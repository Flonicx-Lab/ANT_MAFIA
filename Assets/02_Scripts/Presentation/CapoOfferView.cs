using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 구멍 곁에서 일개미를 간부로 합치는 단추다. 간부 수만큼 모자를 채우고, 모자란 일개미 수를 알린다.
public class CapoOfferView : MonoBehaviour
{
    private const float BaseScreenHeight = 720f;
    private static readonly Vector2 s_gapPixels = new(188f, -26f); // 구멍의 아래 테두리 가운데부터 단추 가운데까지다
    private static readonly Color s_emptyHat = new(0.08f, 0.02f, 0.04f, 0.6f);

    [SerializeField] private Camera _camera;
    [SerializeField] private HoleView _hole;
    [SerializeField] private RectTransform _panel; // 스스로 다시 켜야 하므로 이 아래만 끄고 켠다
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private TMP_Text _stateLabel;
    [SerializeField] private Image[] _hats; // 간부 자리마다 하나다
    [SerializeField] private UiPalette _palette;
    [SerializeField] private HideoutTipView _tip;

    private HeistGame _game;
    private string _tipText;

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
        _titleLabel.text = $"일개미 {tuning.CapoMergeCount}마리를 합친다";
        _tipText = HideoutTipView.Compose(AntGuide.CapoName, AntGuide.DescribeCapo(tuning));
        Refresh();
    }

    // 처음에는 합칠 수 있을 때 나타나고, 간부가 생긴 뒤에는 다 찰 때까지 남는다.
    private void Refresh()
    {
        int count = _game.Capos.Count;
        int missing = _game.Capos.MissingCount;
        bool isShown = !_game.IsFinished && count < _game.Capos.Limit && (count > 0 || missing == 0);
        _panel.gameObject.SetActive(isShown);

        if (!isShown)
        {
            _tip.Show(null, Vector2.zero);
            return;
        }

        var rim = new Vector2(_hole.transform.position.x, _hole.Area.yMin);
        Vector2 point = _camera.WorldToScreenPoint(rim);
        _panel.position = point + (s_gapPixels * (_camera.pixelHeight / BaseScreenHeight));
        _stateLabel.text = missing > 0 ? $"{missing}마리 모자란다" : string.Empty;
        _stateLabel.color = _palette.Find(UiColor.LightText);
        _button.interactable = missing == 0;
        ShowHats(count, missing == 0);
        ShowTip();
    }

    // 모자란 수를 적는 동안에는 같은 자리의 모자를 비운다.
    private void ShowHats(int count, bool isShown)
    {
        for (int i = 0; i < _hats.Length; i++)
        {
            _hats[i].enabled = isShown && i < _game.Capos.Limit;
            _hats[i].color = i < count ? Color.white : s_emptyHat;
        }
    }

    private void ShowTip()
    {
        UnityEngine.InputSystem.Pointer pointer = UnityEngine.InputSystem.Pointer.current;
        bool isPointing = pointer != null
            && RectTransformUtility.RectangleContainsScreenPoint(_panel, pointer.position.ReadValue());
        Vector2 top = (Vector2)_panel.position + (Vector2.up * (_panel.rect.height * _panel.lossyScale.y * 0.5f));
        _tip.Show(isPointing ? _tipText : null, _camera.ScreenToWorldPoint(top));
    }

    private void OnButtonClicked() => _game.MergeCapo();
}
