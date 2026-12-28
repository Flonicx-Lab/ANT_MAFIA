using System;
using UnityEngine;

// 금고에 모인 상납금과 이자를 동전 높이로 보여 준다. 꺼낼 것이 있을 때만 문이 열리고 금빛이 난다.
public class SafeView : MonoBehaviour
{
    private const float CoinSeconds = 0.05f; // 동전 하나가 놓이거나 빠지는 시간이다
    private const float GlowSeconds = 1.6f;
    private const float GlowMinAlpha = 0.35f;
    private const float GlowMaxAlpha = 0.8f;
    private const int RoundsToFill = 6; // 상납을 이만큼 꺼내지 않으면 가득 차 보인다

    [SerializeField] private SpriteRenderer _art;
    [SerializeField] private Sprite _openArt;
    [SerializeField] private Sprite _closedArt;
    [SerializeField] private SpriteRenderer[] _coins; // 아래부터 차오르는 순서다
    [SerializeField] private SpriteRenderer _glow;
    [SerializeField] private ClickArea _area;
    [SerializeField] private Transform _top; // 받은 값과 풍선이 뜨는 곳이다

    private HeistManager _heist;
    private int _shownCount;
    private float _coinWait;

    public event Action Pressed;

    public ClickArea Area => _area;
    public Transform Top => _top;

    private void OnEnable()
    {
        _area.Pressed += OnAreaPressed;
    }

    private void OnDisable()
    {
        _area.Pressed -= OnAreaPressed;
    }

    public void Begin(HeistManager heist)
    {
        _heist = heist;
        _shownCount = CountCoins();
        Show();
    }

    public void Follow(float deltaSeconds)
    {
        _coinWait -= deltaSeconds;
        int goal = CountCoins();

        if (_shownCount != goal && _coinWait <= 0f)
        {
            _shownCount += goal > _shownCount ? 1 : -1;
            _coinWait = CoinSeconds;
        }

        Show();
    }

    private void OnAreaPressed() => Pressed?.Invoke();

    private int CountCoins()
    {
        decimal round = _heist.Money.Safe.CalculateTribute(_heist.Zone.StageIndex);

        if (round == 0m)
        {
            return 0;
        }

        decimal ratio = _heist.Money.Safe.Amount.Amount / (round * RoundsToFill);

        return (int)Math.Min(_coins.Length, Math.Ceiling(ratio * _coins.Length));
    }

    private void Show()
    {
        bool hasMoney = _heist.Money.Safe.Amount.Amount > 0m && !_heist.IsFinished;
        bool isOpen = hasMoney || _shownCount > 0; // 마지막 동전이 빠진 뒤에 문을 닫는다
        _art.sprite = isOpen ? _openArt : _closedArt;

        for (int i = 0; i < _coins.Length; i++)
        {
            _coins[i].enabled = i < _shownCount;
        }

        _glow.enabled = hasMoney;
        float pulse = (Mathf.Sin(Time.time * Mathf.PI * 2f / GlowSeconds) + 1f) * 0.5f;
        Color color = _glow.color;
        color.a = Mathf.Lerp(GlowMinAlpha, GlowMaxAlpha, pulse);
        _glow.color = color;
    }
}
