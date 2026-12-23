using System.Collections;
using UnityEngine;

// 개미가 달을 하늘에서 뽑아 옮기기 시작한 순간을 결산 신문에 실을 사진으로 찍는다.
public class MoonPhoto : MonoBehaviour
{
    private const int Width = 720;
    private const int Height = 480;
    private const float RestDistance = 0.3f; // 달이 이만큼 안에 있으면 아직 하늘에 걸려 있다
    private const float ShotDistance = 2.2f; // 박자를 맞춘 번쩍임이 가시고 다리 위로 끌려 나온 때다
    private const float FrameRatio = 0.72f; // 달의 폭에 곱한, 사진 높이의 절반이다
    private const float LowerRatio = 0.12f; // 달의 폭에 곱한 만큼 아래를 봐서 다리의 개미를 담는다

    [SerializeField] private Camera _screen;
    [SerializeField] private Camera _camera; // 찍는 한 프레임만 켠다. 안내 원이 있는 층은 보지 않는다

    private RenderTexture _film;
    private Vector2 _hangingCenter;
    private bool _isLoaded;

    // 찍지 못한 판이면 null이다.
    public Texture Picture { get; private set; }

    // 찍는 순간에 만들면 화면이 끊길 수 있어 미리 만든다.
    private void Awake()
    {
        _film = new RenderTexture(Width, Height, 24);
        _film.Create();
        _camera.targetTexture = _film;
    }

    private void OnDestroy()
    {
        _camera.targetTexture = null;
        _film.Release();
        Destroy(_film);
    }

    // 장물과 개미가 이번 프레임의 자리에 놓인 뒤에 부른다. 박자를 놓쳐 달이 돌아가면 다시 찍는다.
    // 달이 걸리기 전과 들어간 뒤에는 moon이 null이다.
    public void Follow(LootBiteView moon)
    {
        if (moon == null)
        {
            return;
        }

        if (!moon.Loot.IsBeingLifted)
        {
            _hangingCenter = moon.RemainingCenter;
            return;
        }

        // 다리에서 내려온 뒤나 구멍에 걸렸다 들어가는 때는 뽑은 순간이 아니다.
        if (!moon.Lift.IsAloft)
        {
            return;
        }

        float distance = Vector2.Distance(moon.RemainingCenter, _hangingCenter);

        if (distance < RestDistance)
        {
            _isLoaded = true;
        }
        else if (_isLoaded && distance >= ShotDistance)
        {
            _isLoaded = false;
            Aim(moon);
            StartCoroutine(ShootRoutine());
        }
    }

    // 화면 위에는 하늘 그림이 없어 그 아래까지만 담는다.
    private void Aim(LootBiteView moon)
    {
        float width = moon.WholeSize.x;
        float halfHeight = width * FrameRatio;
        float highest = _screen.transform.position.y + _screen.orthographicSize - halfHeight;
        Vector2 center = moon.RemainingCenter + (Vector2.down * (width * LowerRatio));
        _camera.orthographicSize = halfHeight;
        _camera.transform.position = new Vector3(
            center.x, Mathf.Min(center.y, highest), _screen.transform.position.z);
    }

    private IEnumerator ShootRoutine()
    {
        _camera.enabled = true;
        Picture = _film;
        yield return null;
        _camera.enabled = false;
    }
}
