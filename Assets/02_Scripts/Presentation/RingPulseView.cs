using UnityEngine;

// 정한 사건이 일어나면 앵커 자리에서 링 하나를 크기와 투명도로 한 번 재생한다.
public class RingPulseView : MonoBehaviour
{
    [SerializeField] private RunDirector _runDirector;
    [SerializeField] private BeatDirector _beatDirector;
    [SerializeField] private RingTrigger _trigger;
    [SerializeField] private Transform _anchor;
    [SerializeField] private SpriteRenderer _ring;
    [SerializeField] private float _startDiameter; // 링 그림의 바깥 지름, 유니티 단위
    [SerializeField] private float _endDiameter;
    [SerializeField] private float _duration;

    private float _startAlpha;
    private float _elapsed;

    private void Awake()
    {
        _startAlpha = _ring.color.a;
        _ring.enabled = false;

        if (_trigger == RingTrigger.None)
        {
            Debug.LogError("링을 시작할 사건이 비어 있다. 인스펙터에서 Trigger를 고른다.", this);
        }
    }

    private void OnEnable()
    {
        _runDirector.RunBegan += Hide;
        _runDirector.StageChanged += Hide;

        switch (_trigger)
        {
            case RingTrigger.MergeCompleted:
                _runDirector.MergeCompleted += Play;
                break;
            case RingTrigger.BeatSucceeded:
                _beatDirector.BeatSucceeded += Play;
                break;
            case RingTrigger.BodySold:
                _beatDirector.Arrived += Play;
                break;
        }
    }

    // 판매와 카드 선택 동안 timeScale이 0이므로 실제 시간으로 잰다.
    private void Update()
    {
        if (!_ring.enabled)
        {
            return;
        }

        _elapsed += Time.unscaledDeltaTime;
        Refresh();
    }

    private void OnDisable()
    {
        _runDirector.RunBegan -= Hide;
        _runDirector.StageChanged -= Hide;

        switch (_trigger)
        {
            case RingTrigger.MergeCompleted:
                _runDirector.MergeCompleted -= Play;
                break;
            case RingTrigger.BeatSucceeded:
                _beatDirector.BeatSucceeded -= Play;
                break;
            case RingTrigger.BodySold:
                _beatDirector.Arrived -= Play;
                break;
        }

        Hide();
    }

    // 재생 중에 다시 불리면 앞 것을 끊고 처음부터 그린다.
    private void Play()
    {
        _elapsed = 0f;
        _ring.transform.position = _anchor.position;
        _ring.enabled = true;
        Refresh();
    }

    private void Refresh()
    {
        float ratio = Mathf.Clamp01(_elapsed / _duration);
        float diameter = Mathf.Lerp(_startDiameter, _endDiameter, ratio);
        float anchorScale = _anchor.localScale.x; // 본체는 줌아웃만큼 커진다
        _ring.transform.localScale = new Vector3(diameter * anchorScale, diameter * anchorScale, 1f);

        Color color = _ring.color;
        color.a = _startAlpha * (1f - ratio);
        _ring.color = color;

        if (ratio >= 1f)
        {
            Hide();
        }
    }

    private void Hide() => _ring.enabled = false;
}
