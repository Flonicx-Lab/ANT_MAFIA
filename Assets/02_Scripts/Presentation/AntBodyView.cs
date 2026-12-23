using UnityEngine;

// 부품으로 조립한 개미 몸의 자세를 잡는다. 발은 바닥에 둔 채 머리, 가슴, 배를 움직인다.
public class AntBodyView : MonoBehaviour
{
    private const float RamEndRatio = 0.15f;
    private const float TearStartRatio = 0.85f;
    private const float PullCycles = 2.5f;
    private const float FollowLag = 0.8f;
    private const float BobHeight = 0.03f;
    private const float CrouchDepth = 0.05f;
    private const float FootLift = 0.06f;
    private const float ShortStep = 0.16f;
    private const float LongStep = 0.28f;
    private const float LongStepSpeed = 5f;
    private const float SettleSpeed = 1.5f;
    private const float PieceSway = 9f;
    private const float PoseSeconds = 0.045f;
    private const float TrailSeconds = 0.12f;
    private const float TrailRatio = 0.03f; // 빨라지거나 느려질 때 몸이 처지는 정도다
    private const float LongestTrail = 0.1f;
    private const float TrailDegrees = 70f;
    private const float LongestReach = 0.2f; // 발이 이보다 멀어지면 다리가 찢어져 보인다
    private const float PieceGrowSeconds = 0.14f;
    private const float PieceStartSize = 0.5f;
    private const float TurnSpeed = 120f;
    private const float BowTurnSpeed = 320f;
    private const float StartleSeconds = 0.28f;
    private const float StartleDegrees = 12f;
    private const float StaggerSeconds = 0.3f;
    private const float StaggerDegrees = 20f;
    private const float StaggerDistance = 0.06f;
    private const float TuckReach = 0.5f; // 다 접으면 발이 다리 길이의 이만큼 몸 쪽으로 붙는다
    private static readonly Color s_holeColor = new(0.07f, 0.03f, 0.03f);

    [SerializeField] private Transform _head;
    [SerializeField] private Transform _thorax;
    [SerializeField] private Transform _abdomen;
    [SerializeField] private SpriteRenderer _headArt;
    [SerializeField] private Sprite _closedHead;
    [SerializeField] private Sprite _openHead;
    [SerializeField] private GameObject _piece;
    [SerializeField] private GameObject[] _extraPieces; // 한 번에 여러 조각을 무는 개미만 둔다
    [SerializeField] private Transform[] _legs; // 원점이 발바닥이다
    [SerializeField] private Vector2[] _hips; // 다리와 같은 순서의, 서 있을 때 다리 윗끝
    [SerializeField] private GameObject _shadow; // 하늘에 오르는 개미만 연결한다

    private Vector3[] _legScales;
    private Quaternion[] _legRotations;
    private Vector2[] _footHomes;
    private Vector2[] _footOffsets;
    private Vector2[] _swingStarts;
    private float[] _footLifts;
    private int _swingGroup;
    private float _stepRatio;
    private Vector2 _headHome;
    private Vector2 _thoraxHome;
    private Vector2 _abdomenHome;
    private Vector2 _headOffset;
    private Vector2 _thoraxOffset;
    private Vector2 _abdomenOffset;
    private Vector2 _headGoal;
    private Vector2 _thoraxGoal;
    private Vector2 _abdomenGoal;
    private float _angle;
    private float _angleGoal;
    private float _turnSpeed = TurnSpeed;
    private float _tuckRatio;
    private Vector2 _headVelocity;
    private Vector2 _thoraxVelocity;
    private Vector2 _abdomenVelocity;
    private Vector2 _trailedVelocity;
    private Vector2 _trailAcceleration;
    private SpriteRenderer[] _renderers;
    private Color[] _colors;
    private Vector3 _pieceScale;
    private float _pieceRatio = 1f;
    private float _startleSeconds;
    private float _staggerSeconds;

