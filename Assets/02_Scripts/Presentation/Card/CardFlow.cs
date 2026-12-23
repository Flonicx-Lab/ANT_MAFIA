using UnityEngine;

// 카드를 고를 때가 되면 게임을 멈추고 카드 화면을 띄워, 고른 것을 엔진에 넘긴다.
public class CardFlow : MonoBehaviour
{
    [SerializeField] private CardPanel _panel;
    [SerializeField] private CardSlotsView _slots;
    [SerializeField] private SkillEffectView _effects;

    private HeistGame _game;
    private int _shownRevision;
    private bool _isPaused;

    public bool IsChoosing => _game.Cards.Deck.IsChoosing;

    private void OnDisable() => Resume();

    private void OnDestroy()
    {
        _panel.Picked -= OnPanelPicked;
        _panel.Rerolled -= OnPanelRerolled;
    }

    public void Begin(HeistGame game)
    {
        _game = game;
        _shownRevision = -1;
        _panel.Picked += OnPanelPicked;
        _panel.Rerolled += OnPanelRerolled;
    }

    public void Follow()
    {
        _slots.Show(_game.Cards);

        if (!IsChoosing)
        {
            Resume();
            return;
        }

        CardDeck deck = _game.Cards.Deck;

        if (_shownRevision == deck.Revision)
        {
            return;
        }

        _shownRevision = deck.Revision;
        _isPaused = true;
        Time.timeScale = 0f;
        bool canReroll = !deck.IsRerollUsed && _game.Market.GetCount(ShopItem.BottomDeal) > 0;
        _panel.Show(deck, canReroll);
        SoundPlayer.Instance.Play(SoundCue.Card);
    }

    public void HideSlots() => _slots.gameObject.SetActive(false);

    private void Resume()
    {
        if (!_isPaused)
        {
            return;
        }

        _isPaused = false;
        Time.timeScale = 1f;
        _panel.Hide();
    }

    private void OnPanelPicked(CardKind kind)
    {
        if (!_game.Cards.Deck.Pick(kind))
        {
            return;
        }

        SoundPlayer.Instance.Play(SoundCue.CardPick);

        if (CardGuide.IsActive(kind))
        {
            _effects.Announce(CardGuide.FindName(kind));
        }
    }

    private void OnPanelRerolled() => _game.Cards.Deck.Reroll();
}
