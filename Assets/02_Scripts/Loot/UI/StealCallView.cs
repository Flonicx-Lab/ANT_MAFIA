using System.Collections.Generic;
using UnityEngine;

// 진짜 장물이 드러나면 화면을 살짝 다가가며 누르게 이끈다. 판의 첫 장물은 느리게 보여 주고 손으로 가리킨다.
public class StealCallView : MonoBehaviour
{
    private const string FirstText = "눌러서 통째로 들기";
    private const string CallText = "통째로 훔쳐라!";
    private const string BeatText = "클릭!";
    private const float CloseUpSeconds = 2.6f;
    private const float ZoomSeconds = 0.45f;
    private const float MoonZoomSeconds = 0.8f; // 멀리 있는 달까지는 천천히 다가간다
    private const float SlowPace = 0.35f;
    private const float RadiusRatio = 0.6f;
    private const float RingGap = 0.2f; // 글이 박자 원에 닿지 않게 한다

    [SerializeField] private ZoneView _zone;
    [SerializeField] private CallView _call;
    [SerializeField] private GroundDustView _dust;

    private HeistManager _heist;
    private BeatLiftView _beat;
    private LootBiteView _target;
    private LootBiteView _focused;
    private Vector2 _focus;
    private float _age;
    private float _closeUpRatio;
    private bool _isSlow;
    private bool _isMoon; // 지금 다가간 것이 달이다. 돌아올 때까지 바뀌지 않는다

    // 지금 부르는 장물이다. 없으면 null이다.
    public LootBiteView Target => _target;

    // 아직 아무것도 통째로 훔치지 않은 판이다.
    private bool IsFirst
    {
        get
        {
            for (LootKind kind = LootKind.Sugar; kind < LootKind.Moon; kind++)
            {
                if (_heist.Lift.HasLifted(kind))
                {
                    return false;
                }
            }

            return true;
        }
    }

    private void OnDisable() => ApplySlow(false);

    // 느린 화면에서 멈춤 창으로 나갔다 오면 멈춤 창이 느린 빠르기를 되돌려 놓을 수 있어, 새 판은 늘 제 빠르기로 연다.
    public void Begin(HeistManager heist, BeatLiftView beat)
    {
        _heist = heist;
        _beat = beat;
        _isSlow = false;
        Time.timeScale = 1f;
    }

    // 멈춤 창이나 카드가 게임을 멈춘 동안에는 부르지 않는다. 멈춤을 이 느린 화면이 풀지 않게 한다.
    // cued는 지금 박자를 누를 때가 된 장물이고, 없으면 null이다.
    public void Follow(IReadOnlyList<LootBiteView> loots, LootBiteView cued)
    {
        LootBiteView target = FindTarget(loots);

        if (target != _target)
        {
            _target = target;
            _age = 0f;
            Announce();
        }

        _age += Time.unscaledDeltaTime;
        bool isCloseUp = _target != null && _age < CloseUpSeconds;
        ApplySlow(isCloseUp && IsFirst);

        ShowCall(cued);

        MoveCamera(isCloseUp);
    }

    // 처음 드는 동안 두 원이 겹치면 누르라는 한 단어만 띄운다.
    private void ShowCall(LootBiteView cued)
    {
        if (_target != null)
        {
            string text = IsFirst ? FirstText : CallText;
            _call.Show(_target.RemainingCenter, _target.RemainingSize * RadiusRatio, text, IsFirst);
        }
        else if (cued != null && IsFirst)
        {
            _call.Show(cued.RemainingCenter, Vector2.one * (_beat.FindRingRadius(cued) + RingGap), BeatText, false);
        }
        else
        {
            _call.Hide();
        }
    }

    // 판이 끝나거나 주인과 볼일을 보는 동안은 눌러도 들리지 않고, 달을 드는 동안은 화면이 달을 따라가므로 부르지 않는다.
    // 달이 굴에 걸리면 굴을 넓히라는 부름에 양보한다.
    private bool IsWaiting(LootBiteView view)
    {
        Loot loot = view.Loot;
        bool isOnGround = !loot.IsBeingLifted && !view.Lift.IsCarried; // 내려놓은 장물은 제자리에 닿은 뒤에 부른다

        return !_zone.IsOwnerBusy && !_heist.Lift.IsMoonJammed && _heist.Lift.BeatLoot?.Kind != LootKind.Moon
            && (loot.IsTreasure || loot.Kind == LootKind.Moon) && loot.IsKept && isOnGround && !loot.IsMarked;
    }

    // 둘이 함께 기다리면 먼저 부르던 것을 끝까지 부른다.
    private LootBiteView FindTarget(IReadOnlyList<LootBiteView> loots)
    {
        if (_target != null && IsWaiting(_target))
        {
            return _target;
        }

        foreach (LootBiteView loot in loots)
        {
            if (IsWaiting(loot))
            {
                return loot;
            }
        }

        return null;
    }

    // 드러나는 순간 발밑에 한 번 먼지가 일고 심장 소리가 난다.
    private void Announce()
    {
        if (_target != null)
        {
            _dust.Show(_target.transform.position, _target.RemainingSize.x);
            SoundPlayer.Instance.Play(SoundCue.Signal);
        }
    }

    private void MoveCamera(bool isCloseUp)
    {
        // 다가간 채로 볼 곳이 바뀌면 먼저 물러난 뒤 다시 다가가, 화면이 건너뛰지 않는다.
        if (_closeUpRatio == 0f && _target != null)
        {
            _focused = _target;
            _focus = _target.RemainingCenter;
            _isMoon = _target.Loot.Kind == LootKind.Moon;
        }

        float goal = isCloseUp && _focused == _target ? 1f : 0f;

        if (Mathf.Approximately(_closeUpRatio, goal))
        {
            return;
        }

        float seconds = _isMoon ? MoonZoomSeconds : ZoomSeconds;
        _closeUpRatio = Mathf.MoveTowards(_closeUpRatio, goal, Time.unscaledDeltaTime / seconds);
        _zone.CloseUp(_focus, Mathf.SmoothStep(0f, 1f, _closeUpRatio), _isMoon);
    }

    private void ApplySlow(bool isSlow)
    {
        if (isSlow == _isSlow)
        {
            return;
        }

        _isSlow = isSlow;
        Time.timeScale = isSlow ? SlowPace : 1f;
    }
}
