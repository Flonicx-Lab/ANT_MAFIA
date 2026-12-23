using UnityEngine;

// 직원 한 명이 일한 횟수가 늘 때마다 한 번씩 몸짓을 하고, 쉴 때는 천천히 숨 쉬는 모습이다.
public class StaffView : MonoBehaviour
{
    private const float BreathSeconds = 3.2f;
    private const float BreathRatio = 0.018f;
    private const float PropShakeDegrees = 7f;
    private const float PropShakeCount = 4f;
    private const float PropGrowRatio = 0.12f; // 책상에 그려진 전화기를 늘 덮어야 해서 커지기만 한다

    [SerializeField] private Transform _body;
    [SerializeField] private Transform _head; // 일할 때 따로 움직이는 머리나 팔이다. 없으면 비운다
    [SerializeField] private Transform _prop; // 일할 때 들썩이는 물건이다. 없으면 비운다
    [SerializeField] private SpriteRenderer _sound; // 일할 때만 보이는 소리 그림이다. 없으면 비운다
    [SerializeField] private float _workSeconds = 0.5f;
    [SerializeField] private float _leanBackDegrees;
    [SerializeField] private float _leanDegrees = -6f;
    [SerializeField] private float _nodDegrees = -16f;
    [SerializeField] private float _windUpRatio; // 몸을 젖히는 데 쓰는 시간의 비율이다

    private int _seenCount;
    private float _workAge;
    private float _breathAge;
    private Vector3 _soundScale;

    private void Awake()
    {
        _soundScale = _sound == null ? Vector3.one : _sound.transform.localScale;
    }

    // 이미 일한 횟수에는 움직이지 않는다.
    public void Begin(int workCount)
    {
        _seenCount = workCount;
        _workAge = _workSeconds;
        ShowWork(1f);
    }

    // 하던 몸짓을 마친 뒤에야 밀린 일을 한 번으로 묶어 다시 움직인다.
    public void Follow(int workCount, float deltaSeconds)
    {
        _breathAge += deltaSeconds;
        float breath = BreathRatio * Mathf.Sin(_breathAge * Mathf.PI * 2f / BreathSeconds);
        _body.localScale = new Vector3(1f - (breath * 0.5f), 1f + breath, 1f);

        if (_workAge >= _workSeconds && workCount != _seenCount)
        {
            _seenCount = workCount;
            _workAge = 0f;
        }

        if (_workAge < _workSeconds)
        {
            _workAge += deltaSeconds;
            ShowWork(Mathf.Clamp01(_workAge / _workSeconds));
        }
    }

    private void ShowWork(float progress)
    {
        float windUp = progress < _windUpRatio ? Mathf.Sin(progress / _windUpRatio * Mathf.PI) : 0f;
        float push = Mathf.Clamp01((progress - _windUpRatio) / (1f - _windUpRatio));
        float strength = Mathf.Sin(push * Mathf.PI);
        _body.localRotation = Quaternion.Euler(0f, 0f, (_leanBackDegrees * windUp) + (_leanDegrees * strength));

        if (_head != null)
        {
            _head.localRotation = Quaternion.Euler(0f, 0f, _nodDegrees * strength);
        }

        if (_prop != null)
        {
            float shake = Mathf.Sin(push * Mathf.PI * 2f * PropShakeCount) * strength;
            _prop.localRotation = Quaternion.Euler(0f, 0f, PropShakeDegrees * shake);
            _prop.localScale = new Vector3(1f, 1f, 1f) * (1f + (PropGrowRatio * strength));
        }

        if (_sound != null)
        {
            _sound.enabled = push > 0f && push < 1f;
            _sound.color = new Color(1f, 1f, 1f, strength);
            _sound.transform.localScale = _soundScale * Mathf.Lerp(0.6f, 1.1f, push);
        }
    }
}
