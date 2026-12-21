using System;
using System.Collections;
using TMPro;
using UnityEngine;

// 자동차와 지구에서 다음 구간에 받을 효과를 크게, 최근 10초 매출과 남은 근력을 작게 보여 주고, 구간을 넘은 순간을 크게 알린다.
public class SegmentView : MonoBehaviour
{
    private const int CarStageIndex = 3;
    private const int CarWheelCount = 4;
    private const int CentsPerUnit = 100;

    [SerializeField] private RunDirector _director;
    [SerializeField] private GameObject _panel; // 이 컴포넌트와 다른 오브젝트여야 숨긴 동안에도 이벤트를 받는다
    [SerializeField] private TMP_Text _nextEffectLabel;
    [SerializeField] private TMP_Text _remainingLabel;
    [SerializeField] private TMP_Text _recentRevenueLabel;
    [SerializeField] private TMP_Text _noticeLabel;
    [SerializeField] private float _noticeDuration = 1.5f;
    [SerializeField] private string[] _supportNames = { "각설탕", "도넛", "수박", "자동차" }; // 지구 지원 합류 순서

    private readonly RecentRevenue _recentRevenue = new();
    private Coroutine _noticeRoutine;
    private bool _isLastWheelLifted;

    private void OnEnable()
    {
        _director.BalanceChanged += Refresh;
        _director.StageChanged += Refresh;
        _director.SquadsChanged += Refresh;
        _director.CardOfferChanged += Refresh;
        _director.SegmentLifted += OnSegmentLifted;
    }

    private void Start()
    {
        _noticeLabel.gameObject.SetActive(false);
        Refresh();
    }

    // 납품이 없어도 10초가 지난 매출은 빠져야 하므로 매 프레임 확인한다.
    private void Update()
    {
        if (_recentRevenue.Advance((decimal)Time.deltaTime))
        {
            RefreshRecentRevenue();
        }
    }

    private void OnDisable()
    {
        _director.BalanceChanged -= Refresh;
        _director.StageChanged -= Refresh;
        _director.SquadsChanged -= Refresh;
        _director.CardOfferChanged -= Refresh;
        _director.SegmentLifted -= OnSegmentLifted;
    }

    // 카드를 고르고 줌이 끝나 진입 근력을 잰 뒤에만 보인다.
    private void Refresh()
    {
        RecordRevenue();

        bool isShown = _director.IsRunning && SegmentReward.CountSegments(_director.StageIndex) > 0
            && _director.Segments.IsStarted;
        _panel.SetActive(isShown);

        if (!isShown)
        {
            _isLastWheelLifted = false;
            return;
        }

        _nextEffectLabel.text = CreateNextEffectText();
        decimal remaining = Math.Max(0m, _director.RequiredStrength - _director.TotalStrength);
        _remainingLabel.text = $"남은 근력 {decimal.Ceiling(remaining * CentsPerUnit) / CentsPerUnit:0.##}";
        NotifyLastWheel();
    }

    // 집결부터 다음 단계로 넘어갈 때까지 들어온 돈은 납품 매출이 아니라 정산과 본체 판매액이다.
    private void RecordRevenue()
    {
        if (!_director.IsRunning)
        {
            return;
        }

        if (_director.IsRallied)
        {
            _recentRevenue.Restart(_director.Revenue);
        }
        else
        {
            _recentRevenue.Record(_director.Revenue);
        }

        RefreshRecentRevenue();
    }

    private void RefreshRecentRevenue()
    {
        decimal shown = decimal.Floor(_recentRevenue.Amount * CentsPerUnit) / CentsPerUnit;
        _recentRevenueLabel.text = $"최근 {RecentRevenue.WindowSeconds}초 매출 ${shown:0.##}";
    }

    private string CreateNextEffectText()
    {
        SegmentReward segments = _director.Segments;
        int nextNumber = segments.LiftedCount + 1;
        bool isCar = _director.StageIndex == CarStageIndex;

        if (nextNumber > SegmentReward.CountSegments(_director.StageIndex))
        {
            string wheel = HasLiftedLastWheel() ? "들린 바퀴" : "다음 바퀴";
            return isCar ? $"{wheel} {CarWheelCount}/{CarWheelCount}: 전원 집결" : "모든 지원 합류: 전원 집결";
        }

        string effect = CreateEffectText(segments.CalculateNextEffect());

        return isCar
            ? $"다음 바퀴 {nextNumber}/{CarWheelCount}: {effect}"
            : $"다음 지원 {_supportNames[nextNumber - 1]}: {effect}";
    }

    // 자동차의 마지막 바퀴는 효과 없이 목표 근력을 채우면 들린다. 집결한 뒤에도 들린 채로 남는다.
    private bool HasLiftedLastWheel()
    {
        return _director.StageIndex == CarStageIndex
            && _director.Segments.LiftedCount == SegmentReward.CountSegments(CarStageIndex)
            && _director.TotalStrength >= _director.RequiredStrength;
    }

    private void NotifyLastWheel()
    {
        if (_isLastWheelLifted || !HasLiftedLastWheel())
        {
            return;
        }

        _isLastWheelLifted = true;
        ShowNotice($"바퀴 {CarWheelCount}/{CarWheelCount} 들림! 전원 집결");
    }

    private void OnSegmentLifted()
    {
        SegmentReward segments = _director.Segments;
        string effect = CreateEffectText(segments.LastEffect);
        ShowNotice(_director.StageIndex == CarStageIndex
            ? $"바퀴 {segments.LiftedCount}/{CarWheelCount} 들림! {effect}"
            : $"{_supportNames[segments.LiftedCount - 1]} 지원 합류! {effect}");
    }

    private void ShowNotice(string text)
    {
        _noticeLabel.text = text;

        if (_noticeRoutine != null)
        {
            StopCoroutine(_noticeRoutine);
        }

        _noticeRoutine = StartCoroutine(ShowNoticeRoutine());
    }

    private IEnumerator ShowNoticeRoutine()
    {
        _noticeLabel.gameObject.SetActive(true);
        yield return new WaitForSeconds(_noticeDuration);
        _noticeLabel.gameObject.SetActive(false);
        _noticeRoutine = null;
    }

    private static string CreateEffectText(SegmentEffect effect)
    {
        return effect == SegmentEffect.Profit ? "조각 판매 +5%" : "근력 +2";
    }
}
