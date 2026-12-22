using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// 개미의 그림, 운반끈, 방향, 짐, 앞뒤 겹침, 강화 반짝임과 걷고 달리고 구멍을 드나드는 몸놀림을 화면에 맞춘다.
public class AntView : MonoBehaviour
{
    private const float SortingOrdersPerUnit = 100f;
    private const float CrouchRatio = 0.2f; // 달리기 시간 중 움츠리는 몫
    private const float DustForwardOffset = 0.3f;
    private const float GlowSeconds = 0.6f;
    private const float GlowAlpha = 0.6f; // 개미 그림이 묻히지 않는 진하기
    private const float GlowGrowth = 0.5f; // 처음 크기의 절반만큼 더 커지며 사라진다

    [SerializeField] private AntMotor _motor;
    [SerializeField] private CargoCarrier _carrier;
    [SerializeField] private Transform _facing; // 그림은 오른쪽을 보고 그린다
    [SerializeField] private SpriteRenderer _cargo;
    [SerializeField] private SortingGroup _sortingGroup;
    [SerializeField] private SpriteRenderer _body;
    [SerializeField] private Sprite _carrierSprite;
    [SerializeField] private Sprite _soldierSprite;
    [SerializeField] private GameObject _carrierStrap; // 몸 모양이 달라 종류마다 자리와 크기를 따로 둔다
    [SerializeField] private GameObject _soldierStrap;
    [SerializeField] private SpriteRenderer _glow; // 평소에는 꺼 둔다
    [SerializeField] private Transform _shadow;
    [SerializeField] private SpriteRenderer _dust;

    [Header("걷기")]
    [SerializeField] private float _bobHeight = 0.07f;
    [SerializeField] private float _bobRate = 13f;
    [SerializeField] private float _bobPhasePerUnit = 2.3f; // 줄마다 박자를 어긋나게 한다

    [Header("지휘받아 달리기")]
    [SerializeField] private float _dashSeconds = 0.17f; // 짐 튀기까지 합쳐 0.25초를 넘기지 않는다
    [SerializeField] private float _popSeconds = 0.08f;
    [SerializeField] private float _popHeight = 0.18f;
    [SerializeField] private float _dustSeconds = 0.25f;

    [Header("구멍")]
    [SerializeField] private float _burrowRadius = 1.2f;
    [SerializeField] private float _burrowScale = 0.15f;
    [SerializeField] private float _burrowExitSeconds = 0.45f;

    private Vector3 _lastMotorPosition;
    private Vector3 _moveStart;
    private Vector3 _turnPoint;
    private float _moveStartSize;
    private float _size = 1f;
    private bool _wasReturning;
    private Vector3 _dustStart;
    private Vector3 _cargoScale;
    private Vector3 _shadowPosition;
    private Color _dustColor;
    private Vector3 _dustScale;
    private float _dashElapsed = float.PositiveInfinity;
    private float _popElapsed = float.PositiveInfinity;
    private float _dustElapsed = float.PositiveInfinity;
    private float _exitElapsed = float.PositiveInfinity;
    private bool _isWalking;
    private Coroutine _glowRoutine;
    private Vector3 _glowScale;

    private void Awake()
    {
        _cargoScale = _cargo.transform.localScale;
        _glowScale = _glow.transform.localScale;
        _shadowPosition = _shadow.localPosition;
        _dustColor = _dust.color;
        _dustScale = _dust.transform.localScale;
        _dust.enabled = false;
    }

    private void OnEnable()
    {
        _motor.Dashed += OnMotorDashed;
        _motor.BurrowExitStarted += OnMotorBurrowExitStarted;
    }

    // 종류와 등급은 만든 쪽이 Instantiate 직후에 넘기므로 Awake가 아니라 Start에서 읽는다.
    private void Start()
    {
        bool isSoldier = _carrier.Kind == AntKind.Soldier;
        bool hasStrap = _carrier.Grade >= AntGrade.Rare;
        _body.sprite = isSoldier ? _soldierSprite : _carrierSprite;
        _carrierStrap.SetActive(hasStrap && !isSoldier);
        _soldierStrap.SetActive(hasStrap && isSoldier);
    }