    // 걸음의 길이와 숨 쉬는 빠르기다. 개미마다 조금씩 다르게 둔다.
    public float Rhythm { get; set; } = 1f;

    // 급소를 물어 뜯은 덩어리의 크기다. 보통 조각이 1이다.
    public float LuckSize { get; set; } = 1f;

    // 0과 2 사이를 돈다. 1마다 한 걸음이다.
    public float StepPhase => _stepRatio + _swingGroup;

    public bool IsMouthOpen => _headArt.sprite == _openHead;

    private void Awake()
    {
        _headHome = _head.localPosition;
        _thoraxHome = _thorax.localPosition;
        _abdomenHome = _abdomen.localPosition;
        _legScales = System.Array.ConvertAll(_legs, leg => leg.localScale);
        _legRotations = System.Array.ConvertAll(_legs, leg => leg.localRotation);
        _footHomes = System.Array.ConvertAll(_legs, leg => (Vector2)leg.localPosition);
        _footOffsets = new Vector2[_legs.Length];
        _swingStarts = new Vector2[_legs.Length];
        _footLifts = new float[_legs.Length];
        _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        _colors = System.Array.ConvertAll(_renderers, part => part.color);
        _pieceScale = _piece.transform.localScale;
    }

    public void Stand()
    {
        _headGoal = _thoraxGoal = _abdomenGoal = Vector2.zero;
        _angleGoal = 0f;
        _turnSpeed = TurnSpeed;
    }

    public void Walk()
    {
        float lift = Mathf.Sin(_stepRatio * Mathf.PI) * BobHeight;
        _headGoal = _thoraxGoal = _abdomenGoal = Vector2.up * lift;
        _angleGoal = 0f;
    }

    // 받친 것을 밀어 올린다. 0이면 웅크리고 1이면 다리를 편다.
    public void Heave(float ratio)
    {
        _headGoal = _thoraxGoal = _abdomenGoal = Vector2.up * Mathf.Lerp(-CrouchDepth, BobHeight, ratio);
        _angleGoal = 0f;
    }

    // 함께 걸을 개미들이 같은 발부터 내딛게 걸음을 처음으로 돌린다.
    public void AlignSteps()
    {
        _stepRatio = 0f;
        _swingGroup = 0;
        System.Array.Copy(_footOffsets, _swingStarts, _footOffsets.Length);
    }

    public void Bow()
    {
        _headGoal = new Vector2(0.05f, -0.1f);
        _thoraxGoal = new Vector2(0.03f, -0.04f);
        _abdomenGoal = new Vector2(0.01f, 0.02f);
        _angleGoal = -28f;
        _turnSpeed = BowTurnSpeed;
    }

    // 곁에 무거운 것이 떨어져 움찔한다. 가던 길과 빠르기는 바뀌지 않는다.
    public void Startle() => _startleSeconds = StartleSeconds;

    // 큰 덩어리의 무게에 몸이 쏠린다.
    public void Stagger() => _staggerSeconds = StaggerSeconds;

    // 서서 기다리는 동안 더듬이가 달린 머리와 배를 조금씩 움직인다.
    public void Idle(float time)
    {
        time *= Rhythm;
        float sway = Mathf.Sin(time * 5f);
        _headGoal = new Vector2(0f, sway * 0.012f);
        _abdomenGoal = new Vector2(0f, Mathf.Sin(time * 3f) * 0.018f);
        _angleGoal = sway * 7f;
    }

    // 몸이 좌우로 뒤집혀도 딛고 있던 발의 자리를 지킨다.
    public void Turn()
    {
        for (int i = 0; i < _legs.Length; i++)
        {
            _footOffsets[i].x = -_footOffsets[i].x;
            _swingStarts[i].x = -_swingStarts[i].x;
        }

        _trailedVelocity.x = -_trailedVelocity.x;
        _trailAcceleration.x = -_trailAcceleration.x;
    }

