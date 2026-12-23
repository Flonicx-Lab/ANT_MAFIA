using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 다음 구역의 주인을 가리키고 누르는 것을 받아 창을 여닫고, 넓힐 수 있게 된 순간 주인을 움찔하게 한다.
public class OwnerMeetView : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private InputSystemUIInputModule _input;
    [SerializeField] private TurfOfferView _offer;
    [SerializeField] private PriceTagView _tag; // 다음 구역의 상자에 붙는다
    [SerializeField] private Texture2D _pressCursor;
    [SerializeField] private Vector2 _cursorTip; // 커서 그림에서 손끝의 자리다

    private HeistGame _game;
    private HeistPriceTable _prices;
    private OwnerView _pointed;
    private bool _isCratePressed;
    private int _seenStageIndex;
    private bool _hasSeenMoney;
    private bool _hasSeenStrength;

    // 지금 눌러 훔칠 장물이다. 주인과 겹치면 장물이 먼저 눌린다. 없으면 null이다.
    public LootBiteView PressableLoot { private get; set; }

    public bool IsStealing => PressableLoot != null;

    public bool IsOpen => _offer.isActiveAndEnabled;

    public event Action TributeChosen;
    public event Action AttackChosen;

    private void OnEnable()
    {
        _offer.TributePressed += OnOfferTributePressed;
        _offer.AttackPressed += OnOfferAttackPressed;
        _tag.Pressed += OnTagPressed;
    }

    private void OnDisable()
    {
        _offer.TributePressed -= OnOfferTributePressed;
        _offer.AttackPressed -= OnOfferAttackPressed;
        _tag.Pressed -= OnTagPressed;
        Point(null);
    }

    public void Begin(HeistGame game, HeistPriceTable prices)
    {
        _game = game;
        _prices = prices;
        _seenStageIndex = -1;
        Leave();
    }

    // 상자는 주인 뒤에 있어 함께 눌릴 수 있다. 창은 Follow가 한 번만 여닫는다.
    public void PressCrate() => _isCratePressed = true;

    // 만날 주인이 없거나 떠나는 중이면 부른다.
    public void Leave()
    {
        _isCratePressed = false;
        _offer.Hide();
        _tag.Hide();
        Point(null);
    }

    // 장물을 누르는 화면과 같은 Update에서 불러야 한 번 누른 것이 둘 다에 닿지 않는다.
    public void Follow(OwnerView owner, Vector2 cratePoint)
    {
        Money cost = new(_prices.Stages[_game.StageIndex + 1].ExpandCost);
        _tag.Show(cost.Amount, _game.CanPay(cost), _camera.WorldToScreenPoint(cratePoint));
        Point(IsPointing(owner) ? owner : null);
        CallOnce(owner, _game.CanPay(cost));

        // 멈춤 창이나 카드를 누른 것으로 여닫지 않는다.
        if (Time.timeScale > 0f)
        {
            ToggleOffer();
        }

        _isCratePressed = false;

        if (IsOpen)
        {
            _offer.Show(_game, cost, _camera.WorldToScreenPoint(owner.Position).x);
        }
    }

    private static bool IsPressed(Pointer pointer) => pointer != null && pointer.press.wasPressedThisFrame;

    private void OnOfferTributePressed() => TributeChosen?.Invoke();

    private void OnOfferAttackPressed() => AttackChosen?.Invoke();

    // 값표는 손을 뗄 때 눌려, 누를 때 닫힌 창을 다시 연다.
    private void OnTagPressed() => _isCratePressed = true;

    private void ToggleOffer()
    {
        Pointer pointer = Pointer.current;
        bool isOpenPressed = _isCratePressed || (_pointed != null && IsPressed(pointer));

        if (!IsOpen)
        {
            _offer.gameObject.SetActive(isOpenPressed);
            return;
        }

        if (isOpenPressed || (IsPressed(pointer) && !_offer.Contains(pointer.position.ReadValue())))
        {
            _offer.Hide();
        }
    }

    private bool IsPointing(OwnerView owner)
    {
        Pointer pointer = Pointer.current;

        if (pointer == null || _input.GetLastRaycastResult(pointer.deviceId).module is GraphicRaycaster)
        {
            return false;
        }

        Vector2 point = _camera.ScreenToWorldPoint(pointer.position.ReadValue());
        bool isOnLoot = IsStealing && PressableLoot.Contains(point);

        return !isOnLoot && owner.Contains(point);
    }

    private void Point(OwnerView owner)
    {
        if (_pointed == owner)
        {
            return;
        }

        if (_pointed != null)
        {
            _pointed.IsPointed = false;
        }

        _pointed = owner;

        if (owner != null)
        {
            owner.IsPointed = true;
        }

        Cursor.SetCursor(owner != null ? _pressCursor : null, owner != null ? _cursorTip : Vector2.zero, CursorMode.Auto);
    }

    // 돈이 모인 때와 힘이 주인을 넘은 때에 한 번씩만 부른다.
    private void CallOnce(OwnerView owner, bool canPay)
    {
        if (_seenStageIndex != _game.StageIndex)
        {
            _seenStageIndex = _game.StageIndex;
            _hasSeenMoney = false;
            _hasSeenStrength = false;
        }

        bool canWin = _game.War.Odds == FightOdds.Winning;

        if ((canPay && !_hasSeenMoney) || (canWin && !_hasSeenStrength))
        {
            owner.Flinch();
        }

        _hasSeenMoney |= canPay;
        _hasSeenStrength |= canWin;
    }
}
