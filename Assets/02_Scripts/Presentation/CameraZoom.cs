using System;
using UnityEngine;

// 단계에 맞춰 카메라 크기를 키우고, 카드 선택이 끝난 뒤 1초에 걸쳐 한 번 부드럽게 움직인다.
public class CameraZoom : MonoBehaviour
{
    private const float TransitionSeconds = 1f;

    [SerializeField] private RunDirector _director;
    [SerializeField] private Camera _camera;

    private float _baseSize;
    private float _fromSize;
    private float _toSize;
    private float _elapsedSeconds = TransitionSeconds;
    private bool _isZoomWaiting;

    // 인자는 줌에 걸리는 초다.
    public event Action<float> ZoomStarted;

    private void Awake()
    {
        _baseSize = _camera.orthographicSize;
    }

    private void OnEnable()
    {
        _director.RunBegan += SnapToStage;
        _director.StageChanged += OnStageChanged;
        _director.CardOfferChanged += OnCardOfferChanged;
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
        _director.StageChanged -= OnStageChanged;
        _director.CardOfferChanged -= OnCardOfferChanged;
    }

    // 저장된 단계에서 시작할 때는 움직임 없이 그 단계 크기로 바로 맞춘다.
    private void SnapToStage()
    {
        _toSize = _baseSize * ZoomRule.CalculateScale(_director.StageIndex);
        _elapsedSeconds = TransitionSeconds;
        _camera.orthographicSize = _toSize;
    }

    // 카드가 뜬 단계는 카드를 고른 뒤에 줌을 시작하고, 카드가 없으면 전환 직후 시작한다.
    private void OnStageChanged()
    {
        _isZoomWaiting = true;

        if (!_director.IsChoosingCard)
        {
            MoveToStage();
        }
    }

    private void OnCardOfferChanged()
    {
        if (_isZoomWaiting && !_director.IsChoosingCard)
        {
            MoveToStage();
        }
    }

    private void MoveToStage()
    {
        _isZoomWaiting = false;
        _director.PauseForZoom(TransitionSeconds);
        _fromSize = _camera.orthographicSize;
        _toSize = _baseSize * ZoomRule.CalculateScale(_director.StageIndex);
        _elapsedSeconds = 0f;
        ZoomStarted?.Invoke(TransitionSeconds);
    }
}