    // 앞은 입을 벌려 머리를 박고, 가운데는 다문 채 당기고, 끝은 젖혀 뜯는다.
    public void Bite(float progress)
    {
        SetMouthOpen(progress < RamEndRatio);

        if (progress < RamEndRatio)
        {
            Ram(progress / RamEndRatio);
        }
        else if (progress < TearStartRatio)
        {
            Pull(CalculatePullPhase(progress));
        }
        else
        {
            Tear((progress - TearStartRatio) / (1f - TearStartRatio));
        }
    }

    // 박는 동안 1까지 밀고, 당기고 뜯는 동안 -1까지 끌어온다.
    public static float CalculateBitePush(float progress)
    {
        if (progress < RamEndRatio)
        {
            return Mathf.Sin(progress / RamEndRatio * Mathf.PI * 0.5f);
        }

        return progress < TearStartRatio ? (Mathf.Sin(CalculatePullPhase(progress)) - 1f) * 0.5f : -1f;
    }

    // 당기는 방향이 바뀔 때마다 1씩 커진다. 당기기 전과 뒤에는 0이다.
    public int CountPullTurns(float progress)
    {
        bool isPulling = progress >= RamEndRatio && progress < TearStartRatio;

        return isPulling ? Mathf.FloorToInt((CalculatePullPhase(progress) / Mathf.PI) + 0.5f) : 0;
    }

    public void SetMouthOpen(bool isOpen) => _headArt.sprite = isOpen ? _openHead : _closedHead;

    // 어느 장물에서 뜯었는지에 따라 무는 조각이 다르다.
    public void SetPieceArt(Sprite art)
    {
        _piece.GetComponent<SpriteRenderer>().sprite = art;

        foreach (GameObject piece in _extraPieces)
        {
            piece.GetComponent<SpriteRenderer>().sprite = art;
        }
    }

