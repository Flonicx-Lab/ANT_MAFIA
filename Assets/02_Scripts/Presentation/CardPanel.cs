using System.Collections.Generic;
using UnityEngine;

// 카드 화면이다. 받은 카드를 가운데에 보이고 고른 것을 한 번만 알린다.
public class CardPanel : MonoBehaviour
{
    private const float LockSeconds = 0.5f; // 장물을 쏟던 클릭에 골라지지 않게 한다
    private const int CardsPerGroup = 6;

    [SerializeField] private CardChoiceView[] _choices;
    [SerializeField] private Sprite[] _frames; // 스킬, 짝, 진화 순서다
    [SerializeField] private Sprite[] _arts; // CardKind 순서다

    private readonly List<CardKind> _offers = new();
    private float _shownSeconds;

    public event System.Action<CardKind> Picked;

    private void Awake()
    {
        for (int i = 0; i < _choices.Length; i++)
        {
            int index = i;
            _choices[i].Button.onClick.AddListener(() => Pick(index));
        }
    }

    private void Update()
    {
        // 게임이 멈춘 동안에도 잠금은 풀려야 한다.
        _shownSeconds += Time.unscaledDeltaTime;
    }

    public void Show(IReadOnlyList<CardKind> offers)
    {
        _offers.Clear();
        _offers.AddRange(offers);
        _shownSeconds = 0f;
        gameObject.SetActive(true);

        for (int i = 0; i < _choices.Length; i++)
        {
            if (i >= _offers.Count)
            {
                _choices[i].gameObject.SetActive(false);
                continue;
            }

            CardKind kind = _offers[i];
            _choices[i].Show(kind, _frames[(int)kind / CardsPerGroup], _arts[(int)kind]);
        }
    }

    private void Pick(int index)
    {
        if (_shownSeconds < LockSeconds || !gameObject.activeSelf)
        {
            return;
        }

        gameObject.SetActive(false);
        Picked?.Invoke(_offers[index]);
    }
}
