using UnityEngine;

// 암시장과 표적 사이의 왕복을 진행률로 관리한다.
public class AntMotor : MonoBehaviour
{
    [SerializeField] private float _legDuration = 2f;
    [SerializeField] private float _pathHeight = 0.35f; // 빈 길과 짐 든 길이 갈라지는 높이
    [SerializeField] private float _selectionRadius = 0.6f; // 몸 길이의 절반

    private Vector3 _marketPosition;
    private Vector3 _targetPosition;
    private float _laneOffset;
    private float _progress;

    public bool IsReturning { get; private set; }
    public float SelectionRadius => _selectionRadius;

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

    private void ApplyPosition()
    {
        Vector3 from = IsReturning ? _targetPosition : _marketPosition;
        Vector3 to = IsReturning ? _marketPosition : _targetPosition;
        float height = IsReturning ? _pathHeight : -_pathHeight;
        var position = Vector3.Lerp(from, to, _progress);
        position.y += _laneOffset + (height * Mathf.Sin(Mathf.PI * _progress));
        transform.position = position;
    }
}
