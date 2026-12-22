using UnityEngine;

// 돈이 모여 치울 수 있게 된 상자와 넓힐 수 있게 된 구멍이 스스로 들썩이며 누르게 이끈다.
public class UpgradeCallView : MonoBehaviour
{
    private const string CrateText = "상자를 치워라!";
    private const string HoleText = "구멍을 넓혀라!";
    private const float ShakePeriodSeconds = 2.4f;
    private const float ShakeSeconds = 0.55f;
    private const float ShakeSpeed = 34f;
    private const float ShakeDegrees = 2.6f;
    private const float JamSeconds = 1.5f; // 잠깐 겹친 줄에는 부르지 않는다
    private const float JamQueueRatio = 0.2f;
    private static readonly Vector2 s_crateRadius = new(0.95f, 0.55f);

    [SerializeField] private ZoneView _zone;
    [SerializeField] private HoleView _hole;
    [SerializeField] private CallView _crateCall;
    [SerializeField] private CallView _holeCall;

    private HeistGame _game;
    private float _shakeAge;
    private float _jamSeconds;

    // 넓혀서 풀리는 줄이다. 통째로 든 장물이 막은 동안은 넓혀도 그대로라 세지 않는다.
    private bool IsJammed => !_game.IsHoleBlocked
        && _game.HoleQueue.Count > 1 + (_game.Ants.Count * JamQueueRatio);

    public void Begin(HeistGame game)
    {
        _game = game;
        _jamSeconds = 0f;
    }

    // 장물을 훔치라고 부르는 동안에는 물러난다. 한 번에 하나만 가리킨다.
    public void Follow(bool isStealing, float deltaSeconds)
    {
        _shakeAge = Mathf.Repeat(_shakeAge + deltaSeconds, ShakePeriodSeconds);
        _jamSeconds = IsJammed ? _jamSeconds + deltaSeconds : Mathf.Max(0f, _jamSeconds - deltaSeconds);
        _jamSeconds = Mathf.Min(_jamSeconds, JamSeconds * 2f);
        bool isHoleCalled = FollowHole(isStealing);
        FollowCrates(isStealing || isHoleCalled);
    }

    private bool FollowHole(bool isQuiet)
    {
        bool canWiden = _zone.CanWidenHole;

        if (canWiden && _shakeAge < ShakeSeconds)
        {
            _hole.Widen();
        }

        if (isQuiet || !canWiden || _jamSeconds < JamSeconds)
        {
            _holeCall.Hide();
            return false;
        }

        bool isFirst = _game.Levels.GetCount(HeistPurchase.HoleWidth) == 0;
        _holeCall.Show(_hole.Area.center, _hole.Area.size * 0.5f, HoleText, isFirst);

        return true;
    }

    private void FollowCrates(bool isQuiet)
    {
        CrateRowView row = _zone.ClearableRow;

        if (row == null)
        {
            _crateCall.Hide();
            return;
        }

        float strength = Mathf.Clamp01(1f - (_shakeAge / ShakeSeconds));
        row.Shake(Mathf.Sin(_shakeAge * ShakeSpeed) * ShakeDegrees * strength);

        if (isQuiet)
        {
            _crateCall.Hide();
            return;
        }

        bool isFirst = _game.StageIndex == 0;
        _crateCall.Show(row.TagPoint, s_crateRadius * _zone.ViewRatio, isFirst ? CrateText : null, isFirst);
    }
}
