using UnityEngine;
using UnityEngine.Rendering;

// 개미의 종류별 그림, 운반끈, 방향, 짐, 앞뒤 겹침을 화면에 맞춘다.
public class AntView : MonoBehaviour
{
    private const float SortingOrdersPerUnit = 100f;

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

    public void SetCargoSprite(Sprite sprite, float scale)
    {
        _cargo.sprite = sprite;
        _cargo.transform.localScale = new Vector3(scale, scale, 1f);
    }
}
