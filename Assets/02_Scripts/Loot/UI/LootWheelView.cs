using System.Collections;
using UnityEngine;

// 자동차 바퀴 하나가 차체를 따라다니다가 빠져 굴러 넘어지는 모습을 맡는다.
public class LootWheelView : MonoBehaviour
{
    private const float RollSeconds = 0.7f;
    private const float RollRatio = 3.1f; // 바퀴 반지름에 곱한 굴러가는 거리다
    private const float TipSeconds = 0.3f;
    private const float FlatRatio = 0.35f;
    private const float LieSeconds = 1.2f;
    private const float FadeSeconds = 0.5f;

    [SerializeField] private SpriteRenderer _renderer;

    private SpriteRenderer _body;
    private Vector3 _homeInArt;
    private float _scaleInArt;

    public bool IsAttached { get; private set; } = true;

    // 차체 그림 좌표로 잰 값이다. 붙어 있는 동안에만 뜻이 있다.
    public float XInArt => _homeInArt.x;
    public float BottomInArt => _homeInArt.y - (HalfHeight * _scaleInArt);

    public Vector2 TopPoint => transform.TransformPoint(Vector3.up * HalfHeight);

    private float HalfHeight => _renderer.sprite.bounds.extents.y;

    private void Awake()
    {
        _homeInArt = transform.localPosition;
        _scaleInArt = transform.localScale.y;
    }

    // 차체 뒤에 그려 흙받이가 바퀴 위를 덮게 한다.
    private void LateUpdate()
    {
        if (IsAttached)
        {
            _renderer.sortingOrder = _body.sortingOrder - 1;
            _renderer.maskInteraction = _body.maskInteraction;
        }
    }

    public void Begin(SpriteRenderer body, Color tint)
    {
        _body = body;
        _renderer.color = tint;
        _renderer.sortingOrder = body.sortingOrder - 1;
    }

    // side는 굴러갈 쪽이다. 오른쪽이 1이다.
    public void Detach(Transform ground, float side)
    {
        IsAttached = false;
        transform.SetParent(ground, true);
        _renderer.sortingOrder = _body.sortingOrder + 1;
        StartCoroutine(FallRoutine(side));
    }

    public void Remove() => Destroy(gameObject);

    private IEnumerator FallRoutine(float side)
    {
        Vector3 start = transform.localPosition;
        float radius = HalfHeight * transform.localScale.y;
        float distance = RollRatio * radius;
        var bottom = new Vector3(start.x, start.y - radius, start.z);

        for (float elapsed = 0f; elapsed < RollSeconds; elapsed += Time.deltaTime)
        {
            float progress = 1f - Mathf.Pow(1f - (elapsed / RollSeconds), 2f);
            float travel = side * distance * progress;
            transform.localPosition = bottom + new Vector3(travel, radius, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, -travel / radius * Mathf.Rad2Deg);
            yield return null;
        }

        Vector3 landed = bottom + (Vector3.right * (side * distance));
        Vector3 scale = transform.localScale;
        transform.localRotation = Quaternion.identity;

        for (float elapsed = 0f; elapsed < TipSeconds; elapsed += Time.deltaTime)
        {
            float ratio = Mathf.Lerp(1f, FlatRatio, elapsed * elapsed / (TipSeconds * TipSeconds));
            transform.localScale = new Vector3(scale.x, scale.y * ratio, scale.z);
            transform.localPosition = landed + (Vector3.up * (radius * ratio));
            yield return null;
        }

        yield return new WaitForSeconds(LieSeconds);

        for (float elapsed = 0f; elapsed < FadeSeconds; elapsed += Time.deltaTime)
        {
            _renderer.color = new Color(1f, 1f, 1f, 1f - (elapsed / FadeSeconds));
            yield return null;
        }

        Remove();
    }
}
