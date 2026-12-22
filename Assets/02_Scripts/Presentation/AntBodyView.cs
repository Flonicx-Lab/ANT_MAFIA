using UnityEngine;

// 부품으로 조립한 개미 몸의 자세를 잡는다. 발은 바닥에 둔 채 머리, 가슴, 배를 움직인다.
public class AntBodyView : MonoBehaviour
{
    private const float RamEndRatio = 0.15f;
    private const float TearStartRatio = 0.85f;
    private const float PullCycles = 2.5f;
    private const float FollowLag = 0.8f;
    private const float BobHeight = 0.035f;
    private const float BobsPerSecond = 5f;
    private const float MoveSpeed = 1.2f;
    private const float TurnSpeed = 120f;

    [SerializeField] private Transform _head;
    [SerializeField] private Transform _thorax;
    [SerializeField] private Transform _abdomen;
    [SerializeField] private SpriteRenderer _headArt;
    [SerializeField] private Sprite _closedHead;
    [SerializeField] private Sprite _openHead;
    [SerializeField] private GameObject _piece;
    [SerializeField] private Transform[] _legs; // 원점이 발바닥이다
    [SerializeField] private Vector2[] _hips; // 다리와 같은 순서의, 서 있을 때 다리 윗끝

    private Vector3[] _legScales;
    private Quaternion[] _legRotations;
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

    private void Awake()
    {
        _headHome = _head.localPosition;
        _thoraxHome = _thorax.localPosition;
        _abdomenHome = _abdomen.localPosition;
        _legScales = System.Array.ConvertAll(_legs, leg => leg.localScale);
        _legRotations = System.Array.ConvertAll(_legs, leg => leg.localRotation);
    }

    public void Stand()
    {
        _headGoal = _thoraxGoal = _abdomenGoal = Vector2.zero;
        _angleGoal = 0f;
    }

    public void Walk()
    {
        float lift = Mathf.Abs(Mathf.Sin(Time.time * BobsPerSecond * Mathf.PI)) * BobHeight;
        _headGoal = _thoraxGoal = _abdomenGoal = Vector2.up * lift;
        _angleGoal = 0f;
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

    // 당기는 방향이 바뀔 때마다 1씩 커진다. 당기기 전과 뒤에는 0이다.
    public int CountPullTurns(float progress)
    {
        bool isPulling = progress >= RamEndRatio && progress < TearStartRatio;

        return isPulling ? Mathf.FloorToInt((CalculatePullPhase(progress) / Mathf.PI) + 0.5f) : 0;
    }

    public void SetMouthOpen(bool isOpen) => _headArt.sprite = isOpen ? _openHead : _closedHead;

    public void SetPieceShown(bool isShown) => _piece.SetActive(isShown);

    public void Advance(float deltaSeconds)
    {
        float step = MoveSpeed * deltaSeconds;
        _headOffset = Vector2.MoveTowards(_headOffset, _headGoal, step);
        _thoraxOffset = Vector2.MoveTowards(_thoraxOffset, _thoraxGoal, step);
        _abdomenOffset = Vector2.MoveTowards(_abdomenOffset, _abdomenGoal, step);
        _angle = Mathf.MoveTowards(_angle, _angleGoal, TurnSpeed * deltaSeconds);
        _head.localPosition = _headHome + _headOffset;
        _head.localRotation = Quaternion.Euler(0f, 0f, _angle);
        _thorax.localPosition = _thoraxHome + _thoraxOffset;
        _abdomen.localPosition = _abdomenHome + _abdomenOffset;

        for (int i = 0; i < _legs.Length; i++)
        {
            StretchLeg(i);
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

    // 발은 그대로 두고 윗끝만 몸을 따라가게 다리를 돌리고 늘인다.
    private void StretchLeg(int index)
    {
        Vector2 rest = _hips[index] - (Vector2)_legs[index].localPosition;
        Vector2 moved = rest + _thoraxOffset;
        _legs[index].localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(rest, moved)) * _legRotations[index];
        _legs[index].localScale = _legScales[index] * (moved.magnitude / rest.magnitude);
    }
}