    private void LateUpdate()
    {
        // 게임이 멈춘 동안에는 직전 걸음 자세를 지킨다.
        if (Time.deltaTime > 0f)
        {
            _isWalking = transform.position != _lastMotorPosition;
            _lastMotorPosition = transform.position;
        }

        float nearness = CalculateBurrowNearness();
        var position = Vector3.Lerp(_motor.MarketPosition, transform.position, nearness);
        float size = Mathf.Lerp(_burrowScale, 1f, nearness);
        Vector2 stretch = Vector2.one;

        ApplyBurrowExit(ref position, ref size);
        bool isFacingLeft = _motor.IsFacingLeft;
        ApplyDash(ref position, ref size, ref stretch, ref isFacingLeft);
        _size = size;

        float direction = isFacingLeft ? -1f : 1f;
        float bob = CalculateBob() * size;
        _facing.position = position + new Vector3(0f, bob, 0f);
        _facing.localScale = new Vector3(direction * size * stretch.x, size * stretch.y, 1f);
        // 몸이 들썩여도 그림자는 바닥에 남는다.
        _shadow.localPosition = _shadowPosition - new Vector3(0f, size > 0f ? bob / size : 0f, 0f);
        _sortingGroup.sortingOrder = Mathf.RoundToInt(-position.y * SortingOrdersPerUnit);

        ApplyCargo();
        ApplyDust(direction);
    }

    private void OnDisable()
    {
        _motor.Dashed -= OnMotorDashed;
        _motor.BurrowExitStarted -= OnMotorBurrowExitStarted;
    }

    public void Glow()
    {
        if (_glowRoutine != null)
        {
            StopCoroutine(_glowRoutine);
        }

        _glowRoutine = StartCoroutine(GlowRoutine());
    }

    public void SetCargoSprite(Sprite sprite, float scale)
    {
        _cargo.sprite = sprite;
        _cargoScale = new Vector3(scale, scale, 1f);
    }

    // 자리가 뛰기 직전에 오므로 지금 보이는 자리가 달리기의 출발점이다.
    private void OnMotorDashed()
    {
        _moveStart = _facing.position;
        _moveStartSize = _size;
        _wasReturning = _motor.IsReturning;
        _turnPoint = _wasReturning ? _motor.MarketPosition : _motor.LegEndPosition;
        _dustStart = _facing.position;
        _dashElapsed = 0f;
        _dustElapsed = 0f;
        _exitElapsed = float.PositiveInfinity;
    }

    private void OnMotorBurrowExitStarted(float delaySeconds)
    {
        _exitElapsed = -delaySeconds;
        _dashElapsed = float.PositiveInfinity;
        _facing.localScale = Vector3.zero;
    }

    // 0이면 구멍 한가운데, 1이면 구멍 밖이다.
    private float CalculateBurrowNearness()
    {
        float distance = Mathf.Abs(transform.position.x - _motor.MarketPosition.x);

        return Mathf.SmoothStep(0f, 1f, distance / _burrowRadius);
    }

    private void ApplyBurrowExit(ref Vector3 position, ref float size)
    {
        if (_exitElapsed >= _burrowExitSeconds)
        {
            return;
        }

        _exitElapsed += Time.deltaTime;

        if (_exitElapsed < 0f)
        {
            position = _motor.MarketPosition;
            size = 0f;
            return;
        }

        float ratio = Mathf.Clamp01(_exitElapsed / _burrowExitSeconds);
        position = Vector3.Lerp(_motor.MarketPosition, position, ratio);
        size = Mathf.Lerp(_burrowScale, size, ratio);
    }

