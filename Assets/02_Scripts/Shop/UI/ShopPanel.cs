using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 보유 돈과 켜진 묶음의 줄을 엔진의 지금 상태에 맞춰 보여 준다.
public class ShopPanel : MonoBehaviour
{
    private const float SwellSeconds = 0.18f;
    private const float SwellRatio = 0.12f;

    [SerializeField] private TMP_Text _balanceLabel;
    [SerializeField] private TMP_Text _debtLabel;

    [Header("묶음. 단추, 글, 줄 모음의 순서가 같다")]
    [SerializeField] private Button _lootTab;
    [SerializeField] private Button _crewTab;
    [SerializeField] private Button _marketTab;
    [SerializeField] private TMP_Text[] _tabLabels;
    [SerializeField] private RectTransform[] _groups;
    [SerializeField] private ScrollRect _scroll;

    [Header("묶음 단추 모습")]
    [SerializeField] private Sprite _selectedSurface;
    [SerializeField] private Sprite _unselectedSurface;
    [SerializeField] private UiPalette _palette;

    [Header("줄")]
    [SerializeField] private LootShopRow[] _lootRows;
    [SerializeField] private CrewShopRow[] _crewRows;
    [SerializeField] private CapoShopRow _capoRow;
    [SerializeField] private ShopRowStack _crewStack;
    [SerializeField] private MarketShopRow[] _marketRows;

    private HeistManager _heist;
    private decimal _shownBalance;
    private decimal _shownDebt;
    private int _shownFreeCells;
    private int _shownStageIndex;
    private int _shownAntCount;
    private bool _isShownFinished;
    private float _swellSeconds;

    private bool IsOutdated => _shownBalance != _heist.Money.Balance.Amount
        || _shownDebt != _heist.Money.Debt.Amount
        || _shownFreeCells != _heist.Loot.FreeCells
        || _shownStageIndex != _heist.Zone.StageIndex
        || _shownAntCount != _heist.Ant.Ants.Count
        || _isShownFinished != _heist.IsFinished;

    private void OnEnable()
    {
        _lootTab.onClick.AddListener(OnLootTabClicked);
        _crewTab.onClick.AddListener(OnCrewTabClicked);
        _marketTab.onClick.AddListener(OnMarketTabClicked);
    }

    // 사기, 놓기, 열기는 모두 돈이나 빈칸을 바꾼다. 줄이 처리한 같은 프레임에 보이도록 늦게 확인한다.
    private void LateUpdate()
    {
        // 들어온 돈만큼 숫자가 살짝 커졌다 돌아온다.
        _swellSeconds = _heist.Money.Balance.Amount > _shownBalance
            ? SwellSeconds
            : Mathf.Max(0f, _swellSeconds - Time.deltaTime);
        float swell = Mathf.Sin(_swellSeconds / SwellSeconds * Mathf.PI * 0.5f);
        _balanceLabel.transform.localScale = Vector3.one * (1f + (SwellRatio * swell));

        _capoRow.Refresh();

        if (IsOutdated)
        {
            Refresh();
        }
    }

    private void OnDisable()
    {
        _lootTab.onClick.RemoveListener(OnLootTabClicked);
        _crewTab.onClick.RemoveListener(OnCrewTabClicked);
        _marketTab.onClick.RemoveListener(OnMarketTabClicked);
    }

    public void Begin(HeistManager heist, HeistPriceTable prices)
    {
        _heist = heist;
        Array.ForEach(_lootRows, row => row.Begin(heist, prices));
        Array.ForEach(_crewRows, row => row.Begin(heist, prices));
        _capoRow.Begin(heist, prices);
        Array.ForEach(_marketRows, row => row.Begin(heist, prices));
        Array.ForEach(_groups, group => group.anchoredPosition = Vector2.zero);
        SelectTab(_lootTab);
    }

    private void OnLootTabClicked()
    {
        SoundPlayer.Instance.PlayClick();
        SelectTab(_lootTab);
    }

    private void OnCrewTabClicked()
    {
        SoundPlayer.Instance.PlayClick();
        SelectTab(_crewTab);
    }

    private void OnMarketTabClicked()
    {
        SoundPlayer.Instance.PlayClick();
        SelectTab(_marketTab);
    }

    private void SelectTab(Button selectedTab)
    {
        Button[] tabs = { _lootTab, _crewTab, _marketTab };
        Array.ForEach(_crewRows, row => row.Retire());

        for (int i = 0; i < tabs.Length; i++)
        {
            bool isSelected = tabs[i] == selectedTab;
            tabs[i].image.sprite = isSelected ? _selectedSurface : _unselectedSurface;
            _tabLabels[i].color = _palette.Find(isSelected ? UiColor.Affordable : UiColor.DimText);
            _groups[i].gameObject.SetActive(isSelected);

            // 묶음마다 제 자리를 지니고 있어 돌아오면 보던 곳이 나온다.
            if (isSelected)
            {
                _scroll.StopMovement();
                _scroll.content = _groups[i];
            }
        }

        Refresh();
    }

    private void Refresh()
    {
        if (_shownStageIndex != _heist.Zone.StageIndex)
        {
            Array.ForEach(_crewRows, row => row.Retire());
        }

        _shownBalance = _heist.Money.Balance.Amount;
        _shownDebt = _heist.Money.Debt.Amount;
        _shownFreeCells = _heist.Loot.FreeCells;
        _shownStageIndex = _heist.Zone.StageIndex;
        _shownAntCount = _heist.Ant.Ants.Count;
        _isShownFinished = _heist.IsFinished;

        _balanceLabel.text = _heist.Money.Balance.ToOwnedText();
        _debtLabel.enabled = _shownDebt > 0m;
        _debtLabel.text = $"외상 {_heist.Money.Debt.ToCostText()}";
        Array.ForEach(_lootRows, row => row.Refresh());
        Array.ForEach(_crewRows, row => row.Refresh());
        _crewStack.Arrange();
        Array.ForEach(_marketRows, row => row.Refresh());
    }
}
