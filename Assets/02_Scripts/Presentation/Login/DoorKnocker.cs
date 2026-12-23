using UnityEngine;
using UnityEngine.EventSystems;

// 문을 누르면 문고리로 세 번 두드리고 문 안의 눈을 놀라게 한다. 문 밖을 누른 것은 받지 않는다.
public class DoorKnocker : MonoBehaviour, ICanvasRaycastFilter,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    private const float RepeatSeconds = 0.95f; // 세 번을 다 두드린 뒤라야 다시 두드린다
    private const float HoverLiftPixels = 6f;
    private const float KnockLiftPixels = 17f;
    private const float HoverSeconds = 0.1f;

    // 아래 자리는 모두 원화의 픽셀이고 왼쪽 위가 0이다.
    private static readonly Vector2 s_pictureSize = new(3648f, 1536f);
    private static readonly Rect s_doorArea = Rect.MinMaxRect(2872f, 300f, 3312f, 1258f);
    private static readonly Rect s_lampArea = Rect.MinMaxRect(3276f, 440f, 3460f, 866f); // 문 앞에 걸린 등불이다
    private static readonly Vector2 s_eyesCenter = new(3102f, 612f);
    private static readonly Vector2 s_lookRange = new(130f, 280f);
    private const float ArchHeight = 260f;

    // SFX_DoorKnock에서 두드리는 때다.
    private static readonly float[] s_hitSeconds = { 0.015f, 0.324f, 0.683f };

    [SerializeField] private DoorPaint _paint;
    [SerializeField] private DoorEyes _eyes;

    private bool _isPointerOver;
    private float _hoverRatio;
    private float _elapsed = float.PositiveInfinity; // 마지막으로 두드리기 시작한 뒤의 시간이다
    private bool _hasStartled = true;
    private Vector2 _direction;

    private void Update()
    {
        _elapsed += Time.unscaledDeltaTime;
        _hoverRatio = Mathf.MoveTowards(_hoverRatio, _isPointerOver ? 1f : 0f, Time.unscaledDeltaTime / HoverSeconds);
        float lift = _elapsed < RepeatSeconds ? FindKnockLift() : _hoverRatio * HoverLiftPixels;
        _paint.SetRing(lift, _hoverRatio);

        if (!_hasStartled && _elapsed >= s_hitSeconds[^1])
        {
            _hasStartled = true;
            _eyes.Startle(_direction);
        }
    }

    private void OnDisable()
    {
        _isPointerOver = false;
        _hoverRatio = 0f;
        _elapsed = float.PositiveInfinity;
        _hasStartled = true;
        _paint.SetRing(0f, 0f);
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        Vector2 point = FindPicturePoint(screenPoint, eventCamera);

        if (!s_doorArea.Contains(point) || s_lampArea.Contains(point))
        {
            return false;
        }

        // 문의 위쪽은 반원에 가까운 아치다.
        float across = (point.x - s_doorArea.center.x) / (s_doorArea.width * 0.5f);
        float above = Mathf.Max(0f, s_doorArea.yMin + ArchHeight - point.y) / ArchHeight;

        return (across * across) + (above * above) <= 1f;
    }

    public void OnPointerEnter(PointerEventData eventData) => _isPointerOver = true;

    public void OnPointerExit(PointerEventData eventData) => _isPointerOver = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || _elapsed < RepeatSeconds)
        {
            return;
        }

        SoundPlayer.Instance.Play(SoundCue.DoorKnock);
        Vector2 offset = FindPicturePoint(eventData.position, eventData.pressEventCamera) - s_eyesCenter;
        _direction = new Vector2(
            Mathf.Clamp(offset.x / s_lookRange.x, -1f, 1f),
            Mathf.Clamp(offset.y / s_lookRange.y, -1f, 1f));
        _elapsed = 0f;
        _hasStartled = false;
        _paint.SetRing(0f, _hoverRatio);
    }

    // 두드리는 때마다 고리가 문에 닿고, 그 사이에는 들린다.
    private float FindKnockLift()
    {
        for (int i = 1; i < s_hitSeconds.Length; i++)
        {
            if (_elapsed >= s_hitSeconds[i - 1] && _elapsed < s_hitSeconds[i])
            {
                float ratio = Mathf.InverseLerp(s_hitSeconds[i - 1], s_hitSeconds[i], _elapsed);
                return Mathf.Sin(ratio * ratio * Mathf.PI) * KnockLiftPixels; // 천천히 들리고 빠르게 내리친다
            }
        }

        return 0f;
    }

    private Vector2 FindPicturePoint(Vector2 screenPoint, Camera eventCamera)
    {
        var picture = (RectTransform)transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(picture, screenPoint, eventCamera, out Vector2 local);
        Vector2 ratio = Rect.PointToNormalized(picture.rect, local);

        return new Vector2(ratio.x, 1f - ratio.y) * s_pictureSize;
    }
}
