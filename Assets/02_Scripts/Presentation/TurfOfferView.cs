using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 다음 구역의 주인 곁에 두 가지 길을 나란히 보인다. 돈을 주고 넘겨받거나, 개미를 잃고 빼앗는다.
public class TurfOfferView : MonoBehaviour
{
    private const float EdgePixels = 10f;

    [SerializeField] private Button _buyButton;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private Button _seizeButton;
    [SerializeField] private TMP_Text _seizeLabel;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private RectTransform _shop; // 이 왼쪽까지가 놀이판이다

    private readonly Vector3[] _corners = new Vector3[4];

    // 눌러야 하는 장물의 화면 자리다. 단추가 덮으면 잘못 사게 되므로 겹치는 동안 숨는다. 없으면 null이다.
    public Rect? KeptClear { private get; set; }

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

    // 상점이나 화면 끝에 걸리지 않게 당겨 놓는다. 자리는 묶음의 위 가운데다.
    public void Show(StageSpec stage, bool canBuy, bool canSeize, Vector2 screenPoint)
    {
        var rect = (RectTransform)transform;
        var size = Vector2.Scale(rect.rect.size, rect.lossyScale);
        _shop.GetWorldCorners(_corners);
        float halfWidth = (size.x * 0.5f) + EdgePixels;
        float x = Mathf.Clamp(screenPoint.x, halfWidth, _corners[0].x - halfWidth);
        float y = Mathf.Clamp(screenPoint.y, size.y + EdgePixels, Screen.height - EdgePixels);
        rect.position = new Vector2(x, y);
        bool isBlocking = KeptClear is Rect area
            && area.Overlaps(new Rect(x - (size.x * 0.5f), y - size.y, size.x, size.y));
        gameObject.SetActive(!isBlocking);

        _priceLabel.text = $"${stage.ExpandCost:#,##0.##}";
        _priceLabel.color = FindColor(canBuy);
        _seizeLabel.text = $"일개미 {stage.SeizeAntCount}마리를 잃는다";
        _seizeLabel.color = FindColor(canSeize);
    }

    public void Hide() => gameObject.SetActive(false);

    private Color FindColor(bool isPossible)
    {
        return _palette.Find(isPossible ? UiColor.Affordable : UiColor.Expensive);
    }

    private void OnBuyButtonClicked() => BuyPressed?.Invoke();

    private void OnSeizeButtonClicked() => SeizePressed?.Invoke();
}
