using UnityEngine;

// 구역의 배율, 장물로 다가가기, 짧은 흔들림을 더해 카메라의 자리와 크기를 정한다.
public class ZoneCamera
{
    private const float CloseUpZoom = 0.18f; // 장물로 다가갈 때 더하는 배율이다
    private const float CenteredZoom = 0.9f; // 하늘 끝의 달을 가운데로 데려올 때 더하는 배율이다
    private const float PlayCenter = 0.42f; // 상점 기둥을 뺀 놀이판의 가운데다
    private const float PlayRight = 0.68f; // 상점 기둥이 시작하는 곳이다. 그 너머에는 땅 그림이 없다
    private const float ShakeSeconds = 0.24f;
    private const float ShakeSpeedX = 88f;
    private const float ShakeSpeedY = 71f;
    private const float PixelsPerUnit = 72f; // 1280x720 기준이다

    private readonly Camera _camera;
    private readonly Camera _guideCamera;
    private readonly Transform _underground; // 구멍 자리에 둔다. 아래 것들은 화면이 멀어져도 그대로 보인다
    private readonly Vector2 _home;
    private readonly float _homeSize;
    private Vector2 _closeUpPoint;
    private float _closeUpRatio;
    private bool _isCentered;
    private float _shakePixels;
    private float _shakeAge = ShakeSeconds;

    public float Zoom { get; private set; } = 1f;

    // 장물로 다가가지 않은 화면의 가운데와 높이의 절반이다.
    public Vector2 ViewCenter { get; private set; }
    public float HalfHeight => _homeSize / Zoom;
    public float HalfWidth => HalfHeight * _camera.aspect;

    private float ShakeDistance
    {
        get
        {
            float left = 1f - (_shakeAge / ShakeSeconds);

            return _shakePixels / PixelsPerUnit / Zoom * left * left;
        }
    }

    public ZoneCamera(Camera camera, Camera guideCamera, Transform underground)
    {
        _camera = camera;
        _guideCamera = guideCamera;
        _underground = underground;
        _home = camera.transform.position;
        _homeSize = camera.orthographicSize;
    }

    public float FindHalfHeight(float zoom) => _homeSize / zoom;

    // 장물로 다가가지 않은 화면에서 그 자리가 보이는 가로 픽셀이다.
    public float FindHomeScreenX(float x) => (0.5f + ((x - ViewCenter.x) / (HalfWidth * 2f))) * _camera.pixelWidth;

    // 구멍을 화면의 같은 자리에 두고 카메라를 물린다. 지하는 거꾸로 키워 화면에서 그대로 둔다.
    public void Apply(float zoom)
    {
        Zoom = zoom;
        Vector2 hole = _underground.position;
        ViewCenter = hole + ((_home - hole) / zoom);
        _underground.localScale = new Vector3(1f / zoom, 1f / zoom, 1f);
        Place();
    }

    // 그 자리를 화면의 같은 곳에 두고 살짝 다가간다. ratio가 0이면 구역의 화면으로 돌아온다.
    public void CloseUp(Vector2 point, float ratio, bool isCentered)
    {
        _closeUpPoint = point;
        _closeUpRatio = ratio;
        _isCentered = isCentered;
        Place();
    }

    // 구멍에서 시작해 원 하나가 다 보이는 만큼만 다가간다. 아래 끝을 잡아 지하의 상자도 화면에 남긴다.
    public void CloseUpOnHole(Vector2 center, float radius, float ratio)
    {
        Vector2 focus = new(_underground.position.x, ViewCenter.y - HalfHeight);
        float right = (ViewCenter.x + HalfWidth - focus.x) / Mathf.Max(0.01f, center.x + radius - focus.x);
        float left = (focus.x - ViewCenter.x + HalfWidth) / Mathf.Max(0.01f, focus.x - center.x + radius);
        float top = HalfHeight * 2f / Mathf.Max(0.01f, center.y + radius - focus.y);
        float room = Mathf.Clamp01((Mathf.Min(right, left, top) - 1f) / CloseUpZoom);
        CloseUp(focus, ratio * room, false);
    }

    // 1280x720에서 잰 거리만큼 짧게 흔든다. 더 센 흔들림이 남아 있으면 그대로 둔다.
    public void Shake(float pixels)
    {
        if (pixels >= _shakePixels * (1f - (_shakeAge / ShakeSeconds)))
        {
            _shakePixels = pixels;
            _shakeAge = 0f;
        }
    }

    public void Follow(float deltaSeconds)
    {
        if (_shakeAge < ShakeSeconds)
        {
            _shakeAge = Mathf.Min(ShakeSeconds, _shakeAge + deltaSeconds);
            Place();
        }
    }

    private void Place()
    {
        float closeUp = 1f + ((_isCentered ? CenteredZoom : CloseUpZoom) * _closeUpRatio);
        Vector2 center = _closeUpPoint + ((ViewCenter - _closeUpPoint) / closeUp);

        if (_isCentered)
        {
            // 구역 화면의 밖과 기둥 뒤는 그림이 없어 보이지 않게 한다.
            Vector2 room = new Vector2(HalfWidth, HalfHeight) * (1f - (1f / closeUp));
            float aside = (0.5f - PlayCenter) * 2f * HalfWidth / closeUp;
            Vector2 offset = _closeUpPoint + new Vector2(aside, 0f) - ViewCenter;
            float right = room.x * (PlayRight - 0.5f) * 2f;
            center = ViewCenter + new Vector2(
                Mathf.Clamp(offset.x, -room.x, right), Mathf.Clamp(offset.y, -room.y, room.y));
        }

        // 흔들린 만큼 다가가, 그림이 없는 화면 밖이 드러나지 않게 한다.
        _camera.orthographicSize = (HalfHeight - ShakeDistance) / closeUp;
        _guideCamera.orthographicSize = _camera.orthographicSize;
        center += CalculateShake() / closeUp;
        _camera.transform.position = new Vector3(center.x, center.y, _camera.transform.position.z);
    }

    private Vector2 CalculateShake()
    {
        return new Vector2(Mathf.Sin(_shakeAge * ShakeSpeedX), Mathf.Cos(_shakeAge * ShakeSpeedY)) * ShakeDistance;
    }
}
