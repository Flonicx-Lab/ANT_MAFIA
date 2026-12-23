using UnityEngine;

// 달 부하 하나의 몸을 정해진 자리와 자세로 그린다.
public class HenchmanView : MonoBehaviour
{
    private const float PopSeconds = 0.28f;
    private const float PopStretch = 0.35f;

    [SerializeField] private SpriteRenderer _art; // 원점은 발바닥이고 왼쪽을 본다
    [SerializeField] private SpriteRenderer _shadow;
    [SerializeField] private Vector2 _cryRatio; // 선 그림의 왼쪽 아래에서 잰, 말풍선의 꼬리 끝이 올 자리다

    private Vector3 _artScale;
    private Rect _standing; // 발에서 잰, 똑바로 선 그림의 자리다
    private float _popAge = PopSeconds;
    private bool _isFacingRight;
    private Vector2 _cryFoot;
    private bool _hasArrived;

    public Vector2 Foot => transform.position;

    // 오는 동안은 몸을 따라가고, 온 뒤에는 일하느라 오가도 말풍선이 흔들리지 않는다.
    public Vector2 CryPoint
    {
        get
        {
            float x = _standing.xMin + (_standing.width * _cryRatio.x);

            return _cryFoot + new Vector2(_isFacingRight ? -x : x, _standing.yMin + (_standing.height * _cryRatio.y));
        }
    }

    private void Awake()
    {
        _artScale = _art.transform.localScale;
        _standing = new Rect((Vector2)_art.bounds.min - Foot, _art.bounds.size);
    }

    // 산 자리에서 튀어나온다.
    public void Pop()
    {
        _popAge = 0f;
        _hasArrived = false;
    }

    public void Settle() => _hasArrived = true;

    public void Show(HenchmanPose pose, bool isOnGround)
    {
        _popAge = Mathf.Min(PopSeconds, _popAge + Time.deltaTime);
        float pop = _popAge / PopSeconds;
        float stretch = pose.Stretch + (PopStretch * Mathf.Sin(pop * Mathf.PI));
        float size = Mathf.SmoothStep(0.2f, 1f, pop);
        _isFacingRight = pose.IsFacingRight;
        transform.position = pose.Foot;
        _cryFoot = _hasArrived ? _cryFoot : pose.Foot;
        _art.flipX = pose.IsFacingRight;
        _art.transform.localRotation = Quaternion.Euler(0f, 0f, pose.Degrees);
        _art.transform.localScale = Vector3.Scale(
            _artScale, new Vector3(1f - (stretch * 0.5f), 1f + stretch, 1f)) * size;
        _art.sortingOrder = pose.Order;
        _shadow.enabled = isOnGround;
        _shadow.sortingOrder = pose.Order - 1;
    }
}
