using UnityEngine;

// 넓힐 수 있게 된 구멍이 스스로 들썩이고, 줄이 막히면 누르게 이끈다.
public class UpgradeCallView : MonoBehaviour
{
    private const string HoleText = "구멍을 넓혀라!";
    private const float ShakePeriodSeconds = 2.4f;
    private const float ShakeSeconds = 0.55f;
    private const float JamSeconds = 1.5f; // 잠깐 겹친 줄에는 부르지 않는다
    private const float JamQueueRatio = 0.2f;

    [SerializeField] private ZoneView _zone;
    [SerializeField] private HoleView _hole;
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
        FollowHole(isStealing);
    }

    private void FollowHole(bool isQuiet)
    {
        bool canWiden = _zone.CanWidenHole;

        if (canWiden && _shakeAge < ShakeSeconds)
        {
            _hole.Widen();
        }

        if (isQuiet || !canWiden || _jamSeconds < JamSeconds)
        {
            _holeCall.Hide();
            return;
        }

        bool isFirst = _game.Levels.GetCount(HeistPurchase.HoleWidth) == 0;
        _holeCall.Show(_hole.Area.center, _hole.Area.size * 0.5f, HoleText, isFirst);
    }
}
