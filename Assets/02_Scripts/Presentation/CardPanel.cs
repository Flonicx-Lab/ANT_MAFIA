using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 카드 화면이다. 받은 카드를 가운데에 보이고 고른 것을 한 번만 알린다.
public class CardPanel : MonoBehaviour
{
    private const float LockSeconds = 0.5f; // 장물을 쏟던 클릭에 골라지지 않게 한다
    private const int CardsPerGroup = 6;
    private static readonly Color s_activeTint = new(1f, 0.82f, 0.74f); // 액티브는 갈색 앞면을 붉게 물들인다

    [SerializeField] private CardChoiceView[] _choices;
    [SerializeField] private Sprite[] _frames; // 스킬, 짝, 진화 순서다
    [SerializeField] private Sprite[] _arts; // CardKind 순서다. 그림이 없는 액티브는 뒤에서 비운다
    [SerializeField] private Button _rerollButton;

    private readonly List<CardKind> _offers = new();
    private float _shownSeconds;

    public event System.Action<CardKind> Picked;
    public event System.Action Rerolled;

    private void Awake()
    {
        for (int i = 0; i < _choices.Length; i++)
        {
            int index = i;
            _choices[i].Button.onClick.AddListener(() => Pick(index));
        }

        _rerollButton.onClick.AddListener(Reroll);
    }

    private void Update()
    {
        // 게임이 멈춘 동안에도 잠금은 풀려야 한다.
        _shownSeconds += Time.unscaledDeltaTime;
    }

    public void Show(IReadOnlyList<CardKind> offers, bool canReroll)
    {
        _rerollButton.gameObject.SetActive(canReroll);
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

            ShowChoice(_choices[i], _offers[i]);
        }
    }

    public void Hide() => gameObject.SetActive(false);

    private void ShowChoice(CardChoiceView choice, CardKind kind)
    {
        bool isActive = kind >= CardKind.AllOut;
        Sprite frame = _frames[isActive ? 1 : (int)kind / CardsPerGroup];
        Sprite art = (int)kind < _arts.Length ? _arts[(int)kind] : null;
        choice.Show(kind, frame, art, isActive ? s_activeTint : Color.white);
    }

    private void Reroll()
    {
        if (_shownSeconds >= LockSeconds)
        {
            Rerolled?.Invoke();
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
