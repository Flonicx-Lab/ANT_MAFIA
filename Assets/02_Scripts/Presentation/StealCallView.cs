using System.Collections.Generic;
using UnityEngine;

// 진짜 장물이 드러나면 화면을 살짝 다가가며 누르게 이끈다. 판의 첫 장물은 느리게 보여 주고 손으로 가리킨다.
public class StealCallView : MonoBehaviour
{
    private const string FirstText = "눌러서 통째로";
    private const string CallText = "통째로 훔쳐라!";
    private const string BeatText = "원이 겹칠 때 눌러라";
    private const double LastBeatSeconds = 0.74d; // 마지막 박자를 맞추면 드는 시간이 이보다 적게 남는다
    private const float CloseUpSeconds = 2.6f;
    private const float ZoomSeconds = 0.45f;
    private const float SlowPace = 0.35f;
    private const float RadiusRatio = 0.6f;

    [SerializeField] private ZoneView _zone;
    [SerializeField] private CallView _call;
    [SerializeField] private GroundDustView _dust;

    private HeistGame _game;
    private LootBiteView _target;
    private Vector2 _focus;
    private float _age;
    private float _closeUpRatio;
    private bool _isSlow;

    // 지금 부르는 장물이다. 없으면 null이다.
    public LootBiteView Target => _target;

    // 아직 아무것도 통째로 훔치지 않은 판이다.
    private bool IsFirst
    {
        get
        {
            for (LootKind kind = LootKind.Sugar; kind < LootKind.Moon; kind++)
            {
                if (_game.HasLifted(kind))
                {
                    return false;
                }
            }

            return true;
        }
    }

    private void OnDisable() => ApplySlow(false);

    // 느린 화면에서 멈춤 창으로 나갔다 오면 멈춤 창이 느린 빠르기를 되돌려 놓을 수 있어, 새 판은 늘 제 빠르기로 연다.
    public void Begin(HeistGame game)
    {
        _game = game;
        _isSlow = false;
        Time.timeScale = 1f;
    }

    // 멈춤 창이나 카드가 게임을 멈춘 동안에는 부르지 않는다. 멈춤을 이 느린 화면이 풀지 않게 한다.
    public void Follow(IReadOnlyList<LootBiteView> loots)
    {
        LootBiteView target = FindTarget(loots);

        if (target != _target)
        {
            _target = target;
            _age = 0f;
            RaiseDust();
        }

        _age += Time.unscaledDeltaTime;
        bool isCloseUp = _target != null && _age < CloseUpSeconds;
        ApplySlow(isCloseUp && IsFirst);

        ShowCall(_target == null ? FindFirstBeat(loots) : _target);

        MoveCamera(isCloseUp);
    }

    // 처음 드는 동안에는 언제 누르는지까지 손으로 가리킨다.
    private void ShowCall(LootBiteView loot)
    {
        if (loot == null)
        {
            _call.Hide();
            return;
        }

        string firstText = _target == null ? BeatText : FirstText;
        _focus = loot.RemainingCenter;
        _call.Show(_focus, loot.RemainingSize * RadiusRatio, IsFirst ? firstText : CallText, IsFirst);
    }

    private LootBiteView FindFirstBeat(IReadOnlyList<LootBiteView> loots)
    {
        if (_game.BeatLoot == null || !IsFirst || _game.BeatLoot.LiftRemainingSeconds < LastBeatSeconds)
        {
            return null;
        }

        foreach (LootBiteView loot in loots)
        {
            if (loot.Loot == _game.BeatLoot)
            {
                return loot;
            }
        }

        return null;
    }

    // 판이 끝나면 눌러도 들리지 않고, 달을 드는 동안은 화면이 달을 따라가므로 부르지 않는다.
    private bool IsWaiting(Loot loot) => !_game.IsFinished && _game.BeatLoot?.Kind != LootKind.Moon
        && (loot.IsTreasure || loot.Kind == LootKind.Moon) && loot.IsKept && !loot.IsBeingLifted && !loot.IsMarked;

    // 둘이 함께 기다리면 먼저 부르던 것을 끝까지 부른다.
    private LootBiteView FindTarget(IReadOnlyList<LootBiteView> loots)
    {
        if (_target != null && IsWaiting(_target.Loot))
        {
            return _target;
        }

        foreach (LootBiteView loot in loots)
        {
            if (IsWaiting(loot.Loot))
            {
                return loot;
            }
        }

        return null;
    }

    // 드러나는 순간 발밑에 한 번 먼지가 인다.
    private void RaiseDust()
    {
        if (_target != null)
        {
            _dust.Show(_target.transform.position, _target.RemainingSize.x);
        }
    }

    private void MoveCamera(bool isCloseUp)
    {
        float goal = isCloseUp ? 1f : 0f;

        if (Mathf.Approximately(_closeUpRatio, goal))
        {
            return;
        }

        _closeUpRatio = Mathf.MoveTowards(_closeUpRatio, goal, Time.unscaledDeltaTime / ZoomSeconds);
        _zone.CloseUp(_focus, Mathf.SmoothStep(0f, 1f, _closeUpRatio));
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
