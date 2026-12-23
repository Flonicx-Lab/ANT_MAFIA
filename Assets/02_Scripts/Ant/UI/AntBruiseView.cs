using UnityEngine;

// 총공격에서 진 개미의 눈에 멍을 덧그리고, 걸을 때 비틀거리게 한다.
public class AntBruiseView : MonoBehaviour
{
    private const float FadeSpeed = 4f;
    private const float SwayDegrees = 9f;
    private const float SwaySpeed = 5.5f;

    [SerializeField] private SpriteRenderer _mark; // 머리의 자식이라 머리와 함께 움직인다
    [SerializeField] private Transform _parts; // 원점이 발바닥이다

    private Color _color;
    private float _ratio;
    private float _phase;

    private void Awake()
    {
        _color = _mark.color;
        _mark.enabled = false;
    }

    public void Follow(float deltaSeconds, bool isBruised, bool isWalking)
    {
        _ratio = Mathf.MoveTowards(_ratio, isBruised ? 1f : 0f, FadeSpeed * deltaSeconds);
        _mark.enabled = _ratio > 0f;

        if (!_mark.enabled)
        {
            _parts.localRotation = Quaternion.identity;
            return;
        }

        _mark.color = new Color(_color.r, _color.g, _color.b, _color.a * _ratio);
        _phase += isWalking ? SwaySpeed * deltaSeconds : 0f;
        _parts.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_phase) * SwayDegrees * _ratio);
    }
}
