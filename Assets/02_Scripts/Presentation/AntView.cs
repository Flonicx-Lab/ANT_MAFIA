using UnityEngine;
using UnityEngine.Rendering;

// 개미의 종류별 그림, 방향, 짐, 앞뒤 겹침을 화면에 맞춘다.
public class AntView : MonoBehaviour
{
    private const float SortingOrdersPerUnit = 100f;

    [SerializeField] private AntMotor _motor;
    [SerializeField] private CargoCarrier _carrier;
    [SerializeField] private Transform _facing; // 그림은 오른쪽을 보고 그린다
    [SerializeField] private GameObject _cargo;
    [SerializeField] private SortingGroup _sortingGroup;
    [SerializeField] private SpriteRenderer _body;
    [SerializeField] private Sprite _carrierSprite;
    [SerializeField] private Sprite _soldierSprite;

    // 종류는 만든 쪽이 Instantiate 직후에 넘기므로 Awake가 아니라 Start에서 읽는다.
    private void Start()
    {
        _body.sprite = _carrier.Kind == AntKind.Soldier ? _soldierSprite : _carrierSprite;
    }

    private void LateUpdate()
    {
        _facing.localScale = new Vector3(_motor.IsFacingLeft ? -1f : 1f, 1f, 1f);
        _cargo.SetActive(_carrier.IsCarrying);
        _sortingGroup.sortingOrder = Mathf.RoundToInt(-transform.position.y * SortingOrdersPerUnit);
    }
}
