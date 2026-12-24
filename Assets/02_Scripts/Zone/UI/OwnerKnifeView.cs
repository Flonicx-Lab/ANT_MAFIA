using UnityEngine;

// 총공격으로 이길 수 있는 동안 주인 앞 땅에 꽂혀 있는 칼이다.
public class OwnerKnifeView : MonoBehaviour
{
    private const float HeightRatio = 0.62f; // 주인의 키에 곱한다
    private const float GapRatio = 0.72f; // 주인의 폭에 곱한, 발밑에서 칼까지의 거리다
    private const float ForwardRatio = 0.1f; // 주인의 키에 곱한, 발보다 앞으로 나온 거리다
    private const float FallSeconds = 0.12f; // 소리의 타격이 시작하고 0.12초 뒤에 난다
    private const float FallRatio = 2.4f; // 칼의 키에 곱한 높이에서 떨어진다
    private const float WobbleSeconds = 0.55f;
    private const float WobbleDegrees = 9f;
    private const float WobbleSpeed = 38f;
    private const float PullSeconds = 0.18f;
    private const float OrderPerUnit = 100f; // 장물과 개미처럼 발이 낮을수록 앞에 그린다

    [SerializeField] private SpriteRenderer _art; // 원점은 칼끝이 땅에 박힌 곳이다

    private float _stuckAge;
    private float _pulledAge;
    private bool _isStuck;

    public void Hide()
    {
        _isStuck = false;
        _pulledAge = PullSeconds;
        gameObject.SetActive(false);
    }

    // 주인이 창에서 떠날 때까지 매 프레임 부른다.
    public void Follow(OwnerView owner, bool isStuck)
    {
        if (isStuck != _isStuck)
        {
            _isStuck = isStuck;
            _stuckAge = 0f;
            _pulledAge = 0f;
            gameObject.SetActive(true);
        }

        if (!gameObject.activeSelf)
        {
            return;
        }

        Stand(owner);

        if (_isStuck)
        {
            ShowStuck();
        }
        else
        {
            ShowPulled();
        }
    }

    // 주인은 왼쪽을 보고 서므로 칼은 왼쪽 앞에 꽂힌다.
    private void Stand(OwnerView owner)
    {
        Vector2 size = owner.StandingSize;
        Vector2 foot = owner.Position - new Vector2(size.x * GapRatio, size.y * ForwardRatio);
        transform.position = foot;
        transform.localScale = Vector3.one * (size.y * HeightRatio / _art.sprite.bounds.size.y);
        _art.sortingOrder = -Mathf.RoundToInt(foot.y * OrderPerUnit);
    }

    // 떨어져 박힌 뒤 부르르 떨다가 멈춘다.
    private void ShowStuck()
    {
        if (_stuckAge == 0f)
        {
            SoundPlayer.Instance.Play(SoundCue.KnifeStuck);
        }

        _stuckAge += Time.deltaTime;
        float fall = 1f - Mathf.Clamp01(_stuckAge / FallSeconds);
        float wobble = Mathf.Clamp01((_stuckAge - FallSeconds) / WobbleSeconds);
        float swing = fall > 0f ? 0f : Mathf.Sin(_stuckAge * WobbleSpeed) * (1f - wobble) * (1f - wobble);
        Pose(fall * FallRatio, WobbleDegrees * swing, 1f);
    }

    // 힘이 모자라지면 뽑혀 올라가며 사라진다.
    private void ShowPulled()
    {
        _pulledAge += Time.deltaTime;
        float progress = Mathf.Clamp01(_pulledAge / PullSeconds);
        Pose(progress, 0f, 1f - progress);

        if (progress >= 1f)
        {
            gameObject.SetActive(false);
        }
    }

    private void Pose(float lift, float degrees, float alpha)
    {
        _art.transform.localPosition = Vector3.up * (lift * _art.sprite.bounds.size.y);
        _art.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
        _art.color = new Color(1f, 1f, 1f, alpha);
    }
}