    // 움츠렸다가 몸을 늘이며 지금 자리를 따라잡는다. 돈과 도착은 AntMotor의 자리를 따른다.
    private void ApplyDash(ref Vector3 position, ref float size, ref Vector2 stretch, ref bool isFacingLeft)
    {
        if (_dashElapsed >= _dashSeconds)
        {
            return;
        }

        _dashElapsed += Time.deltaTime;
        float ratio = Mathf.Clamp01(_dashElapsed / _dashSeconds);

        if (ratio < CrouchRatio)
        {
            position = _moveStart;
            size = _moveStartSize;
            isFacingLeft = _wasReturning;
            stretch = new Vector2(0.75f, 1.25f);
            return;
        }

        float run = (ratio - CrouchRatio) / (1f - CrouchRatio);
        float travel = 1f - ((1f - run) * (1f - run));

        if (_motor.IsReturning == _wasReturning)
        {
            position = Vector3.Lerp(_moveStart, position, travel);
            size = Mathf.Lerp(_moveStartSize, size, travel);
        }
        else
        {
            ApplyTurn(travel, ref position, ref size, ref isFacingLeft);
        }

        stretch = Vector2.Lerp(new Vector2(1.45f, 0.75f), Vector2.one, run * run);

        if (ratio >= 1f)
        {
            _popElapsed = 0f;
        }
    }

    // 끝점을 넘는 달리기는 절반은 끝점까지, 절반은 끝점에서 간다. 구멍이면 들어갔다가 나온다.
    private void ApplyTurn(float travel, ref Vector3 position, ref float size, ref bool isFacingLeft)
    {
        float turnSize = _wasReturning ? _burrowScale : 1f;

        if (travel < 0.5f)
        {
            position = Vector3.Lerp(_moveStart, _turnPoint, travel * 2f);
            size = Mathf.Lerp(_moveStartSize, turnSize, travel * 2f);
            isFacingLeft = _wasReturning;
            return;
        }

        position = Vector3.Lerp(_turnPoint, position, (travel * 2f) - 1f);
        size = Mathf.Lerp(turnSize, size, (travel * 2f) - 1f);
    }

    private float CalculateBob()
    {
        if (!_isWalking)
        {
            return 0f;
        }

        float phase = (Time.time * _bobRate) + (_motor.LaneOffset * _bobPhasePerUnit);

        return Mathf.Abs(Mathf.Sin(phase)) * _bobHeight;
    }

    private void ApplyCargo()
    {
        _cargo.gameObject.SetActive(_carrier.IsCarrying);
        float hop = 0f;

        if (_popElapsed < _popSeconds)
        {
            _popElapsed += Time.deltaTime;
            hop = Mathf.Sin(Mathf.PI * Mathf.Clamp01(_popElapsed / _popSeconds));
        }

        _cargo.transform.localPosition = new Vector3(0f, hop * _popHeight, 0f);
        _cargo.transform.localScale = _cargoScale * (1f + (0.3f * hop));
    }

    // 먼지는 떠난 자리의 발밑에 남아 퍼지며 사라진다.
    private void ApplyDust(float direction)
    {
        _dust.enabled = _dustElapsed < _dustSeconds;

        if (!_dust.enabled)
        {
            return;
        }

        _dustElapsed += Time.deltaTime;
        float ratio = Mathf.Clamp01(_dustElapsed / _dustSeconds);
        Vector3 offset = new(-direction * DustForwardOffset, _shadowPosition.y, 0f);
        _dust.transform.position = _dustStart + offset;
        _dust.transform.localScale = _dustScale * (1f + ratio);
        Color color = _dustColor;
        color.a *= 1f - ratio;
        _dust.color = color;
    }

    private IEnumerator GlowRoutine()
    {
        Color color = _glow.color;
        _glow.gameObject.SetActive(true);

        for (float elapsed = 0f; elapsed < GlowSeconds; elapsed += Time.unscaledDeltaTime)
        {
            float ratio = elapsed / GlowSeconds;
            color.a = GlowAlpha * (1f - ratio);
            _glow.color = color;
            _glow.transform.localScale = _glowScale * (1f + (GlowGrowth * ratio));
            yield return null;
        }

        _glow.gameObject.SetActive(false);
    }
}
