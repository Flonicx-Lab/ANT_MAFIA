using TMPro;
using UnityEngine;

// 확정된 잔액 증가를 거래소 위 납품 금액과 본체 위 판매 금액 글자로 보여 준다.
public class MoneyPopupView : MonoBehaviour
{
    private const int CentsPerUnit = 100;
    private const float CollectSeconds = 0.25f; // 이 안에 들어온 납품은 한 줄로 더한다
    private const float SaleHoldSeconds = 0.15f; // 판매 정적과 같은 길이
    private const float FadeSeconds = 0.35f;
    private const float RiseDistance = 0.5f;

    [SerializeField] private RunDirector _director;
    [SerializeField] private Camera _camera;
    [SerializeField] private TMP_Text _deliveryLabel;
    [SerializeField] private TMP_Text _saleLabel; // 본체 판정 반지름 바깥 위쪽에 둔다
    [SerializeField] private Transform _body;

    private Vector3 _deliveryOrigin;
    private Vector3 _saleOrigin;
    private float _baseCameraSize;
    private decimal? _knownBalance; // 판이 시작되기 전에는 비어 있다
    private decimal _deliveryAmount;
    private float _deliveryElapsed;
    private float _saleElapsed;

    private void Awake()
    {
        _deliveryOrigin = _deliveryLabel.transform.position;
        _saleOrigin = _saleLabel.transform.position;
        _baseCameraSize = _camera.orthographicSize;
        HideAll();
    }

    private void OnEnable()
    {
        _knownBalance = _director.IsRunning ? _director.Balance.Amount : null;
        _director.BalanceChanged += OnBalanceChanged;
        _director.RunBegan += OnRunBegan;
        _director.StageChanged += HideDelivery;
    }

    private void Update()
    {
        if (_deliveryLabel.gameObject.activeSelf)
        {
            _deliveryElapsed += Time.unscaledDeltaTime;
            RefreshLabel(_deliveryLabel, _deliveryOrigin, _deliveryElapsed - CollectSeconds);
        }

        if (_saleLabel.gameObject.activeSelf)
        {
            _saleElapsed += Time.unscaledDeltaTime;
            RefreshLabel(_saleLabel, CalculateSaleOrigin(), _saleElapsed - SaleHoldSeconds);
        }
    }

    private void OnDisable()
    {
        _director.BalanceChanged -= OnBalanceChanged;
        _director.RunBegan -= OnRunBegan;
        _director.StageChanged -= HideDelivery;
        HideAll();
    }

    // 판을 시작하거나 복원한 잔액은 번 돈이 아니므로 기준만 다시 잡는다.
    private void OnRunBegan()
    {
        HideAll();
        _knownBalance = _director.Balance.Amount;
    }

    // 돈은 정산과 본체 판매로만 오르고, 판매 지급은 게임이 멈춘 채 알려진다.
    private void OnBalanceChanged()
    {
        if (_knownBalance == null)
        {
            return;
        }

        decimal gain = _director.Balance.Amount - _knownBalance.Value;
        _knownBalance = _director.Balance.Amount;

        if (gain <= 0)
        {
            return;
        }

        if (_director.IsFrozen)
        {
            ShowSale(gain);
            return;
        }

        AddDelivery(gain);
    }

    // 사라지기 시작한 글자에는 더하지 않고 새 합산을 시작한다.
    private void AddDelivery(decimal gain)
    {
        bool isCollecting = _deliveryLabel.gameObject.activeSelf && _deliveryElapsed < CollectSeconds;

        if (!isCollecting)
        {
            _deliveryAmount = 0;
            _deliveryElapsed = 0f;
            _deliveryLabel.gameObject.SetActive(true);
            RefreshLabel(_deliveryLabel, _deliveryOrigin, -CollectSeconds);
        }

        _deliveryAmount += gain;
        SetAmount(_deliveryLabel, _deliveryAmount);
    }

    private void ShowSale(decimal amount)
    {
        _saleElapsed = 0f;
        _saleLabel.gameObject.SetActive(true);
        SetAmount(_saleLabel, amount);
        RefreshLabel(_saleLabel, CalculateSaleOrigin(), -SaleHoldSeconds);
    }

    // 본체는 줌아웃만큼 커지므로 본체에서 떨어진 거리도 같이 키워야 글자가 그림에 묻히지 않는다.
    private Vector3 CalculateSaleOrigin() => _body.position + ((_saleOrigin - _body.position) * _body.localScale.x);

    // 잔액 표시와 같은 서식이며 반올림하지 않고 버린다.
    private void SetAmount(TMP_Text label, decimal amount)
    {
        decimal shown = decimal.Floor(amount * CentsPerUnit) / CentsPerUnit;
        label.text = $"+${shown:0.##}";
    }

    // 줌아웃한 단계에서도 화면상 글자 크기와 오르는 거리가 같도록 카메라 크기에 맞춰 키운다.
    private void RefreshLabel(TMP_Text label, Vector3 origin, float fadeElapsed)
    {
        float ratio = Mathf.Clamp01(fadeElapsed / FadeSeconds);
        float zoom = _camera.orthographicSize / _baseCameraSize;
        label.transform.localScale = new Vector3(zoom, zoom, 1f);
        label.transform.position = origin + (Vector3.up * (RiseDistance * zoom * ratio));
        label.alpha = 1f - ratio;

        if (ratio >= 1f)
        {
            label.gameObject.SetActive(false);
        }
    }

    private void HideDelivery() => _deliveryLabel.gameObject.SetActive(false);

    private void HideAll()
    {
        HideDelivery();
        _saleLabel.gameObject.SetActive(false);
    }
}
