using System.Collections;
using UnityEngine;

// 구역의 주인 벌레 한 마리다. 상자 앞을 지키다 돈을 받고 떠나거나, 맞고 도망친다.
public class OwnerView : MonoBehaviour
{
    private const float BreathSeconds = 2.6f;
    private const float BreathRatio = 0.03f;
    private const float PaySeconds = 0.55f;
    private const float PayHeight = 1.6f;
    private const float NodSeconds = 0.35f;
    private const float NodRatio = 0.14f;
    private const float StaggerSeconds = 0.3f; // 돈다발의 무게에 휘청하는 시간이다
    private const float StaggerDegrees = 9f;
    private const float StaggerDrop = 0.12f;
    private const float NodDegrees = 7f;
    private const float LeapHeightRatio = 0.42f; // 먼지 위로 상체가 드러나는 높이다
    private const float LeapDegrees = 16f;
    private const float LeaveSeconds = 1.1f;
    private const float FleeSeconds = 0.6f;
    private const float HopHeight = 0.22f;
    private const int HopCount = 5;
    private const float ShakeDistance = 0.09f;
    private const float ShakeSpeed = 46f;
    private const float OrderPerUnit = 100f; // 장물과 개미처럼 발이 낮을수록 앞에 그린다
    private const int FrontOrder = 1700; // 치우는 상자보다 앞이다

    [SerializeField] private SpriteRenderer _art; // 원점은 발바닥이다
    [SerializeField] private bool _isArtFacingRight; // 그림이 오른쪽을 보면 켠다. 서 있을 때는 늘 왼쪽을 본다
    [SerializeField] private SpriteRenderer _shadow;
    [SerializeField] private SpriteRenderer _payment; // 받은 돈다발이다. 받기 전에는 숨긴다

    private Vector3 _home;
    private Vector3 _artHome;
    private Vector3 _artScale;
    private Vector3 _paymentHome;
    private bool _isBusy;

    public Vector2 Position => transform.position;

    public float Height => _art.bounds.size.y;

    public Vector2 HeadPoint => new(_art.bounds.center.x, _art.bounds.max.y);

    private void Awake()
    {
        _home = transform.position;
        _artHome = _art.transform.localPosition;
        _artScale = _art.transform.localScale;
        _paymentHome = _payment.transform.localPosition;
    }

    private void Update()
    {
        if (!_isBusy)
        {
            Squash(BreathRatio * Mathf.Sin(Time.time * Mathf.PI * 2f / BreathSeconds));
        }
    }

    public void Show(bool isShown)
    {
        gameObject.SetActive(isShown);

        if (!isShown)
        {
            return;
        }

        _isBusy = false;
        transform.position = _home;
        _art.transform.localPosition = _artHome;
        _art.transform.localRotation = Quaternion.identity;
        _art.flipX = _isArtFacingRight;
        _payment.enabled = false;
        SetOrder(-Mathf.RoundToInt(_home.y * OrderPerUnit));
    }

    // 구멍에서 던진 돈다발을 받아 들고 걸어 나간다.
    public IEnumerator TakeMoneyRoutine(Vector2 from, float exitX)
    {
        _isBusy = true;
        SetOrder(FrontOrder);
        Squash(0f);
        _payment.enabled = true;
        Vector2 hand = transform.TransformPoint(_paymentHome);

        for (float elapsed = 0f; elapsed < PaySeconds; elapsed += Time.deltaTime)
        {
            float progress = elapsed / PaySeconds;
            Vector2 arc = Vector2.up * (Mathf.Sin(progress * Mathf.PI) * PayHeight);
            _payment.transform.position = Vector2.Lerp(from, hand, progress) + arc;
            yield return null;
        }

        _payment.transform.localPosition = _paymentHome;

        // 묵직한 돈다발에 손이 처지고 몸이 쏠렸다 돌아온다.
        for (float elapsed = 0f; elapsed < StaggerSeconds; elapsed += Time.deltaTime)
        {
            float weight = Mathf.Sin(elapsed / StaggerSeconds * Mathf.PI);
            _payment.transform.localPosition = _paymentHome + (Vector3.down * (StaggerDrop * weight));
            Lean(StaggerDegrees * weight);
            yield return null;
        }

        _payment.transform.localPosition = _paymentHome;

        for (float elapsed = 0f; elapsed < NodSeconds; elapsed += Time.deltaTime)
        {
            float nod = Mathf.Sin(elapsed / NodSeconds * Mathf.PI);
            Squash(-NodRatio * nod);
            Lean(NodDegrees * nod);
            yield return null;
        }

        Lean(0f);

        yield return LeaveRoutine(exitX, LeaveSeconds);
    }

    // 먼지 속에서 맞는 동안 부른다. leap은 먼지 위로 튀어나온 정도이고 부호는 기우는 쪽이다.
    public void Shake(float leap)
    {
        _isBusy = true;
        SetOrder(FrontOrder);
        float height = Height * LeapHeightRatio * Mathf.Abs(leap) / transform.lossyScale.y;
        _art.transform.localPosition = _artHome
            + new Vector3(Mathf.Sin(Time.time * ShakeSpeed) * ShakeDistance, height, 0f);
        Lean(LeapDegrees * leap);
    }

    // 몸에 매달린 자리다. 왼쪽 아래가 0, 오른쪽 위가 1이다.
    public Vector2 FindClingPoint(Vector2 ratio)
    {
        Bounds bounds = _art.bounds;

        return (Vector2)bounds.min + Vector2.Scale(bounds.size, ratio);
    }

    public IEnumerator FleeRoutine(float exitX)
    {
        _isBusy = true;
        _art.transform.localPosition = _artHome;
        Lean(0f);

        yield return LeaveRoutine(exitX, FleeSeconds);
    }

    // 서 있던 쪽과 반대인 오른쪽으로 뛴다.
    private IEnumerator LeaveRoutine(float exitX, float seconds)
    {
        _art.flipX = !_isArtFacingRight;
        Vector3 start = transform.position;

        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
        {
            float progress = elapsed / seconds;
            float hop = Mathf.Abs(Mathf.Sin(progress * Mathf.PI * HopCount));
            transform.position = new Vector3(Mathf.Lerp(start.x, exitX, progress * progress), start.y, start.z);
            _art.transform.localPosition = _artHome + (Vector3.up * (hop * HopHeight));
            Squash((hop - 0.5f) * NodRatio);
            yield return null;
        }

        gameObject.SetActive(false);
    }

    private void SetOrder(int order)
    {
        _shadow.sortingOrder = order - 1;
        _art.sortingOrder = order;
        _payment.sortingOrder = order + 1;
    }

    private void Lean(float degrees) => _art.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);

    // 원점이 발바닥이라 눌려도 바닥에서 뜨지 않는다.
    private void Squash(float ratio)
    {
        _art.transform.localScale = Vector3.Scale(_artScale, new Vector3(1f - (ratio * 0.5f), 1f + ratio, 1f));
    }
}
