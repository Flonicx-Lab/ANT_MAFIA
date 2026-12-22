using UnityEngine;

// 짐 든 개미를 처음 누를 때까지 손 표시와 안내 문구를 보여 준다.
public class FirstClickHint : MonoBehaviour
{
    [SerializeField] private RunDirector _director;
    [SerializeField] private Transform _marker;
    [SerializeField] private GameObject _label;
    [SerializeField] private Vector3 _markerOffset = new(0f, 1.3f, 0f);

    private CargoCarrier _carrier;

    private void OnEnable()
    {
        _director.CargoLoaded += OnCargoLoaded;
        _director.CargoAssisted += OnCargoAssisted;
        SetVisible(false);
    }

    private void LateUpdate()
    {
        // 카드 화면 제목 뒤로 안내가 겹치지 않게 지운다. 가리키던 개미가 이미 없어도 글자는 남아 있을 수 있다.
        if (_director.IsChoosingCard)
        {
            _carrier = null;
            SetVisible(false);
            return;
        }

        if (_carrier == null)
        {
            return;
        }

        // 가리키던 짐이 정산되면 다음에 짐을 든 개미를 기다린다.
        if (!_carrier.IsCarrying)
        {
            _carrier = null;
            SetVisible(false);
            return;
        }

        _marker.position = _carrier.transform.position + _markerOffset;
    }

    private void OnDisable()
    {
        _director.CargoLoaded -= OnCargoLoaded;
        _director.CargoAssisted -= OnCargoAssisted;
    }

    // 자동 지휘가 열린 뒤에는 누르라고 안내하지 않는다.
    private void OnCargoLoaded(CargoCarrier carrier)
    {
        if (_carrier != null || AutoCommand.IsUnlocked(_director.StageIndex))
        {
            return;
        }

        _carrier = carrier;
        _marker.position = carrier.transform.position + _markerOffset;
        SetVisible(true);
    }

    private void OnCargoAssisted(CargoCarrier carrier)
    {
        SetVisible(false);
        enabled = false;
    }

    private void SetVisible(bool isVisible)
    {
        _marker.gameObject.SetActive(isVisible);
        _label.SetActive(isVisible);
    }
}
