using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 다음 구역을 차지할 두 길을 한 창에 견준다. 왼쪽은 상납금, 오른쪽은 총공격과 두 힘이다.
public class TurfOfferView : MonoBehaviour
{
    private const int CapoIndex = 3; // 개미 칸은 ColonyAntKind 순서이고 간부가 마지막이다
    private const float AbsentAlpha = 0.35f;
    private const float TailInset = 34f; // 꼬리가 창의 둥근 모서리까지 가지 않게 남기는 폭이다
    // 고를 수 없는 길은 판까지 어두워져 고를 수 있는 길만 눈에 띈다.
    private static readonly Color s_dimmed = new(0.42f, 0.34f, 0.36f);

    [SerializeField] private UiPalette _palette;
    [SerializeField] private RectTransform _tail; // 창의 자리는 그대로이고 꼬리만 주인을 가리킨다

    [Header("상납금")]
    [SerializeField] private Button _tributeButton;
    [SerializeField] private TMP_Text _tributeCaption;
    [SerializeField] private TMP_Text _priceLabel;
    [SerializeField] private TMP_Text _shortageLabel;

    [Header("총공격")]
    [SerializeField] private Button _attackButton;
    [SerializeField] private TMP_Text _attackCaption;
    [SerializeField] private TMP_Text _oddsLabel;
    [SerializeField] private RectTransform _crewBar;
    [SerializeField] private RectTransform _ownerBar;
    [SerializeField] private TMP_Text _crewLabel;
    [SerializeField] private TMP_Text _ownerLabel;
    [SerializeField] private CanvasGroup[] _antCells;
    [SerializeField] private TMP_Text[] _antLabels;

    private readonly int[] _antCounts = new int[CapoIndex + 1];

    public event Action TributePressed;
    public event Action AttackPressed;

    private void OnEnable()
    {
        _tributeButton.onClick.AddListener(OnTributeButtonClicked);
        _attackButton.onClick.AddListener(OnAttackButtonClicked);
    }

    private void OnDisable()
    {
        _tributeButton.onClick.RemoveListener(OnTributeButtonClicked);
        _attackButton.onClick.RemoveListener(OnAttackButtonClicked);
    }

    public bool Contains(Vector2 screenPoint)
    {
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screenPoint);
    }

    // 열려 있는 동안 매 프레임 불러 돈, 힘, 남은 회복을 고친다.
    public void Show(HeistGame game, Money cost, float ownerScreenX)
    {
        ShowTail(ownerScreenX);
        ShowTribute(game, cost);
        ShowStrength(game.War);
        ShowAnts(game);
        ShowAttack(game);
    }

    public void Hide() => gameObject.SetActive(false);

    private void OnTributeButtonClicked() => TributePressed?.Invoke();

    private void OnAttackButtonClicked() => AttackPressed?.Invoke();

    private void ShowTail(float ownerScreenX)
    {
        var rect = (RectTransform)transform;
        float reach = (rect.rect.width * 0.5f) - TailInset;
        float x = (ownerScreenX - rect.TransformPoint(rect.rect.center).x) / rect.lossyScale.x;
        _tail.anchoredPosition = new Vector2(Mathf.Clamp(x, -reach, reach), _tail.anchoredPosition.y);
    }

    private void ShowTribute(HeistGame game, Money cost)
    {
        bool canPay = game.CanPay(cost);
        ShowButton(_tributeButton, canPay);
        Color text = _palette.Find(canPay ? UiColor.SelectedText : UiColor.LightText);
        _tributeCaption.color = text;
        _priceLabel.color = text;
        _priceLabel.text = $"${cost.Amount:#,##0.##}";

        // 모자란 돈을 적게 적어 다 모인 줄 알게 하지 않는다.
        _shortageLabel.text = canPay ? string.Empty : $"${Math.Ceiling(cost.Amount - game.Balance.Amount):#,##0} 모자람";
    }

    private void ShowStrength(TurfWar war)
    {
        float longest = Mathf.Max(1f, war.CrewStrength, war.OwnerStrength);
        _crewBar.anchorMax = new Vector2(war.CrewStrength / longest, 1f);
        _ownerBar.anchorMax = new Vector2(war.OwnerStrength / longest, 1f);
        _crewLabel.text = $"{war.CrewStrength}";
        _ownerLabel.text = $"{war.OwnerStrength}";
    }

    // 힘에 세는 개미만 적는다. 없는 종류도 흐리게 남겨 무엇을 더 사면 되는지 보이게 한다.
    private void ShowAnts(HeistGame game)
    {
        Array.Clear(_antCounts, 0, _antCounts.Length);

        foreach (ColonyAnt ant in game.Ants)
        {
            if (AntCrew.CanFight(ant))
            {
                _antCounts[ant.IsCapo ? CapoIndex : (int)ant.Kind]++;
            }
        }

        for (int i = 0; i < _antCounts.Length; i++)
        {
            _antCells[i].alpha = _antCounts[i] > 0 ? 1f : AbsentAlpha;
            _antLabels[i].text = $"{_antCounts[i]}";
        }
    }

    private void ShowAttack(HeistGame game)
    {
        HeistFailure failure = game.CheckAttack();
        bool canAttack = failure == HeistFailure.None;
        ShowButton(_attackButton, canAttack);
        _attackCaption.color = _palette.Find(UiColor.LightText);
        _oddsLabel.text = failure switch
        {
            HeistFailure.None => DescribeOdds(game.War.Odds),
            HeistFailure.Recovering => $"회복 {Math.Ceiling(game.War.RecoveryRemainingSeconds)}초",
            HeistFailure.NotEnoughAnts => "개미 없음",
            _ => "장물 드는 중"
        };
        bool isWinning = canAttack && game.War.Odds == FightOdds.Winning;
        _oddsLabel.color = _palette.Find(isWinning ? UiColor.Affordable : UiColor.LightText);
    }

    private static string DescribeOdds(FightOdds odds)
    {
        return odds switch
        {
            FightOdds.Winning => "이긴다",
            FightOdds.Close => "해볼 만하다",
            _ => "아직 진다"
        };
    }

    private static void ShowButton(Button button, bool isUsable)
    {
        button.interactable = isUsable;
        button.image.color = isUsable ? Color.white : s_dimmed;
    }
}
