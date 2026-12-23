using UnityEngine;

// 간부가 된 개미의 모자와 커진 몸, 큰 짐을 보여 준다.
public class AntCapoView : MonoBehaviour
{
    private const float DropSeconds = 0.28f;
    private const float DropHeight = 0.9f;
    private const float SquashSeconds = 0.22f;
    private const float SquashRatio = 0.3f;
    private const float AdjustEndSeconds = 0.95f; // 먼지가 걷히고 0.5초 뒤까지다
    private const float AdjustDegrees = 14f;
    private const float HonoredBodyRatio = 1.7f;
    private const int HonoredOrder = 1700; // 걷는 개미와 장물보다 앞이고 먼지보다 뒤다
    private const float GrowSpeed = 1.2f;

    [SerializeField] private AntBodyView _body;
    [SerializeField] private SpriteRenderer _hat; // 머리의 자식이라 머리와 함께 움직인다
    [SerializeField] private float _size = 1.25f;
    [SerializeField] private float _loadSize = 1.6f; // 여섯 마리 몫의 조각이 일개미의 조각보다 커 보이게 한다

    private Vector3 _hatHome;
    private Vector3 _hatScale;
    private Quaternion _hatRotation;
    private float _age = AdjustEndSeconds;

    // 화면에 모자를 쓴 간부다. 엔진보다 네 마리가 모여드는 만큼 늦다.
    public bool IsShown { get; private set; }

    public float SizeRatio { get; private set; } = 1f;

    // 막 간부가 되어 모자를 고쳐 쓰는 동안 맨 앞에 보이고, 곁의 개미가 자리를 낸다.
    public int OrderBoost => IsHonored ? HonoredOrder : 0;

    public float BodyRatio => IsHonored ? HonoredBodyRatio : 1f;

    private bool IsHonored => IsShown && _age < AdjustEndSeconds;

    private void Awake()
    {
        _hatHome = _hat.transform.localPosition;
        _hatScale = _hat.transform.localScale;
        _hatRotation = _hat.transform.localRotation;
        _hat.enabled = false;
    }

    // 이어 연 판의 간부는 처음부터 모자를 쓰고 있다.
    public void Restore(bool isCapo)
    {
        if (isCapo)
        {
            Show();
            _age = AdjustEndSeconds;
            SizeRatio = _size;
        }
    }

    // 모자가 위에서 내려와 머리에 눌러앉고 몸이 커진다.
    public void PutOnHat()
    {
        Show();
        _age = 0f;
        ApplyHat();
    }

    public void Follow(float deltaSeconds)
    {
        if (!IsShown)
        {
            return;
        }

        SizeRatio = Mathf.MoveTowards(SizeRatio, _size, GrowSpeed * deltaSeconds);

        if (IsHonored)
        {
            _age += deltaSeconds;
            ApplyHat();
        }
    }

    private void Show()
    {
        IsShown = true;
        _hat.enabled = true;
        _body.LoadSize = _loadSize;
    }

    private void ApplyHat()
    {
        float fall = Mathf.Clamp01(_age / DropSeconds);
        float squash = Mathf.Sin(Mathf.Clamp01((_age - DropSeconds) / SquashSeconds) * Mathf.PI) * SquashRatio;
        _hat.transform.localPosition = _hatHome + (Vector3.up * (DropHeight * (1f - (fall * fall))));
        _hat.transform.localScale = Vector3.Scale(_hatScale, new Vector3(1f + (squash * 0.5f), 1f - squash, 1f));
        // 눌러앉은 모자를 좌우로 한 번 고쳐 쓴다.
        float adjust = Mathf.InverseLerp(DropSeconds + SquashSeconds, AdjustEndSeconds, _age);
        float degrees = AdjustDegrees * Mathf.Sin(adjust * Mathf.PI * 2f) * (1f - adjust);
        _hat.transform.localRotation = _hatRotation * Quaternion.Euler(0f, 0f, degrees);
    }
}
