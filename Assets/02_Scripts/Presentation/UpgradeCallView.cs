using UnityEngine;

// 통째로 든 장물이 굴에 걸렸는데 넓힐 수 있으면 구멍을 가리켜 누르게 이끈다.
public class UpgradeCallView : MonoBehaviour
{
    private const string HoleText = "개미굴을 넓혀라!";

    [SerializeField] private ZoneView _zone;
    [SerializeField] private HoleView _hole;
    [SerializeField] private CallView _holeCall;

    private HeistGame _game;

    private bool HasJam
    {
        get
        {
            foreach (Loot loot in _game.Loots)
            {
                if (loot.IsJammed)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public void Begin(HeistGame game) => _game = game;

    // 장물을 훔치라고 부르는 동안에는 물러난다.
    public void Follow(bool isStealing)
    {
        if (isStealing || !_zone.CanWidenHole || !HasJam)
        {
            _holeCall.Hide();
            return;
        }

        bool isFirst = _game.Levels.GetCount(HeistPurchase.HoleWidth) == 0;
        _holeCall.Show(_hole.Area.center, _hole.Area.size * 0.5f, HoleText, isFirst);
    }
}
