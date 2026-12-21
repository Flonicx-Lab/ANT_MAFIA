using UnityEngine;
using UnityEngine.Rendering;

// 개미의 방향, 짐, 앞뒤 겹침을 화면에 맞춘다.
public class AntView : MonoBehaviour
{
    private const float SortingOrdersPerUnit = 100f;

    [SerializeField] private AntMotor _motor;
    [SerializeField] private CargoCarrier _carrier;
    [SerializeField] private Transform _facing; // 그림은 오른쪽을 보고 그린다
    [SerializeField] private GameObject _cargo;
    [SerializeField] private SortingGroup _sortingGroup;

    private void LateUpdate()
    {
        _facing.localScale = new Vector3(_motor.IsFacingLeft ? -1f : 1f, 1f, 1f);
        _cargo.SetActive(_carrier.IsCarrying);
        _sortingGroup.sortingOrder = Mathf.RoundToInt(-transform.position.y * SortingOrdersPerUnit);
    }
}
