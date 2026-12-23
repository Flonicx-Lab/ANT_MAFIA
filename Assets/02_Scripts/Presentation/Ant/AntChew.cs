using UnityEngine;

// 개미 한 마리가 깨무는 동안의 몸짓과 부스러기가 튀는 때를 맡는다.
public class AntChew
{
    private const int RamCrumbs = 3;
    private const int PullCrumbs = 2;
    private const float NextBiteGap = 0.42f; // 강철 이빨이 함께 뜯는 옆자리까지다

    private readonly AntBodyView _body;
    private readonly CrumbView _crumbs;
    private double _biteSeconds;
    private int _pullTurns;

    // 장물을 미는 힘이다. 박으면 1까지 밀고, 당기면 -1까지 끌어온다.
    public float Push { get; private set; }

    public AntChew(AntBodyView body, CrumbView crumbs)
    {
        _body = body;
        _crumbs = crumbs;
    }

    // 다음 깨물기를 처음부터 센다.
    public void Reset() => _biteSeconds = 0d;

    // 문 자리를 뜯어낸다. 장물이 이미 없어졌으면 loot는 null이다. 강철 이빨이 없으면 nextSide가 0이다.
    public void Tear(LootBiteView loot, Vector2 mouth, float footY, float nextSide)
    {
        if (loot == null)
        {
            return;
        }

        _crumbs.Tear(mouth, footY, loot.CrumbColor);
        loot.AddBite(mouth);

        if (nextSide != 0f)
        {
            loot.AddBite(mouth + (Vector2.right * (NextBiteGap * nextSide)));
        }
    }

    public void Advance(double remainingSeconds, Vector2 mouth, float footY, LootBiteView loot)
    {
        if (_biteSeconds <= 0d)
        {
            _biteSeconds = System.Math.Max(remainingSeconds, 0.01d);
            _pullTurns = 0;
            _crumbs.Burst(mouth, footY, RamCrumbs, loot.CrumbColor);

            // 현금 가방은 자물쇠가 튀는 소리를 낸다.
            if (loot.Lock == null)
            {
                SoundPlayer.Instance.Play(SoundCue.Bite);
            }
        }

        float progress = Mathf.Clamp01(1f - (float)(remainingSeconds / _biteSeconds));
        _body.Bite(progress);
        Push = AntBodyView.CalculateBitePush(progress);
        int turns = _body.CountPullTurns(progress);

        if (turns > _pullTurns)
        {
            _pullTurns = turns;
            _crumbs.Burst(mouth, footY, PullCrumbs, loot.CrumbColor);
        }
    }
}
