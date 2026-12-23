using System.Collections.Generic;
using UnityEngine;

// 개미 한 마리가 진화할 때 훔친 장물을 몸에 걸치고, 걸친 채 일하는 모습을 보인다.
public class AntEvolutionView : MonoBehaviour
{
    private const float LongestSeconds = 1f;
    private const float LongestTimeRatio = 0.45f; // 다음 일까지 남은 시간에서 걸치는 데 쓰는 몫이다
    private const float WearTimeRatio = 0.6f; // 다 걸친 뒤 남은 시간에는 발을 구른다
    private const float PieceTimeRatio = 0.5f; // 나머지 시간만큼 조각마다 늦게 출발한다
    private const float BowTimeRatio = 0.35f;
    private const int StompCount = 2;
    private const float TossHeight = 0.18f;
    private const float StartSize = 0.45f;
    private const float GrowSpeed = 1.5f;

    [SerializeField] private AntBodyView _body;
    [SerializeField] private Transform _mouth; // 문 조각의 자리다. 장물을 여기서 꺼내 걸친다
    [SerializeField] private WornLoot[] _wornLoots; // AntEvolution의 None 다음 순서다
    [SerializeField] private SpriteRenderer _jaw;
    [SerializeField] private Sprite _closedJaw;
    [SerializeField] private Sprite _openJaw;
    [SerializeField] private float _merchantSize = 1.3f;

    private Vector3[] _homes;
    private Vector3[] _sizes;
    private AntEvolution _shown;
    private float _wornSeconds;
    private float _duration;

    // 장사 개미는 함께 들 때 몸이 커진다.
    public float SizeRatio { get; private set; } = 1f;

    // 화면에서 장물을 걸친 진화다. 엔진보다 조각을 놓는 만큼 늦다.
    public AntEvolution Shown => _shown;

    // 걸치는 동안에는 구멍 옆에 선다.
    public bool IsPuttingOn => _wornSeconds < _duration;

    private IReadOnlyList<SpriteRenderer> Pieces => _wornLoots[(int)_shown - 1].Pieces;

    // 이어 연 판의 개미는 처음부터 걸치고 있다.
    public void Restore(AntEvolution evolution) => Show(evolution, 0f);

    public void PutOn(AntEvolution evolution, double remainingSeconds)
    {
        // 매 프레임 불려도 새로 걸칠 때만 소리를 낸다.
        if (evolution != _shown && evolution != AntEvolution.None)
        {
            SoundPlayer.Instance.PlayQuietly(SoundCue.Crew);
        }

        Show(evolution, Mathf.Min(LongestSeconds, (float)remainingSeconds * LongestTimeRatio));
    }

    // 고개를 숙여 장물을 꺼내고, 걸친 뒤 발을 두 번 구른다.
    public void Pose()
    {
        if (_wornSeconds < _duration * BowTimeRatio)
        {
            _body.Bow();
            return;
        }

        float stomp = Mathf.InverseLerp(WearTimeRatio, 1f, _wornSeconds / _duration);
        _body.Heave(Mathf.Abs(Mathf.Cos(stomp * StompCount * Mathf.PI)));
    }

    // 몸의 자세가 정해진 뒤에 부른다.
    public void Follow(float deltaSeconds, AntState state)
    {
        if (_shown == AntEvolution.None)
        {
            return;
        }

        if (IsPuttingOn)
        {
            _wornSeconds += deltaSeconds;
            PlacePieces();
        }

        _jaw.sprite = _body.IsMouthOpen ? _openJaw : _closedJaw;
        bool isLifting = _shown == AntEvolution.Merchant && state == AntState.Lifting;
        SizeRatio = Mathf.MoveTowards(SizeRatio, isLifting ? _merchantSize : 1f, GrowSpeed * deltaSeconds);
    }

    private void Show(AntEvolution evolution, float duration)
    {
        if (evolution == _shown || evolution == AntEvolution.None)
        {
            return;
        }

        _shown = evolution;
        _duration = duration;
        _wornSeconds = 0f;
        _homes = new Vector3[Pieces.Count];
        _sizes = new Vector3[Pieces.Count];

        for (int i = 0; i < Pieces.Count; i++)
        {
            _homes[i] = Pieces[i].transform.localPosition;
            _sizes[i] = Pieces[i].transform.localScale;
            Pieces[i].enabled = true;
        }

        PlacePieces();
    }

    // 조각은 입에서 나와 하나씩 제자리에 얹힌다. 제자리는 걷는 몸을 따라 움직인다.
    private void PlacePieces()
    {
        float progress = IsPuttingOn ? Mathf.Clamp01(_wornSeconds / (_duration * WearTimeRatio)) : 1f;

        for (int i = 0; i < Pieces.Count; i++)
        {
            Transform piece = Pieces[i].transform;
            float delay = (1f - PieceTimeRatio) * i / Pieces.Count;
            float ratio = Mathf.SmoothStep(0f, 1f, (progress - delay) / PieceTimeRatio);
            piece.localPosition = _homes[i];
            piece.localScale = _sizes[i] * Mathf.Lerp(StartSize, 1f, ratio);

            if (ratio < 1f)
            {
                Vector3 toss = Vector3.up * (TossHeight * Mathf.Sin(ratio * Mathf.PI));
                piece.position = Vector3.Lerp(_mouth.position, piece.position, ratio) + toss;
            }
        }
    }
}
