using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 왼쪽 위의 막대, 카드 칸 여섯 개, 터져 있는 액티브 카드의 남은 시간을 보인다.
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
    [SerializeField] private Image[] _slotFrames;
    [SerializeField] private Image[] _slotArts;
    [SerializeField] private Outline[] _slotGlows;
    [SerializeField] private Sprite[] _frames; // 스킬, 짝, 진화 순서다
    [SerializeField] private Sprite[] _arts; // CardKind 순서다
    [SerializeField] private TMP_Text _activeLabel;

    public void Show(HeistCards cards)
    {
        float ratio = Mathf.Clamp01((float)cards.Deck.BarPieces / cards.Deck.NeededPieces);
        _barFill.anchorMax = new Vector2(ratio, 1f);
        ShowSlots(cards.Loadout);
        ShowActives(cards.Actives);
    }

    private void ShowSlots(CardLoadout loadout)
    {
        int used = 0;

        foreach (CardKind kind in loadout.Cards)
        {
            if ((int)kind < CardsPerGroup * 2 && used < _slotFrames.Length)
            {
                ShowSlot(used++, kind, loadout);
            }
        }

        for (int i = used; i < _slotFrames.Length; i++)
        {
            _slotFrames[i].color = new Color(0f, 0f, 0f, 0.35f);
            _slotFrames[i].sprite = null;
            _slotArts[i].enabled = false;
            _slotGlows[i].enabled = false;
        }
    }

    // 진화한 스킬은 제 칸에서 진화 카드로 바뀌어 보인다.
    private void ShowSlot(int index, CardKind kind, CardLoadout loadout)
    {
        CardKind evolution = kind + (CardsPerGroup * 2);
        bool isEvolved = (int)kind < CardsPerGroup && loadout.Has(evolution);
        CardKind shown = isEvolved ? evolution : kind;
        _slotFrames[index].color = Color.white;
        _slotFrames[index].sprite = _frames[(int)shown / CardsPerGroup];
        _slotArts[index].enabled = true;
        _slotArts[index].sprite = _arts[(int)shown];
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

    private void ShowActives(CardActives actives)
    {
        string text = string.Empty;

        for (CardKind kind = CardKind.AllOut; kind <= CardKind.Whistle; kind++)
        {
            double seconds = actives.GetRemainingSeconds(kind);

            if (seconds > 0d)
            {
                text += $"{CardGuide.FindName(kind)} {Mathf.CeilToInt((float)seconds)}초\n";
            }
        }

        // 남은 시간이 그대로면 글을 다시 만들지 않는다.
        if (_activeLabel.text != text)
        {
            _activeLabel.text = text;
        }
    }
}
