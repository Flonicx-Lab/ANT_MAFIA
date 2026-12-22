using UnityEngine;

// 지하 단면과 암시장을 화면의 같은 자리에 두고, 통로와 수취함을 구멍 아래에 맞춘다.
public class UndergroundView : MonoBehaviour
{
    private const float StallEdgeMargin = 1.8f; // 거래소 반폭에 여유를 더한 값
    private const float SectionBleed = 1.005f; // 16:9에서 단면 가장자리에 틈이 생기지 않는다

    [SerializeField] private Camera _camera;
    [SerializeField] private Transform _hole;
    [SerializeField] private Transform[] _screenFixedRoots; // 원점에 있어야 카메라와 함께 커져도 화면 자리가 같다.
    [SerializeField] private SpriteRenderer[] _sectionSprites; // 아래쪽 피벗의 Tiled 스프라이트다.
    [SerializeField] private Transform[] _holeFollowers;
    [SerializeField] private Transform[] _shafts; // 굵기가 구멍과 함께 줄어야 한다.
    [SerializeField] private Transform[] _stallAnchors;
    [SerializeField] private Transform _passage;
    [SerializeField] private float _sectionTopY;

    private float _baseSize;
    private float[] _shaftWidths;

    private void Awake()
    {
        // 줌이 시작되기 전의 크기가 화면 고정의 기준이다.
        _baseSize = _camera.orthographicSize;
        _shaftWidths = new float[_shafts.Length];

        for (int i = 0; i < _shafts.Length; i++)
        {
            _shaftWidths[i] = _shafts[i].localScale.x;
        }
    }

    // CameraZoom이 Update에서 카메라를 키운 뒤에 맞춰야 한 프레임도 밀리지 않는다.
    private void LateUpdate()
    {
        float zoom = _camera.orthographicSize / _baseSize;
        float holeX = _hole.position.x / zoom;
        // 좁은 창에서는 거래소가 왼쪽 가장자리에서 잘리지 않게 안으로 들인다.
        float stallX = Mathf.Max(_hole.position.x, (-_baseSize * _camera.aspect) + StallEdgeMargin);

        foreach (Transform root in _screenFixedRoots)
        {
            root.localScale = new Vector3(zoom, zoom, 1f);
        }

        foreach (Transform follower in _holeFollowers)
        {
            SetLocalX(follower, holeX);
        }

        foreach (Transform anchor in _stallAnchors)
        {
            SetLocalX(anchor, stallX);
        }

        for (int i = 0; i < _shafts.Length; i++)
        {
            Vector3 scale = _shafts[i].localScale;
            _shafts[i].localScale = new Vector3(_shaftWidths[i] / zoom, scale.y, scale.z);
        }

        SetLocalX(_passage, (stallX + holeX) * 0.5f);
        _passage.localScale = new Vector3(Mathf.Abs(holeX - stallX), _passage.localScale.y, 1f);
        FitSections();
    }

    private void FitSections()
    {
        float viewWidth = _baseSize * 2f * _camera.aspect;

        foreach (SpriteRenderer section in _sectionSprites)
        {
            float scale = Mathf.Max(SectionBleed, viewWidth / section.size.x);
            section.transform.localScale = new Vector3(scale, scale, 1f);
            // 위 끝이 단면선에 남아야 지면을 덮지 않는다.
            section.transform.localPosition = new Vector3(0f, _sectionTopY - (section.size.y * scale), 0f);
        }
    }

    private void SetLocalX(Transform target, float x)
    {
        Vector3 position = target.localPosition;
        target.localPosition = new Vector3(x, position.y, position.z);
    }
}
