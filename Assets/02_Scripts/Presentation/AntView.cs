using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// 개미의 종류별 그림, 운반끈, 방향, 짐, 앞뒤 겹침, 강화 반짝임을 화면에 맞춘다.
public class AntView : MonoBehaviour
{
    private const float SortingOrdersPerUnit = 100f;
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

    private Coroutine _glowRoutine;
    private Vector3 _glowScale;

    private void Awake()
    {
        _glowScale = _glow.transform.localScale;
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
        _facing.localScale = new Vector3(_motor.IsFacingLeft ? -1f : 1f, 1f, 1f);
        _cargo.gameObject.SetActive(_carrier.IsCarrying);
        _sortingGroup.sortingOrder = Mathf.RoundToInt(-transform.position.y * SortingOrdersPerUnit);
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
        _cargo.transform.localScale = new Vector3(scale, scale, 1f);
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
