using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 다음 구역의 주인을 가리키고 누르는 것을 받아 창을 여닫고, 볼일이 생긴 순간 주인이 유저를 부르게 한다.
public class OwnerMeetView : MonoBehaviour
{
    private const float PesterGapSeconds = 2f; // 이보다 뜸하게 누르면 자꾸 누르는 것이 아니다
    private const int PesterCount = 3;

    [SerializeField] private Camera _camera;
    [SerializeField] private InputSystemUIInputModule _input;
    [SerializeField] private TurfOfferView _offer;
    [SerializeField] private OwnerKnifeView _knife;

    private HeistManager _heist;
    private OwnerView _pointed;
    private bool _isBorderPressed;
    private int _seenStageIndex;
    private int _pressCount;
    private float _lastPressTime;
    private bool _hasSeenMoney;
    private bool _hasSeenStrength;
    private bool _hasNews; // 돈이나 힘이 모인 뒤 아직 창을 열지 않았다

    // 지금 눌러 훔칠 장물이다. 주인과 겹치면 장물이 먼저 눌린다. 없으면 null이다.
    public LootBiteView PressableLoot { private get; set; }

    public bool IsStealing => PressableLoot != null;

    public bool IsOpen => _offer.isActiveAndEnabled;

    // 창이 차지한 화면 자리다.
    public Rect OfferArea => TipBubbleView.FindArea((RectTransform)_offer.transform);

    // 이 구역에서 창을 한 번이라도 열었다.
    public bool HasMet { get; private set; }

    public bool CanPay { get; private set; }

    public bool CanWin { get; private set; }

    public event Action TributeChosen;
    public event Action AttackChosen;
    public event Action<OwnerMood> OwnerCalled;
    public event Action<OwnerMood> OwnerTouched; // 가리키거나 누른 것에 바로 답할 말이다

    private void OnEnable()
    {
        _offer.TributePressed += OnOfferTributePressed;
        _offer.AttackPressed += OnOfferAttackPressed;
    }

    private void OnDisable()
    {
        _offer.TributePressed -= OnOfferTributePressed;
        _offer.AttackPressed -= OnOfferAttackPressed;
        Point(null);
    }

    public void Begin(HeistManager heist)
    {
        _heist = heist;
        _seenStageIndex = -1;
        _pressCount = 0;
        Leave();
    }

    // 막은 물건은 주인 뒤에 있어 함께 눌릴 수 있다. 창은 Follow가 한 번만 여닫는다.
    public void PressBorder() => _isBorderPressed = true;

    // 만날 주인이 없거나 떠나는 중이면 부른다.
    public void Leave()
    {
        _isBorderPressed = false;
        _offer.Hide();
        _knife.Hide();
        Point(null);
    }

    // 장물을 누르는 화면과 같은 Update에서 불러야 한 번 누른 것이 둘 다에 닿지 않는다.
    public void Follow(OwnerView owner)
    {
        Money cost = _heist.Zone.Toll;
        CanPay = _heist.Money.CanPay(cost);
        CanWin = _heist.Zone.War.Odds == FightOdds.Winning && _heist.Zone.CheckAttack() == HeistFailure.None;
        Point(IsPointing(owner) ? owner : null);
        CallOnce(owner);
        _knife.Follow(owner, CanWin);
        owner.IsScared = CanWin;

        // 멈춤 창이나 카드를 누른 것으로 여닫지 않는다.
        if (Time.timeScale > 0f)
        {
            ToggleOffer();
        }

        _isBorderPressed = false;

        if (IsOpen)
        {
            HasMet = true;
            _hasNews = false;
            _offer.Show(_heist, cost, _camera.WorldToScreenPoint(owner.Position).x);
        }

        owner.IsBeckoning = !IsOpen && (!HasMet || (_hasNews && (CanPay || CanWin)));
    }

    private static bool IsPressed(Pointer pointer) => pointer != null && pointer.press.wasPressedThisFrame;

    private void OnOfferTributePressed() => TributeChosen?.Invoke();

    private void OnOfferAttackPressed() => AttackChosen?.Invoke();

    private void ToggleOffer()
    {
        Pointer pointer = Pointer.current;
        bool isOpenPressed = _isBorderPressed || (_pointed != null && IsPressed(pointer));

        if (isOpenPressed)
        {
            AnswerPress();
        }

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

    // 창을 닫는 누름에는 자꾸 누를 때만 답한다.
    private void AnswerPress()
    {
        _pressCount = Time.time - _lastPressTime <= PesterGapSeconds ? _pressCount + 1 : 1;
        _lastPressTime = Time.time;

        if (_pressCount >= PesterCount)
        {
            OwnerTouched?.Invoke(OwnerMood.Pestered);
        }
        else if (!IsOpen)
        {
            OwnerTouched?.Invoke(OwnerMood.Pressed);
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

            // 멈춤 창이나 카드가 떠 있으면 말풍선이 멈춘 채 남는다.
            if (Time.timeScale > 0f)
            {
                OwnerTouched?.Invoke(OwnerMood.Pointed);
            }
        }
    }

    // 처음 만난 때, 돈이 모인 때, 힘이 주인을 넘은 때에 한 번씩만 부른다.
    private void CallOnce(OwnerView owner)
    {
        if (_seenStageIndex != _heist.Zone.StageIndex)
        {
            _seenStageIndex = _heist.Zone.StageIndex;
            _hasSeenMoney = false;
            _hasSeenStrength = false;
            _hasNews = false;
            HasMet = false;
            OwnerCalled?.Invoke(OwnerMood.Invite);
        }

        if (CanPay && !_hasSeenMoney)
        {
            _hasSeenMoney = true;
            CallNews(owner, OwnerMood.MoneyReady);
        }

        if (CanWin && !_hasSeenStrength)
        {
            _hasSeenStrength = true;
            CallNews(owner, OwnerMood.AttackReady);
        }
    }

    private void CallNews(OwnerView owner, OwnerMood mood)
    {
        _hasNews = true;
        owner.Flinch();
        OwnerCalled?.Invoke(mood);
    }
}
