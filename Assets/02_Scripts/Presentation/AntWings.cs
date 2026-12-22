using UnityEngine;

// 날개개미가 먼 길에서 떠올라 날개를 퍼덕이고, 가까워지면 내려앉아 날개를 접는 모습을 맡는다.
public class AntWings : MonoBehaviour
{
    private const float TakeOffDistance = 1.5f; // 줄에서 한 칸 옮길 때는 걷는다
    private const float LandDistance = 0.8f;
    private const float RiseSeconds = 0.15f;
    private const float FlyHeight = 0.6f;
    private const float FlapSpeed = 55f;
    private const float FlapDegrees = 32f;
    private const float FarWingLag = 0.5f;
    private const float FlyingShadowSize = 0.65f;
    private const float ScarfSpeed = 3f;
    private const float FlyingScarfSpeed = 17f;
    private const float ScarfDegrees = 4f;
    private const float FlyingScarfDegrees = 11f;

    [SerializeField] private AntBodyView _body;
    [SerializeField] private Transform _parts;
    [SerializeField] private Transform _shadow;
    [SerializeField] private GameObject _foldedWings;
    [SerializeField] private Transform _nearWing;
    [SerializeField] private Transform _farWing;
    [SerializeField] private Transform _scarf; // 원점이 목이라 꼬리만 나부낀다

    private Vector3 _shadowScale;
    private Quaternion _nearRotation;
    private Quaternion _farRotation;
    private Quaternion _scarfRotation;
    private float _scarfPhase;
    private float _heightRatio;

    public bool IsFlying { get; private set; }

    // 몸이 바닥에서 뜬 높이다. 개미 크기 1일 때의 값이다.
    public float Height => _parts.localPosition.y;

    private void Awake()
    {
        _shadowScale = _shadow.localScale;
        _nearRotation = _nearWing.localRotation;
        _farRotation = _farWing.localRotation;
        _scarfRotation = _scarf.localRotation;
        ShowWings();
    }

    // 남은 거리에 맞춰 내려와, 도착하는 순간 발이 바닥에 닿는다.
    public void Follow(float deltaSeconds, float remainingLength)
    {
        IsFlying |= remainingLength > TakeOffDistance;
        float goal = IsFlying ? Mathf.Clamp01(remainingLength / LandDistance) : 0f;
        _heightRatio = Mathf.MoveTowards(_heightRatio, goal, deltaSeconds / RiseSeconds);
        IsFlying &= _heightRatio > 0f || goal > 0f;

        _parts.localPosition = Vector3.up * (FlyHeight * _heightRatio);
        _shadow.localScale = _shadowScale * Mathf.Lerp(1f, FlyingShadowSize, _heightRatio);
        _body.TuckLegs(_heightRatio);
        ShowWings();
        WaveScarf(deltaSeconds);
    }

    private void ShowWings()
    {
        _foldedWings.SetActive(!IsFlying);
        _nearWing.gameObject.SetActive(IsFlying);
        _farWing.gameObject.SetActive(IsFlying);

        float phase = Time.time * FlapSpeed;
        _nearWing.localRotation = _nearRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * FlapDegrees);
        _farWing.localRotation = _farRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(phase - FarWingLag) * FlapDegrees);
    }

    // 떠오르고 내려앉는 사이에 빠르기가 바뀌어도 꼬리가 튀지 않게 박자를 쌓는다.
    private void WaveScarf(float deltaSeconds)
    {
        _scarfPhase += Mathf.Lerp(ScarfSpeed, FlyingScarfSpeed, _heightRatio) * deltaSeconds;
        float degrees = Mathf.Lerp(ScarfDegrees, FlyingScarfDegrees, _heightRatio);
        _scarf.localRotation = _scarfRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(_scarfPhase) * degrees);
    }
}
