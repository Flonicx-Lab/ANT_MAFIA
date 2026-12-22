using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 다음 구역의 주인 곁에 두 가지 길을 나란히 보인다. 돈을 주고 넘겨받거나, 개미를 잃고 빼앗는다.
public class TurfOfferView : MonoBehaviour
{
    private const float EdgePixels = 22f; // 상점 가장자리의 그림자까지 비운다
    private const float NeighborGapPixels = 5f;
    // 고를 수 없는 길은 판까지 어두워져 고를 수 있는 길만 눈에 띈다.
    private static readonly Color s_dimmed = new(0.42f, 0.34f, 0.36f);

    [SerializeField] private Button _buyButton;
    [SerializeField] private TMP_Text _buyCaption;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private Button _seizeButton;
    [SerializeField] private TMP_Text _seizeLabel;
    [SerializeField] private UiPalette _palette;
    [SerializeField] private RectTransform _shop; // 이 왼쪽까지가 놀이판이다
    [SerializeField] private RectTransform _neighbor; // 구멍 곁의 단추다. 떠 있는 동안 덮지 않는다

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
        float right = _corners[0].x - halfWidth;
        float x = Mathf.Clamp(screenPoint.x, Mathf.Min(FindLeftEdge() + (size.x * 0.5f), right), right);
        float y = Mathf.Clamp(screenPoint.y, size.y + EdgePixels, Screen.height - EdgePixels);
        rect.position = new Vector2(x, y);
        bool isBlocking = KeptClear is Rect area
            && area.Overlaps(new Rect(x - (size.x * 0.5f), y - size.y, size.x, size.y));
        gameObject.SetActive(!isBlocking);

        _priceLabel.text = $"${stage.ExpandCost:#,##0.##}";
        _buyButton.image.color = canBuy ? Color.white : s_dimmed;
        _buyCaption.color = _palette.Find(canBuy ? UiColor.SelectedText : UiColor.LightText);
        _priceLabel.color = _palette.Find(canBuy ? UiColor.SelectedText : UiColor.Expensive);
        _seizeLabel.text = $"일개미 {stage.SeizeAntCount}마리를 잃는다";
        _seizeButton.image.color = canSeize ? Color.white : s_dimmed;
        _seizeLabel.color = _palette.Find(canSeize ? UiColor.Affordable : UiColor.Expensive);
    }

    public void Hide() => gameObject.SetActive(false);

    private float FindLeftEdge()
    {
        if (!_neighbor.gameObject.activeInHierarchy)
        {
            return EdgePixels;
        }

        _neighbor.GetWorldCorners(_corners);

        return _corners[2].x + NeighborGapPixels;
    }

    private void OnBuyButtonClicked() => BuyPressed?.Invoke();

    private void OnSeizeButtonClicked() => SeizePressed?.Invoke();
}
