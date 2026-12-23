using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 지하 바닥에 카드 더미와 장수, 다음 카드 막대, 터져 있는 카드의 남은 시간을 보인다. 더미를 가리키면 가진 카드가 펼쳐진다.
public class CardSlotsView : MonoBehaviour
{
    private const int CardsPerGroup = 6;

    // SynergyKind 순서다. 그 시너지의 스킬과 개미 진화의 색이다.
    private static readonly (CardKind Skill, Color Glow)[] s_synergies =
    {
        (CardKind.Charge, new Color(1f, 0.96f, 0.7f)), (CardKind.Slingshot, new Color(1f, 0.45f, 0.65f)),
        (CardKind.Domino, new Color(0.45f, 0.9f, 0.4f)), (CardKind.Raid, new Color(0.45f, 0.75f, 1f))
    };

    [SerializeField] private RectTransform _barFill;
    [SerializeField] private RectTransform _deck;
    [SerializeField] private TMP_Text _countLabel;
    [SerializeField] private RectTransform _fan; // 더미 바로 위에 붙어, 마우스가 옮겨 가는 동안 닫히지 않는다
    [SerializeField] private CardMarkView[] _slots;
    [SerializeField] private Outline[] _slotGlows;
    [SerializeField] private CardMarkView[] _actives;
    [SerializeField] private TMP_Text[] _activeLabels;
    [SerializeField] private TipBubbleView _tip;
    [SerializeField] private UiPalette _palette;

    private readonly List<CardKind> _shownCards = new();
    private readonly List<CardKind> _slotKinds = new(); // 칸에 지금 보이는 카드다
    private int _shownSynergyCount;
    private CardKind? _describedKind;
    private string _tipText;

    private void Awake()
    {
        _fan.gameObject.SetActive(false);
        System.Array.ForEach(_slots, slot => slot.Hide());
        System.Array.ForEach(_actives, active => active.Hide());
    }

    private void OnDisable()
    {
        _tip.Hide();
    }

    public void Show(HeistCards cards)
    {
        float ratio = Mathf.Clamp01((float)cards.Deck.BarPieces / cards.Deck.NeededPieces);
        _barFill.anchorMax = new Vector2(ratio, 1f);
        ShowSlots(cards.Loadout);
        ShowActives(cards.Actives);
        ShowFan();
        ShowTip();
    }

    // 카드는 늘기만 하므로 장수가 그대로면 다시 그리지 않는다.
    private void ShowSlots(CardLoadout loadout)
    {
        if (_shownCards.Count == loadout.Cards.Count && _shownSynergyCount == loadout.Synergies.Count)
        {
            return;
        }

        _shownCards.Clear();
        _shownCards.AddRange(loadout.Cards);
        _shownSynergyCount = loadout.Synergies.Count;
        _slotKinds.Clear();

        foreach (CardKind kind in _shownCards)
        {
            if ((int)kind < CardsPerGroup * 2 && _slotKinds.Count < _slots.Length)
            {
                ShowSlot(_slotKinds.Count, kind, loadout);
            }
        }

        _countLabel.SetText("{0}장", _slotKinds.Count);
    }

    // 진화한 스킬은 제 칸에서 진화 카드로 바뀌어 보인다.
    private void ShowSlot(int index, CardKind kind, CardLoadout loadout)
    {
        CardKind evolution = kind + (CardsPerGroup * 2);
        bool isEvolved = (int)kind < CardsPerGroup && loadout.Has(evolution);
        _slotKinds.Add(isEvolved ? evolution : kind);
        _slots[index].Show(_slotKinds[index]);
        _slotGlows[index].enabled = false;

        for (int i = 0; i < s_synergies.Length; i++)
        {
            if (s_synergies[i].Skill == kind && loadout.Has((SynergyKind)i))
            {
                _slotGlows[index].enabled = true;
                _slotGlows[index].effectColor = s_synergies[i].Glow;
            }
        }
    }

    private void ShowFan()
    {
        bool isOpen = _slotKinds.Count > 0
            && (IsPointed(_deck) || (_fan.gameObject.activeSelf && IsPointed(_fan)));
        _fan.gameObject.SetActive(isOpen);
    }

    private void ShowTip()
    {
        int index = FindPointedSlot();

        if (index < 0)
        {
            _tip.Hide();
            return;
        }

        CardKind kind = _slotKinds[index];

        if (_describedKind != kind)
        {
            _describedKind = kind;
            string effect = CardGuide.Describe(kind, _palette.Find(UiColor.CardNumber));
            _tipText = TipBubbleView.Compose(CardGuide.FindName(kind), effect);
        }

        _tip.Show(_tipText, _slots[index], TipBubbleView.FindArea((RectTransform)_slots[index].transform));
    }

    // 마우스가 펼친 카드 위에 없으면 -1이다.
    private int FindPointedSlot()
    {
        if (!_fan.gameObject.activeSelf)
        {
            return -1;
        }

        for (int i = 0; i < _slotKinds.Count; i++)
        {
            if (IsPointed((RectTransform)_slots[i].transform))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsPointed(RectTransform area)
    {
        Pointer pointer = Pointer.current;

        return pointer != null
            && RectTransformUtility.RectangleContainsScreenPoint(area, pointer.position.ReadValue());
    }

    // 먼저 터진 것과 상관없이 CardKind 순서로 왼쪽부터 채운다.
    private void ShowActives(CardActives actives)
    {
        int used = 0;

        for (CardKind kind = CardKind.AllOut; kind <= CardKind.Whistle; kind++)
        {
            double seconds = actives.GetRemainingSeconds(kind);

            if (seconds > 0d)
            {
                _actives[used].Show(kind);
                _activeLabels[used].SetText("{0}초", Mathf.CeilToInt((float)seconds));
                used++;
            }
        }

        for (int i = used; i < _actives.Length; i++)
        {
            _actives[i].Hide();
        }
    }
}
