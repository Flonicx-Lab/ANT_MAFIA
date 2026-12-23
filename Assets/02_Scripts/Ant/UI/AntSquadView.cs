using UnityEngine;

// 간부와 조원의 목에 조마다 다른 색의 목도리를 둘러, 누가 같은 조인지 보여 준다.
public class AntSquadView : MonoBehaviour
{
    private const float PopSeconds = 0.22f;
    private const float PopRatio = 0.6f;

    [SerializeField] private AntBodyView _body;
    [SerializeField] private AntCapoView _capo;
    [SerializeField] private SpriteRenderer _scarf; // 가슴의 자식이라 몸과 함께 움직인다
    [SerializeField] private Color[] _colors; // 조 번호 순서다

    private Vector3 _scarfScale;
    private CapoSquad _joined;
    private float _age = float.PositiveInfinity;

    // 화면에 목도리를 두르고 있다. 엔진보다 간부가 도는 만큼 늦다.
    public bool IsShown => _scarf.enabled;

    private void Awake()
    {
        _scarfScale = _scarf.transform.localScale;
        _scarf.enabled = false;
    }

    // 간부의 모자와 같은 시계로 세어 함께 나타난다.
    private void Update()
    {
        if (_age >= AntCapoView.HatSeconds + PopSeconds || AudioListener.pause)
        {
            return;
        }

        _age += Time.unscaledDeltaTime;
        _scarf.enabled = _age >= AntCapoView.HatSeconds;
        float pop = Mathf.Sin(Mathf.Clamp01((_age - AntCapoView.HatSeconds) / PopSeconds) * Mathf.PI) * PopRatio;
        _scarf.transform.localScale = _scarfScale * (1f + pop);
    }

    // 이어 연 판의 개미는 처음부터 두르고 있다.
    public void Restore(ColonyAnt ant)
    {
        if (ant.Squad == null)
        {
            return;
        }

        Join(ant.Squad);
        _scarf.enabled = true;

        if (ant.IsCapo)
        {
            _capo.Restore();
        }
    }

    // 엔진에서 조에 들어간 프레임에 승진을 시작한다.
    public void Follow(ColonyAnt ant)
    {
        if (ant.Squad == _joined)
        {
            return;
        }

        Join(ant.Squad);
        _age = 0f;

        if (ant.IsCapo)
        {
            _capo.Promote();
        }
    }

    private void Join(CapoSquad squad)
    {
        _joined = squad;
        _body.Dye(_scarf, _colors[(squad.Number - 1) % _colors.Length]);
    }
}