    // 1이면 구멍 속 어둠에 묻히고 0이면 제 색이다.
    // 여기서 maskInteraction을 바꾸면 부품이 다른 부품의 그림으로 그려진다.
    public void Shade(float ratio)
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            Color dark = s_holeColor;
            dark.a = _colors[i].a;
            _renderers[i].color = Color.Lerp(_colors[i], dark, ratio);
        }
    }

    // 몸에 붙은 물건의 제 색을 바꾼다. 색을 직접 바꾸면 Shade가 처음 색으로 되돌린다.
    public void Dye(SpriteRenderer part, Color color)
    {
        _colors[System.Array.IndexOf(_renderers, part)] = color;
        part.color = color;
    }

    public void ShowShadow(bool isShown) => _shadow.SetActive(isShown);

    // 가진 그림보다 많이 물었으면 가진 만큼만 보인다.
    public void ShowPieces(int count)
    {
        // 막 뜯은 조각은 입에서 부풀듯 나타난다.
        _pieceRatio = count > 0 && !_piece.activeSelf ? 0f : _pieceRatio;
        _piece.SetActive(count > 0);

        for (int i = 0; i < _extraPieces.Length; i++)
        {
            _extraPieces[i].SetActive(count > i + 1);
        }
    }

    // 나는 동안 다리를 접는다. 0이면 딛고 1이면 다 접는다.
    public void TuckLegs(float ratio) => _tuckRatio = ratio;

    // 이번에 몸이 나아간 만큼만 다리를 움직인다. 걸음을 시간으로 돌리면 발이 미끄러진다.
    public void Advance(float deltaSeconds, Vector2 movement)
    {
        if (movement.sqrMagnitude > 0.000001f)
        {
            StepLegs(movement, movement.magnitude / deltaSeconds);
        }
        else
        {
            SettleLegs(SettleSpeed * deltaSeconds);
        }

        if (deltaSeconds > 0f)
        {
            Trail(movement / deltaSeconds, deltaSeconds);
            Jolt(deltaSeconds);
            Settle(ref _headOffset, _headGoal, ref _headVelocity, deltaSeconds);
            Settle(ref _thoraxOffset, _thoraxGoal, ref _thoraxVelocity, deltaSeconds);
            Settle(ref _abdomenOffset, _abdomenGoal, ref _abdomenVelocity, deltaSeconds);
        }

        _angle = Mathf.MoveTowards(_angle, _angleGoal, _turnSpeed * deltaSeconds);
        _head.localPosition = _headHome + _headOffset;
        _head.localRotation = Quaternion.Euler(0f, 0f, _angle);
        _thorax.localPosition = _thoraxHome + _thoraxOffset;
        _abdomen.localPosition = _abdomenHome + _abdomenOffset;

        float sway = Mathf.Sin((_stepRatio + _swingGroup) * Mathf.PI) * PieceSway;
        _piece.transform.localRotation = Quaternion.Euler(0f, 0f, sway);
        _pieceRatio = Mathf.MoveTowards(_pieceRatio, 1f, deltaSeconds / PieceGrowSeconds);
        float growth = Mathf.Lerp(PieceStartSize, 1f, Mathf.SmoothStep(0f, 1f, _pieceRatio));
        _piece.transform.localScale = _pieceScale * (LuckSize * growth);

        for (int i = 0; i < _legs.Length; i++)
        {
            StretchLeg(i);
        }
    }

    private static void Settle(ref Vector2 offset, Vector2 goal, ref Vector2 velocity, float deltaSeconds)
    {
        offset = Vector2.SmoothDamp(offset, goal, ref velocity, PoseSeconds, Mathf.Infinity, deltaSeconds);
    }

    // 출발하면 배가 뒤에 남고 멈추면 앞으로 쏠렸다 돌아온다. 가슴은 다리의 윗끝이라 조금만 처진다.
    private void Trail(Vector2 velocity, float deltaSeconds)
    {
        _trailedVelocity = Vector2.SmoothDamp(
            _trailedVelocity, velocity, ref _trailAcceleration, TrailSeconds, Mathf.Infinity, deltaSeconds);
        var trail = Vector2.ClampMagnitude((_trailedVelocity - velocity) * TrailRatio, LongestTrail);
        _abdomenGoal += trail;
        _thoraxGoal += trail * 0.3f;
        _headGoal -= trail * 0.3f;
        _angleGoal += trail.x * TrailDegrees;
    }

    // 움찔하면 웅크렸다 펴고, 휘청하면 짐에 끌려 앞으로 쏠렸다 돌아온다.
    private void Jolt(float deltaSeconds)
    {
        float startle = Mathf.Sin(_startleSeconds / StartleSeconds * Mathf.PI);
        float stagger = Mathf.Sin(_staggerSeconds / StaggerSeconds * Mathf.PI);
        _startleSeconds = Mathf.Max(0f, _startleSeconds - deltaSeconds);
        _staggerSeconds = Mathf.Max(0f, _staggerSeconds - deltaSeconds);
        Vector2 shift = new(StaggerDistance * stagger, -CrouchDepth * Mathf.Max(startle, stagger));
        _headGoal += shift;
        _thoraxGoal += shift;
        _abdomenGoal += shift;
        _angleGoal += (StartleDegrees * startle) - (StaggerDegrees * stagger);
    }

    // 다리 순서는 뒤쪽 셋, 앞쪽 셋이다. 이웃하고 마주 보는 다리가 서로 다른 조가 된다.
    private static int FindGroup(int index) => ((index % 3) + (index / 3)) % 2;

    private void StepLegs(Vector2 movement, float speed)
    {
        float stepLength = Mathf.Lerp(ShortStep, LongStep, speed / LongStepSpeed) * Rhythm;
        Vector2 direction = movement.normalized;
        float remaining = movement.magnitude;

        while (remaining > 0.0001f)
        {
            float part = Mathf.Min(remaining, (1f - _stepRatio) * stepLength);
            remaining -= part;
            _stepRatio += part / stepLength;
            MoveFeet(direction * part, direction * (stepLength * 0.5f));

            if (_stepRatio > 0.999f)
            {
                _stepRatio = 0f;
                _swingGroup = 1 - _swingGroup;
                System.Array.Copy(_footOffsets, _swingStarts, _footOffsets.Length);
            }
        }
    }

    // 디딘 발은 몸이 나아간 만큼 뒤로 남고, 든 발은 앞으로 옮긴다.
    private void MoveFeet(Vector2 movement, Vector2 landing)
    {
        for (int i = 0; i < _legs.Length; i++)
        {
            bool isSwinging = FindGroup(i) == _swingGroup;
            _footOffsets[i] = isSwinging
                ? Vector2.Lerp(_swingStarts[i], landing, Mathf.SmoothStep(0f, 1f, _stepRatio))
                : _footOffsets[i] - movement;
            _footOffsets[i] = Vector2.ClampMagnitude(_footOffsets[i], LongestReach);
            _footLifts[i] = isSwinging ? Mathf.Sin(_stepRatio * Mathf.PI) * FootLift : 0f;
        }
    }

    private void SettleLegs(float step)
    {
        _stepRatio = 0f;

        for (int i = 0; i < _legs.Length; i++)
        {
            _footOffsets[i] = Vector2.MoveTowards(_footOffsets[i], Vector2.zero, step);
            _footLifts[i] = Mathf.MoveTowards(_footLifts[i], 0f, step);
            _swingStarts[i] = _footOffsets[i];
        }
    }

    private static float CalculatePullPhase(float progress)
    {
        return (progress - RamEndRatio) / (TearStartRatio - RamEndRatio) * PullCycles * Mathf.PI * 2f;
    }

    private static Vector2 CalculatePullOffset(float phase)
    {
        return new Vector2((Mathf.Sin(phase) - 1f) * 0.05f, Mathf.Abs(Mathf.Sin(phase)) * 0.02f);
    }

    private void Ram(float ratio)
    {
        float reach = Mathf.Sin(ratio * Mathf.PI * 0.5f);
        _headGoal = new Vector2(0.09f, -0.04f) * reach;
        _thoraxGoal = _headGoal * 0.6f;
        _abdomenGoal = _headGoal * 0.3f;
        _angleGoal = -10f * ratio;
    }

    // 가슴과 배는 머리를 조금 늦게 따라간다.
    private void Pull(float phase)
    {
        _headGoal = CalculatePullOffset(phase);
        _thoraxGoal = CalculatePullOffset(phase - FollowLag) * 0.8f;
        _abdomenGoal = CalculatePullOffset(phase - (FollowLag * 2f)) * 0.65f;
        _angleGoal = Mathf.Sin(phase) * 8f;
    }

    private void Tear(float ratio)
    {
        _headGoal = new Vector2(-0.17f, 0.08f) * (ratio * ratio);
        _thoraxGoal = _headGoal * 0.75f;
        _abdomenGoal = _headGoal * 0.45f;
        _angleGoal = 18f * ratio;
    }

    // 발은 딛는 자리에 두고 윗끝만 몸을 따라가게 다리를 돌리고 늘인다.
    private void StretchLeg(int index)
    {
        Vector2 foot = _footHomes[index] + _footOffsets[index] + (Vector2.up * _footLifts[index]);
        foot = Vector2.Lerp(foot, _hips[index], _tuckRatio * TuckReach);
        Vector2 rest = _hips[index] - _footHomes[index];
        Vector2 moved = _hips[index] + _thoraxOffset - foot;
        _legs[index].localPosition = foot;
        _legs[index].localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(rest, moved)) * _legRotations[index];
        _legs[index].localScale = _legScales[index] * (moved.magnitude / rest.magnitude);
    }
}
