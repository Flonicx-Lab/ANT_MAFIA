using UnityEngine;

// 지금 단계에 맞는 본체와 짐 그림을 보여 준다.
public class TargetView : MonoBehaviour
{
    [SerializeField] private RunDirector _runDirector;
    [SerializeField] private Camera _camera;
    [SerializeField] private SpriteRenderer _body;
    [SerializeField] private Sprite[] _bodySprites; // 네 배열 모두 단계 번호 순서다
    [SerializeField] private float[] _bodyScales;
    [SerializeField] private Sprite[] _cargoSprites;
    [SerializeField] private float[] _cargoScales;

    private float _baseCameraSize;

    private void Awake()
    {
        _baseCameraSize = _camera.orthographicSize;
    }

    private void OnEnable()
    {
        _runDirector.RunBegan += Refresh;
        _runDirector.StageChanged += Refresh;
        _runDirector.CargoLoaded += OnRunDirectorCargoLoaded;
    }

    // 본체와 그 자식(박자 원, 이름)이 카메라가 멀어진 만큼 커져야 화면에서 같은 크기로 보인다.
    private void LateUpdate()
    {
        float zoom = _camera.orthographicSize / _baseCameraSize;
        transform.localScale = new Vector3(zoom, zoom, 1f);
    }

    private void OnDisable()
    {
        _runDirector.RunBegan -= Refresh;
        _runDirector.StageChanged -= Refresh;
        _runDirector.CargoLoaded -= OnRunDirectorCargoLoaded;
    }

    private void Refresh()
    {
        int stageIndex = _runDirector.StageIndex;
        float scale = _bodyScales[stageIndex];
        _body.sprite = _bodySprites[stageIndex];
        _body.transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void OnRunDirectorCargoLoaded(CargoCarrier carrier)
    {
        int stageIndex = _runDirector.StageIndex;
        carrier.GetComponent<AntView>().SetCargoSprite(_cargoSprites[stageIndex], _cargoScales[stageIndex]);
    }
}
