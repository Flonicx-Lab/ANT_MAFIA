using UnityEngine;

// 단계 번호에 맞는 배경을 켜고, 줌이 도는 동안 앞 배경 위에 겹쳐 바꾼다.
public class BackgroundView : MonoBehaviour
{
    [SerializeField] private RunDirector _director;
    [SerializeField] private CameraZoom _cameraZoom;
    [SerializeField] private Camera _camera;
    [SerializeField] private GameObject[] _stageBackgrounds; // 단계 순서다. 뒤 단계일수록 정렬 순서가 높아야 겹쳐진다.
    [SerializeField] private SpriteRenderer[] _coverSprites; // 화면 비율이 달라도 빈 곳이 없어야 하는 원화다.

    private float _baseViewHeight;
    private float[] _coverViewHeights;
    private SpriteRenderer[] _fadingRenderers;
    private int _shownStageIndex;
    private int _previousStageIndex;
    private float _fadeSeconds;
    private float _elapsedSeconds;
    private float _fittedAspect;

    private void Awake()
    {
        // 줌이 시작되기 전의 크기를 읽어야 단계별 화면 높이가 맞는다.
        _baseViewHeight = _camera.orthographicSize * 2f;
        _coverViewHeights = new float[_coverSprites.Length];

        for (int i = 0; i < _coverSprites.Length; i++)
        {
            _coverViewHeights[i] = _baseViewHeight * ZoomRule.CalculateScale(FindStageIndex(_coverSprites[i]));
        }
    }

    private void OnEnable()
    {
        _director.RunBegan += SnapToStage;
        _cameraZoom.ZoomStarted += OnCameraZoomZoomStarted;
    }

    private void Update()
    {
        FitCoverSprites();

        if (_fadingRenderers == null)
        {
            return;
        }

        _elapsedSeconds = Mathf.Min(_elapsedSeconds + Time.unscaledDeltaTime, _fadeSeconds);
        SetAlpha(_fadingRenderers, Mathf.SmoothStep(0f, 1f, _elapsedSeconds / _fadeSeconds));

        if (_elapsedSeconds >= _fadeSeconds)
        {
            FinishFade();
        }
    }

    private void OnDisable()
    {
        _director.RunBegan -= SnapToStage;
        _cameraZoom.ZoomStarted -= OnCameraZoomZoomStarted;
    }

    // 저장된 단계에서 시작할 때는 겹치는 움직임 없이 그 배경만 켠다.
    private void SnapToStage()
    {
        _fadingRenderers = null;
        _shownStageIndex = _director.StageIndex;

        for (int i = 0; i < _stageBackgrounds.Length; i++)
        {
            _stageBackgrounds[i].SetActive(i == _shownStageIndex);
        }

        SetAlpha(_stageBackgrounds[_shownStageIndex].GetComponentsInChildren<SpriteRenderer>(), 1f);
    }

    private void OnCameraZoomZoomStarted(float seconds)
    {
        _previousStageIndex = _shownStageIndex;
        _shownStageIndex = _director.StageIndex;
        _fadeSeconds = seconds;
        _elapsedSeconds = 0f;

        GameObject background = _stageBackgrounds[_shownStageIndex];
        background.SetActive(true);
        _fadingRenderers = background.GetComponentsInChildren<SpriteRenderer>();
        SetAlpha(_fadingRenderers, 0f);
    }

    private void FinishFade()
    {
        _fadingRenderers = null;
        _stageBackgrounds[_previousStageIndex].SetActive(false);
    }

    private void SetAlpha(SpriteRenderer[] renderers, float alpha)
    {
        foreach (SpriteRenderer spriteRenderer in renderers)
        {
            Color color = spriteRenderer.color;
            color.a = alpha;
            spriteRenderer.color = color;
        }
    }

    // 창 비율은 실행 중에도 바뀌므로 바뀔 때마다 그 단계 화면을 덮는 크기로 다시 맞춘다.
    private void FitCoverSprites()
    {
        if (Mathf.Approximately(_fittedAspect, _camera.aspect))
        {
            return;
        }

        _fittedAspect = _camera.aspect;

        for (int i = 0; i < _coverSprites.Length; i++)
        {
            Vector2 spriteSize = _coverSprites[i].sprite.bounds.size;
            float height = _coverViewHeights[i];
            float scale = Mathf.Max(height * _fittedAspect / spriteSize.x, height / spriteSize.y);
            _coverSprites[i].transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    private int FindStageIndex(SpriteRenderer coverSprite)
    {
        for (int i = 0; i < _stageBackgrounds.Length; i++)
        {
            if (coverSprite.transform.IsChildOf(_stageBackgrounds[i].transform))
            {
                return i;
            }
        }

        throw new System.InvalidOperationException($"{coverSprite.name}이 어느 단계 배경에도 속하지 않습니다.");
    }
}
