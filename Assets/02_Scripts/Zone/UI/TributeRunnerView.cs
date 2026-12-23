using UnityEngine;

// 상납할 때가 되면 차지한 구역마다 개미 한 마리가 돈 봉투를 물고 구멍까지 나른다.
public class TributeRunnerView : MonoBehaviour
{
    private const float RunSeconds = 4f; // 엔진이 금고에 넣는 순간에 맞춰 구멍에 닿는다
    private const int RunnerOrder = 400; // 땅 앞 가장자리를 걸어 장물보다 앞이다
    private static readonly Vector3 s_envelopeOffset = new(0.45f, 0.35f, 0f);

    [SerializeField] private GameObject _antPrefab;
    [SerializeField] private SpriteRenderer _envelopePrefab;
    [SerializeField] private HoleView _hole;
    [SerializeField] private Transform[] _starts; // 차지하는 구역 순서다

    private ExtraAnt[] _runners;
    private HeistManager _heist;

    public void Begin(HeistManager heist)
    {
        _heist = heist;
        _runners ??= new ExtraAnt[_starts.Length];

        for (int i = 0; i < _runners.Length; i++)
        {
            Remove(i);
        }
    }

    // 자리를 남은 시간으로만 정한다. 판이 멈추면 개미도 그 자리에 선다.
    public void Follow()
    {
        float progress = 1f - ((float)_heist.Money.Safe.SecondsToTribute / RunSeconds);

        for (int i = 0; i < _runners.Length; i++)
        {
            if (progress <= 0f || _heist.IsFinished || i >= _heist.Zone.StageIndex)
            {
                // 봉투를 문 개미가 구멍에 닿아 사라지는 때다.
                if (_runners[i] != null && !_heist.IsFinished)
                {
                    SoundPlayer.Instance.Play(SoundCue.Deliver);
                }

                Remove(i);
                continue;
            }

            Vector2 start = _starts[i].position;

            // 달리는 도중에 차지한 구역은 길 가운데서 튀어나오지 않게 다음 차례부터 보낸다.
            if (_runners[i] == null && progress < 0.1f)
            {
                _runners[i] = Spawn(start);
            }

            _runners[i]?.WalkTo(Vector2.Lerp(start, _hole.HeadPoint, progress));
        }
    }

    private ExtraAnt Spawn(Vector2 position)
    {
        ExtraAnt runner = new(_antPrefab, position, transform);
        runner.SetOrder(RunnerOrder);
        SpriteRenderer envelope = Instantiate(_envelopePrefab, runner.Transform);
        envelope.transform.localPosition = s_envelopeOffset;

        return runner;
    }

    private void Remove(int index)
    {
        _runners[index]?.Remove();
        _runners[index] = null;
    }
}
