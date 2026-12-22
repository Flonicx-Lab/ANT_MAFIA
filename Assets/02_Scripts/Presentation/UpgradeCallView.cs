using UnityEngine;

// 돈이 모여 넓힐 수 있게 된 구역의 단추나 구멍 가운데 하나를 가리켜 누르게 이끈다.
public class UpgradeCallView : MonoBehaviour
{
    private const string ZoneText = "구역을 넓혀라!";
    private const string HoleText = "구멍을 넓혀라!";
    private const float WidenPeriodSeconds = 2.4f;
    private const float WidenSeconds = 0.55f;
    private const float JamSeconds = 1.5f; // 잠깐 겹친 줄에는 부르지 않는다
    private const float JamQueueRatio = 0.2f;
    private const float ButtonRadiusRatio = 0.6f; // 고리가 단추 밖으로 나와 보이는 크기다

    [SerializeField] private ZoneView _zone;
    [SerializeField] private HoleView _hole;
    [SerializeField] private CallView _zoneCall;
    [SerializeField] private CallView _holeCall;

    private HeistGame _game;
    private float _widenAge;
    private float _jamSeconds;

    // 넓혀서 풀리는 줄이다. 통째로 든 장물이 막은 동안은 넓혀도 그대로라 세지 않는다.
    private bool IsJammed => !_game.IsHoleBlocked
        && _game.HoleQueue.Count > 1 + (_game.Ants.Count * JamQueueRatio);

    public void Begin(HeistGame game)
    {
        _game = game;
        _jamSeconds = 0f;
    }

    // 장물을 훔치라고 부르는 동안에는 물러난다. 한 번에 하나만 가리키고, 구역이 구멍보다 먼저다.
    public void Follow(bool isStealing, float deltaSeconds)
    {
        _widenAge = Mathf.Repeat(_widenAge + deltaSeconds, WidenPeriodSeconds);
        _jamSeconds = IsJammed ? _jamSeconds + deltaSeconds : Mathf.Max(0f, _jamSeconds - deltaSeconds);
        _jamSeconds = Mathf.Min(_jamSeconds, JamSeconds * 2f);
        bool isZoneCalled = FollowZone(isStealing);
        FollowHole(isStealing || isZoneCalled);
    }

    private bool FollowZone(bool isQuiet)
    {
        if (isQuiet || _zone.ExpandButtonArea is not Rect area)
        {
            _zoneCall.Hide();
            return false;
        }

        bool isFirst = _game.StageIndex == 0;
        _zoneCall.Show(area.center, area.size * ButtonRadiusRatio, isFirst ? ZoneText : null, isFirst);

        return true;
    }

    private void FollowHole(bool isQuiet)
    {
        bool canWiden = _zone.CanWidenHole && !isQuiet;

        if (canWiden && _widenAge < WidenSeconds)
        {
            _hole.Widen();
        }

        if (!canWiden || _jamSeconds < JamSeconds)
        {
            _holeCall.Hide();
            return;
        }

        bool isFirst = _game.Levels.GetCount(HeistPurchase.HoleWidth) == 0;
        _holeCall.Show(_hole.Area.center, _hole.Area.size * 0.5f, HoleText, isFirst);
    }
}
