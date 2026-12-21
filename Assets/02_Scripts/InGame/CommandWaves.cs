using System.Collections.Generic;
using UnityEngine;

// 직접 누르기와 자동 지휘를 합쳐 이번 프레임에 나갈 지휘 파동의 수와 대상을 정한다.
public class CommandWaves
{
    private const float HoldIntervalSeconds = 0.5f;

    private readonly AssistInputReader _input = new(HoldIntervalSeconds);
    private readonly AutoCommand _autoCommand = new();
    private readonly List<CargoCarrier> _targets = new();
    private readonly AssistTargetFinder _finder;
    private readonly Transform _market;
    private Vector2 _pressedPoint;
    private CargoCarrier _designated;

    // 마지막으로 고른 파동의 대상을 플레이어가 직접 정했으면 참이다. 도움 납품은 이때만 센다.
    public bool IsDirect { get; private set; }

    public CommandWaves(AssistTargetFinder finder, Transform market)
    {
        _finder = finder;
        _market = market;
    }

    public void StopHolding()
    {
        _input.StopHolding();
    }

    // 집결 전에 정한 대상과 쌓인 시간이 다음 단계의 첫 파동에 남지 않게 한다.
    public void Reset()
    {
        StopHolding();
        _designated = null;
        _autoCommand.Reset();
    }

    // 자동 지휘가 열린 뒤에는 누르기가 다음 파동의 대상만 정하고, 파동은 자동 지휘의 시계 하나로만 나간다.
    public int ReadWaveCount(Organization organization, float deltaTime)
    {
        int pressCount = _input.ReadAssistCount(organization.CanHoldCommand, deltaTime, out Vector2 screenPosition);

        if (pressCount > 0 || _input.IsHolding)
        {
            _pressedPoint = _finder.ConvertToWorld(screenPosition);
        }

        if (!AutoCommand.IsUnlocked(organization.StageIndex))
        {
            return pressCount;
        }

        if (pressCount > 0 || _input.IsHolding)
        {
            DesignatePressed();
        }

        return _autoCommand.TryAdvance(organization, (decimal)deltaTime) ? 1 : 0;
    }

    // 돌려주는 목록은 다음 파동을 고를 때 다시 쓴다.
    public IReadOnlyList<CargoCarrier> PickTargets(Organization organization)
    {
        int count = organization.CommandLevels.CalculateTargetCount(_finder.CountMoving());

        if (!AutoCommand.IsUnlocked(organization.StageIndex))
        {
            IsDirect = true;
            _finder.FillTargets(_finder.FindPressed(_pressedPoint), _pressedPoint, count, _targets);
            return _targets;
        }

        IsDirect = _designated != null && _finder.IsMoving(_designated);
        CargoCarrier lead = IsDirect ? _designated : _finder.FindBest(_market.position);
        _designated = null;
        Vector2 center = lead == null ? _market.position : lead.transform.position;
        _finder.FillTargets(lead, center, count, _targets);

        return _targets;
    }

    // 빈 바닥을 누르면 앞서 정한 대상을 그대로 둔다.
    private void DesignatePressed()
    {
        CargoCarrier pressed = _finder.FindPressed(_pressedPoint);

        if (pressed != null)
        {
            _designated = pressed;
        }
    }
}
