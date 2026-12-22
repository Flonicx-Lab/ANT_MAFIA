using System;
using UnityEngine;

// 금고에 모인 상납금과 이자를 동전 높이와 금액표로 보여 주고, 꺼낼 것이 있으면 금빛으로 빛낸다.
public class SafeView : MonoBehaviour
{
    private const float CoinSeconds = 0.05f; // 동전 하나가 놓이거나 빠지는 시간이다
    private const float GlowSeconds = 1.6f;
    private const float GlowMinAlpha = 0.35f;
    private const float GlowMaxAlpha = 0.8f;
    private const int RoundsToFill = 6; // 상납을 이만큼 꺼내지 않으면 가득 차 보인다

    [SerializeField] private SpriteRenderer[] _coins; // 아래부터 차오르는 순서다
    [SerializeField] private SpriteRenderer _glow;
    [SerializeField] private ClickArea _area;
    [SerializeField] private Transform _top; // 금액표와 풍선이 붙는 곳이다
    [SerializeField] private PriceTagView _amountTag;
    [SerializeField] private Camera _camera;

    private HeistGame _game;
    private int _shownCount;
    private float _coinWait;

    public event Action Pressed;

    public ClickArea Area => _area;
    public Transform Top => _top;

    private void OnEnable()
    {
        _area.Pressed += OnAreaPressed;
        _amountTag.Pressed += OnAmountTagPressed;
    }

    private void OnDisable()
    {
        _area.Pressed -= OnAreaPressed;
        _amountTag.Pressed -= OnAmountTagPressed;
    }

    public void Begin(HeistGame game)
    {
        _game = game;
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

    private void OnAmountTagPressed() => Pressed?.Invoke();

    private int CountCoins()
    {
        decimal round = _game.Safe.CalculateTribute(_game.StageIndex);

        if (round == 0m)
        {
            return 0;
        }

        return (int)Math.Min(_coins.Length, Math.Ceiling(_game.Safe.Amount.Amount / (round * RoundsToFill) * _coins.Length));
    }

    private void Show()
    {
        for (int i = 0; i < _coins.Length; i++)
        {
            _coins[i].enabled = i < _shownCount;
        }

        decimal amount = _game.Safe.Amount.Amount;
        bool hasMoney = amount > 0m && !_game.IsFinished;
        _glow.enabled = hasMoney;
        float pulse = (Mathf.Sin(Time.time * Mathf.PI * 2f / GlowSeconds) + 1f) * 0.5f;
        Color color = _glow.color;
        color.a = Mathf.Lerp(GlowMinAlpha, GlowMaxAlpha, pulse);
        _glow.color = color;

        if (hasMoney)
        {
            _amountTag.Show(amount, true, _camera.WorldToScreenPoint(_top.position));
        }
        else
        {
            _amountTag.Hide();
        }
    }
}
