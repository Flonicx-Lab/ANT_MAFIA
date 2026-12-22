using System;
using UnityEngine;

// 암시장과 표적 사이의 왕복과, 집결 때 한 자리로 모이는 이동을 진행률로 관리한다.
public class AntMotor : MonoBehaviour
{
    [SerializeField] private float _legDuration = 2f;
    [SerializeField] private float _gatherDuration = 1f;
    [SerializeField] private float _pathHeight = 0.35f; // 빈 길과 짐 든 길이 갈라지는 높이
    [SerializeField] private float _selectionRadius = 0.6f; // 몸 길이의 절반
    [SerializeField] private float _groundDepth = 1.1f; // 지하 단면선(y -1.5)에서 발 높이를 뺀 깊이

    private Vector3 _marketPosition;
    private Vector3 _targetPosition;
    private float _laneOffset;
    private float _progress;
    private Vector3 _gatherStart;
    private Vector3 _gatherEnd;
    private float _gatherProgress;

    // 지휘를 받아 자리가 뛰기 직전에 알린다.
    public event Action Dashed;

    // 구멍에서 기다렸다가 나오라고 알린다. 인자는 기다리는 초다.
    public event Action<float> BurrowExitStarted;

    public bool IsReturning { get; private set; }
    public bool IsGathering { get; private set; }

    // 왕복 중에는 귀환 방향이고, 모이는 중에는 모일 자리가 있는 쪽이다.
    public bool IsFacingLeft => IsGathering ? _gatherEnd.x < _gatherStart.x : IsReturning;
    public float SelectionRadius => _selectionRadius;
    public float LaneOffset => _laneOffset;
    public Vector3 MarketPosition => _marketPosition;

    // 지금 가는 길의 끝이다. 달리기가 이 자리를 넘으면 그림이 여기를 거쳐 간다.
    public Vector3 LegEndPosition => KeepAboveGround(
        (IsReturning ? _marketPosition : _targetPosition) + new Vector3(0f, _laneOffset, 0f));

    public void Initialize(Vector3 marketPosition, Vector3 targetPosition, float laneOffset, float progress)
    {
        _marketPosition = marketPosition;
        _targetPosition = targetPosition;
        _laneOffset = laneOffset;
        _progress = progress;
        ApplyPosition();
    }

    // 목적지에 닿으면 방향을 돌리고 true를 돌려준다.
    public bool Advance(float seconds)
    {
        _progress += seconds / _legDuration;
        bool hasArrived = _progress >= 1f;

        if (hasArrived)
        {
            _progress -= 1f;
            IsReturning = !IsReturning;
        }

        ApplyPosition();

        return hasArrived;
    }

    // 지금 있는 자리에서 왕복 길을 떠나 모일 자리로 곧게 간다.
    public void BeginGather(Vector3 destination)
    {
        _gatherStart = transform.position;
        _gatherEnd = KeepAboveGround(destination);
        _gatherProgress = 0f;
        IsGathering = true;
    }

    // 실패하면 모이기 시작했던 자리로 곧바로 돌아가 합류를 처음부터 다시 한다.
    public void RestartGather()
    {
        _gatherProgress = 0f;
        transform.position = _gatherStart;
    }

    // 모이던 개미를 출발 자리로 돌려보내 처음부터 왕복을 다시 시작한다.
    public void ResetToStart()
    {
        IsGathering = false;
        IsReturning = false;
        _progress = 0f;
        _gatherProgress = 0f;
        ApplyPosition();
    }

    public void Dash()
    {
        Dashed?.Invoke();
    }

    public void LeaveBurrow(float delaySeconds)
    {
        BurrowExitStarted?.Invoke(delaySeconds);
    }

    public void Gather(float seconds)
    {
        _gatherProgress = Mathf.Min(1f, _gatherProgress + (seconds / _gatherDuration));
        transform.position = Vector3.Lerp(_gatherStart, _gatherEnd, _gatherProgress);
    }

    private void ApplyPosition()
    {
        Vector3 from = IsReturning ? _targetPosition : _marketPosition;
        Vector3 to = IsReturning ? _marketPosition : _targetPosition;
        float height = IsReturning ? _pathHeight : -_pathHeight;
        var position = Vector3.Lerp(from, to, _progress);
        position.y += _laneOffset + (height * Mathf.Sin(Mathf.PI * _progress));
        transform.position = KeepAboveGround(position);
    }

    // 지면 아래쪽 줄만 부드럽게 눌러 줄의 앞뒤 순서를 지킨 채 지하 통로 그림을 밟지 않게 한다.
    private Vector3 KeepAboveGround(Vector3 position)
    {
        if (position.y < 0f)
        {
            position.y = -_groundDepth * (float)Math.Tanh(-position.y / _groundDepth);
        }

        return position;
    }
}
