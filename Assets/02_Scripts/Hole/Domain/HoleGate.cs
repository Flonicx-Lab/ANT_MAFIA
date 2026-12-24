using System;
using System.Collections.Generic;

// 구멍 앞에 선 줄에서 이번 차례에 짐을 넣을 개미를 정한다.
public class HoleGate
{
    private const double HoneyTurnLimit = 2d; // 받을 짐이 없는 동안 밀린 꿀단지개미의 차례를 여기까지만 기억한다

    private readonly CrewStats _stats;
    private readonly int _backlogLimit;
    private readonly List<ColonyAnt> _queue = new();
    private readonly List<ColonyAnt> _turn = new();
    private double _backlog;
    private double _blockedSeconds;
    private double _honeyTurns;

    // 먼저 온 개미가 앞이다.
    public IReadOnlyList<ColonyAnt> Queue => _queue;

    public bool IsBlocked => _blockedSeconds > 0d;

    public HoleGate(CrewStats stats, HeistTuning tuning)
    {
        _stats = stats;
        _backlogLimit = tuning.HoleBacklogLimit;
    }

    internal void Add(ColonyAnt ant) => _queue.Add(ant);

    internal void Remove(ColonyAnt ant) => _queue.Remove(ant);

    internal void Clear() => _queue.Clear();

    internal void Advance(double seconds)
    {
        _backlog = Math.Min(_backlogLimit, _backlog + (_stats.CalculateHoleRate(IsBlocked) * seconds));
        _blockedSeconds = Math.Max(0d, _blockedSeconds - seconds);
    }

    // 겹쳐 들어오면 시간을 더하지 않고 긴 쪽만 남겨, 잇달아 들어도 구멍이 오래 멈추지 않는다.
    internal void Block(double seconds)
    {
        if (seconds <= 0d)
        {
            return;
        }

        _blockedSeconds = Math.Max(_blockedSeconds, seconds);
        _backlog = 0d;
    }

    // 줄에서 빠져 이번 차례에 짐을 넣을 개미들이다. 차례가 안 됐으면 비어 있다. 다음에 부르면 내용이 바뀐다.
    internal IReadOnlyList<ColonyAnt> TakeTurn()
    {
        _turn.Clear();

        if (_queue.Count == 0 || _backlog < 1d)
        {
            return _turn;
        }

        _backlog -= 1d;
        _honeyTurns = Math.Min(HoneyTurnLimit, _honeyTurns + _stats.CalculateHoneyPotShare(IsBlocked));
        ColonyAnt first = _queue[0];
        bool isHoneyTurn = _honeyTurns >= 1d && IsBesideHoneyPots(first);
        Take(first, isHoneyTurn);

        if (isHoneyTurn)
        {
            _honeyTurns -= 1d;
            TakeSquadmates(first);
        }

        return _turn;
    }

    private void TakeSquadmates(ColonyAnt first)
    {
        for (int i = 0; first.Squad != null && i < _queue.Count;)
        {
            if (_queue[i].Squad == first.Squad && IsBesideHoneyPots(_queue[i]))
            {
                Take(_queue[i], true);
                continue;
            }

            i++;
        }
    }

    // 꿀단지개미는 두 번째 구멍을 사면 모두 그 곁으로 옮겨 선다. 뒤 구역의 장물이 모두 그리로 온다.
    private bool IsBesideHoneyPots(ColonyAnt ant) => ant.IsBoundForSecondHole == _stats.HasSecondHole;

    private void Take(ColonyAnt ant, bool isHoneyTurn)
    {
        _queue.Remove(ant);
        ant.IsReceivedByHoneyPot = isHoneyTurn;
        _turn.Add(ant);
    }
}
