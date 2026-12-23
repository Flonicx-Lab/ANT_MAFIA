using System.Collections.Generic;
using UnityEngine;

// 산 옛 주인들이 저마다 하는 일로 달을 돕고, 달이 빛나면 개미와 함께 붙들어 구멍에 밟아 넣는 모습을 맡는다.
public class HenchmanCrewView : MonoBehaviour
{
    private const float RoachReach = 1f; // 몸이 지나간 자리의 돈을 남김없이 쓴다
    private const float RoachDustWidth = 1.6f;
    private const float StagDustWidth = 2.2f;
    private const int FoundCoins = 3; // 바퀴벌레가 찾아낸 돈이 달리는 길에 고르게 눕는다

    [SerializeField] private HenchmanOffersView _offers;
    [SerializeField] private HenchmanView[] _views; // Henchman 순서다
    [SerializeField] private HenchmanStrikeView _strikes;
    [SerializeField] private OwnerCryView _cry;
    [SerializeField] private MoonBridgeView _bridge;
    [SerializeField] private HoleView _hole;
    [SerializeField] private CoinFieldView _coins;
    [SerializeField] private GroundDustView _dust;

    private HenchmanMover[] _movers;
    private HenchmanWork _work;
    private HenchmanHold _hold;
    private HenchmanSounds _sounds;
    private HeistManager _heist;
    private LootBiteView _moon; // 구멍을 지나 없어질 때까지 잡고 있는다

    private void OnEnable() => _offers.Hired += OnOffersHired;

    private void OnDisable() => _offers.Hired -= OnOffersHired;

    private void OnDestroy() => Unsubscribe();

    public void Begin(HeistManager heist)
    {
        Unsubscribe();
        _heist = heist;
        _moon = null;
        _work = new HenchmanWork(_bridge, _hole, _coins);
        _hold = new HenchmanHold(_bridge, _hole);
        _sounds = new HenchmanSounds();
        _movers = new HenchmanMover[_views.Length];

        for (int i = 0; i < _views.Length; i++)
        {
            _movers[i] = new HenchmanMover(_views[i], (Henchman)i == Henchman.Fly);
            _views[i].gameObject.SetActive(false);
        }

        _offers.Begin(heist);
        heist.Shop.Henchmen.Struck += OnHenchmenStruck;
        heist.Shop.Henchmen.Delivered += OnHenchmenDelivered;
        heist.Shop.Henchmen.Found += OnHenchmenFound;
    }

    // 장물과 다리가 이번 프레임의 자리에 놓인 뒤, 뜯긴 자리를 파기 전에 부른다.
    public void Follow(IReadOnlyList<LootBiteView> loots)
    {
        _offers.Follow();
        FindMoon(loots);

        // 달이 놓이기 전에는 다리도 부하도 없다.
        if (_bridge.Curve == null)
        {
            return;
        }

        foreach (Henchman henchman in _heist.Shop.Henchmen.Hired)
        {
            Follow(henchman, _heist.Shop.Henchmen.FindJob(henchman));
        }

        if (_moon != null)
        {
            HenchmanJob stag = _heist.Shop.Henchmen.FindJob(Henchman.Stag);
            _moon.RaisedHeight = stag == null ? 0f : HenchmanWork.FindMoonRaise(stag);
            _strikes.Follow(_heist.Shop.Henchmen, _movers[(int)Henchman.Fly].View.Foot);
        }
    }

    private void Follow(Henchman henchman, HenchmanJob job)
    {
        HenchmanMover mover = _movers[(int)henchman];
        Vector2 previous = mover.View.Foot;
        HenchmanStage stage = FindStage(henchman, job);
        mover.View.gameObject.SetActive(true);
        mover.Follow(stage, FindPose(stage, henchman, job), _bridge.Curve);
        _sounds.Follow(henchman, job);

        if (henchman == Henchman.Roach && stage == HenchmanStage.Working && job.HasStruck)
        {
            _coins.Sweep(previous, mover.View.Foot, RoachReach);
        }
    }

    private HenchmanStage FindStage(Henchman henchman, HenchmanJob job)
    {
        if (_moon == null || (_moon.Lift.IsTrampled && !_moon.Lift.IsStomping))
        {
            return HenchmanStage.Watching;
        }

        if (_moon.Lift.IsTrampled)
        {
            return HenchmanStage.Trampling;
        }

        // 하던 한 번은 마저 하고 모인다.
        if (job.HasArrived && !job.IsWorking && !_moon.Loot.CanBeBitten)
        {
            return HenchmanStage.Holding;
        }

        bool needsBridge = henchman is Henchman.Mantis or Henchman.Stag;

        return needsBridge && !_bridge.IsComplete ? HenchmanStage.WaitingForBridge : HenchmanStage.Working;
    }

    private HenchmanPose FindPose(HenchmanStage stage, Henchman henchman, HenchmanJob job)
    {
        return stage switch
        {
            HenchmanStage.WaitingForBridge => _hold.FindWaiting(henchman),
            HenchmanStage.Working => _work.Find(henchman, job),
            HenchmanStage.Holding => _hold.FindHolding(henchman),
            HenchmanStage.Trampling => _hold.FindTrampling(henchman),
            _ => _hold.FindWatching(henchman)
        };
    }

    private void FindMoon(IReadOnlyList<LootBiteView> loots)
    {
        foreach (LootBiteView loot in loots)
        {
            if (loot.Loot.Kind == LootKind.Moon)
            {
                _moon = loot;
                _work.Moon = loot;
                _hold.Moon = loot;
            }
        }
    }

    private void OnOffersHired(Henchman henchman, Vector2 point)
    {
        HenchmanMover mover = _movers[(int)henchman];
        mover.View.gameObject.SetActive(true);
        mover.Appear(point, (float)_heist.Shop.Henchmen.FindJob(henchman).ArriveSeconds);
        _dust.Show(point, StagDustWidth);
        _cry.SayHired(henchman, mover.View);
    }

    private void OnHenchmenStruck(Henchman henchman)
    {
        switch (henchman)
        {
            case Henchman.Fly:
                _strikes.Pluck(_moon, _work.FlyContact);
                break;
            case Henchman.Mantis:
                _strikes.Cut(_moon, _work.MantisContact);
                break;
            case Henchman.Roach:
                _dust.Show(_movers[(int)henchman].View.Foot, RoachDustWidth);
                break;
            case Henchman.Stag:
                _strikes.Heave(_moon, _work.StagContact);
                break;
        }
    }

    private void OnHenchmenDelivered(decimal amount) => _coins.Launch(amount, _hole.Center, false);

    // 발밑에서 파헤친 돈이 앞길에 튀고, 달리며 그것까지 쓸어 온다.
    private void OnHenchmenFound(decimal amount)
    {
        Rect field = _coins.Field;
        Vector2 foot = _movers[(int)Henchman.Roach].View.Foot;

        for (int i = 0; i < FoundCoins; i++)
        {
            float x = Mathf.Lerp(field.xMax, field.xMin, (i + 0.5f) / FoundCoins);
            _coins.Spill(amount / FoundCoins, foot, new Vector2(x, foot.y), false);
        }
    }

    private void Unsubscribe()
    {
        if (_heist == null)
        {
            return;
        }

        _heist.Shop.Henchmen.Struck -= OnHenchmenStruck;
        _heist.Shop.Henchmen.Delivered -= OnHenchmenDelivered;
        _heist.Shop.Henchmen.Found -= OnHenchmenFound;
    }
}
