using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 다음 구역을 차지하는 두 단추를 할 수 있을 때만 띄운다. 돈으로 넓히거나, 개미를 잃고 빼앗는다.
public class TurfOfferView : MonoBehaviour
{
    [SerializeField] private Button _buyButton;
    [SerializeField] private OfferButtonView _buyOffer;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private Button _seizeButton;
    [SerializeField] private OfferButtonView _seizeOffer;
    [SerializeField] private TMP_Text _seizeLabel;

    private readonly Vector3[] _corners = new Vector3[4];
    private StageSpec _shownStage;

    // 훔칠 장물을 부르는 동안이다. 큰 단추를 새로 띄우지 않는다.
    public bool IsQuiet { get; set; }

    // 두 단추가 다 떠 있어 큰 단추를 더 띄울 수 없다.
    public bool IsFull => _buyOffer.isActiveAndEnabled && _seizeOffer.isActiveAndEnabled;

    public event Action BuyPressed;
    public event Action SeizePressed;

    private void OnEnable()
    {
        _buyButton.onClick.AddListener(OnBuyButtonClicked);
        _seizeButton.onClick.AddListener(OnSeizeButtonClicked);
    }

    private void OnDisable()
    {
        _buyButton.onClick.RemoveListener(OnBuyButtonClicked);
        _seizeButton.onClick.RemoveListener(OnSeizeButtonClicked);
    }

    public void Show(StageSpec stage, bool canBuy, bool canSeize)
    {
        _buyOffer.Follow(canBuy, IsQuiet);
        _seizeOffer.Follow(canSeize, IsQuiet);

        if (stage == _shownStage)
        {
            return;
        }

        _shownStage = stage;
        _priceLabel.text = new Money(stage.ExpandCost).ToCostText();
        _seizeLabel.text = $"일개미 {stage.SeizeAntCount}마리를 잃는다";
    }

    public void Hide()
    {
        _buyOffer.Hide();
        _seizeOffer.Hide();
    }

    // 구역 넓히기 단추가 놀이판에서 차지하는 자리다. 떠 있지 않으면 null이다.
    public Rect? FindBuyArea(Camera camera)
    {
        if (!_buyOffer.isActiveAndEnabled)
        {
            return null;
        }

        ((RectTransform)_buyOffer.transform).GetWorldCorners(_corners);
        Vector2 min = camera.ScreenToWorldPoint(_corners[0]);
        Vector2 max = camera.ScreenToWorldPoint(_corners[2]);

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private void OnBuyButtonClicked() => BuyPressed?.Invoke();

    private void OnSeizeButtonClicked() => SeizePressed?.Invoke();
}
