using UnityEngine;

// 통째로 훔친 적이 있는 장물을 종류마다 선반 한 칸에 하나씩 놓는다.
public class TrophyShelfView : MonoBehaviour
{
    private const float PopSeconds = 0.35f;
    private const float PopRatio = 0.5f;

    public const string Tip = "전리품이다. 손대지 마라.";

    [SerializeField] private PassageView _passage;
    [SerializeField] private ClickArea _area; // 전시대 전체다
    [SerializeField] private Transform _top; // 풍선이 뜨는 곳이다
    [SerializeField] private Transform[] _trophies; // LootKind 순서다. 원점이 칸 바닥에 닿는 곳이다

    private float[] _ages;
    private HeistManager _heist;

    public bool HasTrophy { get; private set; }
    public ClickArea Area => _area;
    public Transform Top => _top;

    public void Begin(HeistManager heist)
    {
        _heist = heist;
        HasTrophy = false;
        _ages = new float[_trophies.Length];

        for (int i = 0; i < _trophies.Length; i++)
        {
            bool isStolen = heist.Lift.HasLifted((LootKind)i);
            _trophies[i].gameObject.SetActive(isStolen);
            _trophies[i].localScale = Vector3.one;
            _ages[i] = PopSeconds;
            HasTrophy |= isStolen;
        }
    }

    // 구멍에 들어간 장물을 통로에 넘긴 뒤 부른다. 받침에 닿아야 선반에 놓인다.
    public void Follow(float deltaSeconds)
    {
        for (int i = 0; i < _trophies.Length; i++)
        {
            if (!_trophies[i].gameObject.activeSelf)
            {
                TryPlace(i);
                continue;
            }

            if (_ages[i] < PopSeconds)
            {
                _ages[i] += deltaSeconds;
                float progress = Mathf.Clamp01(_ages[i] / PopSeconds);
                _trophies[i].localScale = Vector3.one * (1f + (PopRatio * Mathf.Sin(progress * Mathf.PI)));
            }
        }
    }

    private void TryPlace(int index)
    {
        var kind = (LootKind)index;

        if (_heist.Lift.HasLifted(kind) && !_passage.IsDropping(kind))
        {
            _trophies[index].gameObject.SetActive(true);
            _ages[index] = 0f;
            HasTrophy = true;
        }
    }
}
