using UnityEngine;

// 짐 든 개미를 처음 누를 때까지 손 표시와 안내 문구를 보여 준다.
public class FirstClickHint : MonoBehaviour
{
    [SerializeField] private RunDirector _director;
    [SerializeField] private Transform _marker;
    [SerializeField] private GameObject _label;
    [SerializeField] private Vector3 _markerOffset = new(0f, 1.3f, 0f);

    private CargoCarrier _carrier;
    private bool _isVisible;
    private bool _isMuted;

    private void OnEnable()
    {
        _director.CargoLoaded += OnCargoLoaded;
        _director.CargoAssisted += OnCargoAssisted;
        SetVisible(false);
    }

    private void LateUpdate()
    {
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

    // 더 큰 알림이 떠 있는 동안 손 표시와 문구를 함께 가린다. 풀면 가리기 전 상태로 돌아간다.
    public void SetMuted(bool isMuted)
    {
        _isMuted = isMuted;
        RefreshVisibility();
    }

    private void OnCargoLoaded(CargoCarrier carrier)
    {
        if (_carrier != null)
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
        _isVisible = isVisible;
        RefreshVisibility();
    }

    private void RefreshVisibility()
    {
        bool isShown = _isVisible && !_isMuted;
        _marker.gameObject.SetActive(isShown);
        _label.SetActive(isShown);
    }
}
