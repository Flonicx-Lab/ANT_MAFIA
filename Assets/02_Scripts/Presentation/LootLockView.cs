using UnityEngine;

// 현금 가방의 자물쇠가 깨물릴수록 크게 튀다가, 다 부서지면 가방이 열려 돈을 쏟는 모습을 보여 준다.
public class LootLockView : MonoBehaviour
{
    private const float JoltSeconds = 0.22f;
    private const float JoltDegrees = 7f;
    private const float JoltSpeed = 55f;
    private const float WeakestJolt = 0.1f; // 자물쇠가 멀쩡할 때와 부서지기 직전에 커지는 비율이다
    private const float StrongestJolt = 0.38f;
    private const float OpenSeconds = 1.6f; // 쏟아지는 돈이 땅에 닿을 때까지 열린 채로 둔다
    private const float FadeSeconds = 0.4f;
    private const float PopRatio = 0.14f;
    private const float PopSeconds = 0.28f;

    [SerializeField] private LootBiteView _loot;
    [SerializeField] private SpriteRenderer _lock; // 닫힌 그림에 그려진 자물쇠를 꼭 덮는다
    [SerializeField] private SpriteRenderer _closedArt;
    [SerializeField] private SpriteRenderer _openedArt; // 닫힌 그림과 크기, 자리가 같다
    [SerializeField] private SpriteRenderer _shadow;

    private Vector3 _lockScale;
    private int _wholePieces;
    private int _shownPieces;
    private float _joltSeconds;
    private float _openedSeconds;
    private bool _isOpened;

    private void Awake()
    {
        _openedArt.enabled = false;
        _lockScale = _lock.transform.localScale;
    }

    private void LateUpdate()
    {
        if (_isOpened)
        {
            FollowOpened(Time.deltaTime);
            return;
        }

        FollowBites(Time.deltaTime);
    }

    public void Begin(int wholePieces)
    {
        _wholePieces = wholePieces;
        _shownPieces = _loot.Loot.RemainingPieces;
    }

    // 놀이 화면이 이 장물을 놓은 뒤 부른다. 다 보여 주면 스스로 없어진다.
    public void BreakOpen()
    {
        _isOpened = true;
        _openedArt.sortingOrder = _closedArt.sortingOrder;
        _openedArt.enabled = true;
        _closedArt.enabled = false;
        _lock.enabled = false;
    }

    private void FollowBites(float deltaSeconds)
    {
        int remaining = _loot.Loot.RemainingPieces;

        if (remaining < _shownPieces)
        {
            _shownPieces = remaining;
            _joltSeconds = JoltSeconds;
        }

        _joltSeconds = Mathf.Max(0f, _joltSeconds - deltaSeconds);
        float damage = 1f - ((float)remaining / _wholePieces);
        float jolt = _joltSeconds / JoltSeconds;
        float swing = Mathf.Sin(Time.time * JoltSpeed) * JoltDegrees * jolt;
        _lock.transform.localRotation = Quaternion.Euler(0f, 0f, swing);
        _lock.transform.localScale = _lockScale * (1f + (Mathf.Lerp(WeakestJolt, StrongestJolt, damage) * jolt));
        _lock.sortingOrder = _loot.ArtOrder + 1;
    }

    private void FollowOpened(float deltaSeconds)
    {
        _openedSeconds += deltaSeconds;
        float pop = Mathf.Sin(Mathf.Clamp01(_openedSeconds / PopSeconds) * Mathf.PI) * PopRatio;
        transform.localScale = new Vector3(1f - (pop * 0.5f), 1f + pop, 1f);
        float ratio = Mathf.Clamp01((OpenSeconds - _openedSeconds) / FadeSeconds);
        SetAlpha(_openedArt, ratio);
        // 그림자는 원래 옅으므로 더 옅어질 때만 따라간다.
        SetAlpha(_shadow, Mathf.Min(_shadow.color.a, ratio));

        if (_openedSeconds >= OpenSeconds)
        {
            Destroy(gameObject);
        }
    }

    private static void SetAlpha(SpriteRenderer target, float alpha)
    {
        Color color = target.color;
        color.a = alpha;
        target.color = color;
    }
}
