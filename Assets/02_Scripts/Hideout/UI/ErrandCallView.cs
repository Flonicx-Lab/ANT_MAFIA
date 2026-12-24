using UnityEngine;

// 새 장물을 열었는데 심부름꾼이 옛 장물을 놓으면, 눌러서 바꾸게 이끈다. 한 번 누르면 다시 부르지 않는다.
public class ErrandCallView : MonoBehaviour
{
    private const string CallText = "눌러서 장물 변경";

    [SerializeField] private Camera _camera;
    [SerializeField] private ClickArea _errandArea;
    [SerializeField] private Transform _face; // 손끝이 닿는 자리다. 손이 값표에 가리지 않게 머리보다 낮다
    [SerializeField] private Transform _ground; // 책상 발밑이다. 이 아래에 글을 적는다
    [SerializeField] private CallView _call;

    private HeistManager _heist;
    private bool _hasPressed;

    private bool HasErrand => _heist.Shop.Levels.GetCount(HeistPurchase.Errand) > 0;

    // 쉬거나 달을 연 뒤에는 놓을 장물이 null이라 늘 거짓이다.
    private bool IsPlacingOldLoot => _heist.Loot.ErrandLoot < _heist.Loot.UnlockedLoot;

    private void OnEnable() => _errandArea.Pressed += OnErrandAreaPressed;

    private void OnDisable() => _errandArea.Pressed -= OnErrandAreaPressed;

    public void Begin(HeistManager heist)
    {
        _heist = heist;
        _hasPressed = false;
    }

    // 다른 것을 누르라고 부르는 동안에는 물러난다. 마우스를 올리면 설명 풍선이 같은 말을 한다.
    public void Follow(bool isOtherCalling)
    {
        bool shouldCall = HasErrand && !_hasPressed && !_heist.IsFinished && IsPlacingOldLoot;

        if (!shouldCall || isOtherCalling || _errandArea.IsPointed(_camera))
        {
            _call.Hide();
            return;
        }

        Vector2 face = _face.position;
        _call.Show(face, new Vector2(0f, face.y - _ground.position.y), CallText, true);
    }

    private void OnErrandAreaPressed() => _hasPressed |= _heist != null && HasErrand;
}
