using System;
using System.Collections;
using TMPro;
using UnityEngine;

// 자동차와 지구에서 다음 구간에 받을 효과를 크게, 남은 근력을 작게 보여 주고, 구간을 넘은 순간을 크게 알린다.
public class SegmentView : MonoBehaviour
{
    private const int CarStageIndex = 3;
    private const int CarWheelCount = 4;
    private const int CentsPerUnit = 100;

    [SerializeField] private RunDirector _director;
    [SerializeField] private GameObject _panel; // 이 컴포넌트와 다른 오브젝트여야 숨긴 동안에도 이벤트를 받는다
    [SerializeField] private TMP_Text _nextEffectLabel;
    [SerializeField] private TMP_Text _remainingLabel;
    [SerializeField] private TMP_Text _noticeLabel;
    [SerializeField] private TMP_Text _hintLabel; // 구간 알림이 떠 있는 동안 숨길 첫 클릭 안내
    [SerializeField] private float _noticeDuration = 1.5f;
    [SerializeField] private string[] _supportNames = { "각설탕", "도넛", "수박", "자동차" }; // 지구 지원 합류 순서

    private Coroutine _noticeRoutine;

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
        bool isShown = _director.IsRunning && SegmentReward.CountSegments(_director.StageIndex) > 0
            && _director.Segments.IsStarted;
        _panel.SetActive(isShown);

        if (!isShown)
        {
            return;
        }

        _nextEffectLabel.text = CreateNextEffectText();
        decimal remaining = Math.Max(0m, _director.RequiredStrength - _director.TotalStrength);
        _remainingLabel.text = $"남은 근력 {decimal.Ceiling(remaining * CentsPerUnit) / CentsPerUnit:0.##}";
    }

    private string CreateNextEffectText()
    {
        SegmentReward segments = _director.Segments;
        int nextNumber = segments.LiftedCount + 1;
        bool isCar = _director.StageIndex == CarStageIndex;

        // 자동차의 마지막 바퀴는 효과 없이 목표 근력을 채우면 들리고 집결을 연다.
        if (nextNumber > SegmentReward.CountSegments(_director.StageIndex))
        {
            string wheel = _director.CanRally ? "들림" : "다음";
            return isCar ? $"바퀴 {CarWheelCount}/{CarWheelCount} {wheel}: 전원 집결" : "모든 지원 합류: 전원 집결";
        }

        string effect = CreateEffectText(segments.CalculateNextEffect());

        return isCar
            ? $"다음 바퀴 {nextNumber}/{CarWheelCount}: {effect}"
            : $"다음 지원 {_supportNames[nextNumber - 1]}: {effect}";
    }

    private void OnSegmentLifted()
    {
        SegmentReward segments = _director.Segments;
        string effect = CreateEffectText(segments.LastEffect);
        _noticeLabel.text = _director.StageIndex == CarStageIndex
            ? $"바퀴 {segments.LiftedCount}/{CarWheelCount} 들림! {effect}"
            : $"{_supportNames[segments.LiftedCount - 1]} 지원 합류! {effect}";

        if (_noticeRoutine != null)
        {
            StopCoroutine(_noticeRoutine);
        }

        _noticeRoutine = StartCoroutine(ShowNoticeRoutine());
    }

    // 안내를 켜고 끄는 일은 FirstClickHint가 하므로 오브젝트는 그대로 두고 글자만 가린다.
    private IEnumerator ShowNoticeRoutine()
    {
        _noticeLabel.gameObject.SetActive(true);
        _hintLabel.enabled = false;
        yield return new WaitForSeconds(_noticeDuration);
        _noticeLabel.gameObject.SetActive(false);
        _hintLabel.enabled = true;
        _noticeRoutine = null;
    }

    private static string CreateEffectText(SegmentEffect effect)
    {
        return effect == SegmentEffect.Profit ? "조각 판매 +5%" : "근력 +2";
    }
}
