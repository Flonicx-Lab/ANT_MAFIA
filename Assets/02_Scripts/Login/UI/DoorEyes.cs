using UnityEngine;

// 문 안의 눈을 고르지 않은 사이로 깜박이고, 문을 두드리면 크게 떴다가 두드린 쪽을 노려보게 한다.
public class DoorEyes : MonoBehaviour
{
    private const float ShortestWaitSeconds = 1.8f;
    private const float LongestWaitSeconds = 7f;
    private const float WaitSkew = 1.5f; // 클수록 짧게 기다리는 때가 많다
    private const float NarrowChance = 0.35f;
    private const float StareSeconds = 0.32f; // 크게 뜨고 있는 시간이다
    private const float GlareEndSeconds = 1.7f; // 크게 뜬 때부터 잰다
    private const float GlareLidRatio = 0.36f;
    private const float LidFollowSeconds = 0.025f;
    private const float LookFollowSeconds = 0.06f;

    [SerializeField] private DoorPaint _paint;

    private EyeBlink _blink;
    private bool _isNarrow;
    private float _waitSeconds;
    private float _blinkElapsed;
    private float _knockElapsed = GlareEndSeconds;
    private Vector2 _knockDirection;
    private float _lidRatio;
    private float _wideRatio;
    private Vector2 _look;

    private void Awake()
    {
        ChooseBlink();
    }

    private void Update()
    {
        _knockElapsed += Time.unscaledDeltaTime;
        bool isStartled = _knockElapsed < StareSeconds;
        bool isGlaring = !isStartled && _knockElapsed < GlareEndSeconds;
        float lidGoal = isGlaring ? GlareLidRatio : 0f;

        if (!isStartled && !isGlaring)
        {
            lidGoal = AdvanceBlink();
        }

        // 도중에 다시 두드려도 튀지 않게 지금 모습에서 따라간다.
        float lidStep = FindStep(LidFollowSeconds);
        _lidRatio = Mathf.Lerp(_lidRatio, lidGoal, lidStep);
        _wideRatio = Mathf.Lerp(_wideRatio, isStartled ? 1f : 0f, lidStep);
        _look = Vector2.Lerp(_look, isGlaring ? _knockDirection : Vector2.zero, FindStep(LookFollowSeconds));
        _paint.SetEyes(_lidRatio, _wideRatio, _look);
    }

    // direction은 가로세로 -1에서 1까지고 오른쪽과 아래가 양수다.
    public void Startle(Vector2 direction)
    {
        _knockElapsed = 0f;
        _knockDirection = direction;
        ChooseBlink();
    }

    private float AdvanceBlink()
    {
        _blinkElapsed += Time.unscaledDeltaTime;
        float elapsed = _blinkElapsed - _waitSeconds;

        if (elapsed >= _blink.Seconds)
        {
            ChooseBlink();
        }

        return elapsed > 0f && elapsed < _blink.Seconds ? _blink.FindLidRatio(elapsed) : 0f;
    }

    // 짧게 기다리는 때가 많고 이따금 오래 뜨고 있으며, 가늘게 뜨기는 잇달아 하지 않는다.
    private void ChooseBlink()
    {
        _isNarrow = !_isNarrow && Random.value < NarrowChance;
        _blink = _isNarrow ? EyeBlink.Narrow : EyeBlink.Quick;
        _waitSeconds = Mathf.Lerp(ShortestWaitSeconds, LongestWaitSeconds, Mathf.Pow(Random.value, WaitSkew));
        _blinkElapsed = 0f;
    }

    // 화면의 빠르기가 달라도 같은 시간에 따라붙는다.
    private static float FindStep(float seconds) => 1f - Mathf.Exp(-Time.unscaledDeltaTime / seconds);
}
