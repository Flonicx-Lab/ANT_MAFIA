using UnityEngine;

// 단계에 맞춰 카메라 크기를 키우고, 전환 때는 1초에 걸쳐 부드럽게 움직인다.
public class CameraZoom : MonoBehaviour
{
    private const float TransitionSeconds = 1f;

    [SerializeField] private RunDirector _director;
    [SerializeField] private Camera _camera;

    private float _baseSize;
    private float _fromSize;
    private float _toSize;
    private float _elapsedSeconds = TransitionSeconds;

    private void Awake()
    {
        _baseSize = _camera.orthographicSize;
    }

    private void OnEnable()
    {
        _director.RunBegan += SnapToStage;
        _director.StageChanged += MoveToStage;
    }

    private void Update()
    {
        if (_elapsedSeconds >= TransitionSeconds)
        {
            return;
        }

        _elapsedSeconds = Mathf.Min(_elapsedSeconds + Time.unscaledDeltaTime, TransitionSeconds);
        float ratio = Mathf.SmoothStep(0f, 1f, _elapsedSeconds / TransitionSeconds);
        _camera.orthographicSize = Mathf.Lerp(_fromSize, _toSize, ratio);
    }

    private void OnDisable()
    {
        _director.RunBegan -= SnapToStage;
        _director.StageChanged -= MoveToStage;
    }

    // 저장된 단계에서 시작할 때는 움직임 없이 그 단계 크기로 바로 맞춘다.
    private void SnapToStage()
    {
        _toSize = _baseSize * ZoomRule.CalculateScale(_director.StageIndex);
        _elapsedSeconds = TransitionSeconds;
        _camera.orthographicSize = _toSize;
    }

    private void MoveToStage()
    {
        _fromSize = _camera.orthographicSize;
        _toSize = _baseSize * ZoomRule.CalculateScale(_director.StageIndex);
        _elapsedSeconds = 0f;
    }
}
