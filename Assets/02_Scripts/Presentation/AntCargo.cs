using UnityEngine;

// 개미 한 마리가 입과 배낭에 실은 조각을 들고 있다가 구멍, 꿀단지개미, 미끄럼틀에 넘긴다.
public class AntCargo
{
    public const float BigSize = 2f;

    private const int LuckyOrder = 1700; // 걷는 개미와 장물보다 앞이다

    private readonly AntBodyView _body;
    private readonly AntGearView _gear;
    private Sprite _art;
    private HoleView _luckHole;
    private BiteLuck _luck; // 화면에 보이기로 한 행운이다

    // 구멍이 낸 짐의 값이다. 물고 있는 동안에는 웃돈이 붙기 전 값이다.
    public decimal Amount { get; private set; }
    public bool IsHeld { get; private set; }

    // 행운을 문 개미가 무리에 묻히지 않게 한다.
    public int OrderBoost => IsHeld && _luck != BiteLuck.None ? LuckyOrder : 0;

    public AntCargo(AntBodyView body, AntGearView gear)
    {
        _body = body;
        _gear = gear;
        _body.ShowPieces(0);
    }

    // 뜯은 장물이 화면에서 이미 없어졌으면 loot는 null이고, 앞서 물었던 그림을 그대로 쓴다.
    public void Take(ColonyAnt ant, LootBiteView loot, HoleView hole)
    {
        _luck = PickLuck(ant.Luck, loot, hole);
        Sprite art = loot == null ? null : loot.CargoArt;
        art = _luck.HasFlag(BiteLuck.Golden) ? loot.GoldenCargoArt : art;

        if (art != null)
        {
            _art = art;
            _body.SetPieceArt(art);
        }

        IsHeld = true;
        Amount = ant.CargoAmount;
        _body.SetMouthOpen(true);
        bool isBig = _luck.HasFlag(BiteLuck.Big);
        _body.LuckSize = isBig ? BigSize : 1f;

        if (isBig)
        {
            _body.ShowPieces(1);
            _body.Stagger();
            return;
        }

        _body.ShowPieces(ant.CargoPieces - _gear.LoadBag(ant.CargoPieces, _art));
    }

    // 개미가 놀이판에서 빠져 짐이 구멍에 닿지 않는다. 맡아 둔 행운을 다음 개미에게 내준다.
    public void Abandon()
    {
        if (IsHeld && _luck != BiteLuck.None)
        {
            _luckHole.ReleaseLuck();
        }

        Empty();
    }

    public void Settle(decimal paidAmount) => Amount = paidAmount;

    // 받아 줄 꿀단지개미가 없으면 receiver는 null이다.
    public void Drop(Vector2 mouth, HoleView hole, HoneyPotAntView receiver)
    {
        if (!IsHeld)
        {
            return;
        }

        Empty();

        if (receiver == null)
        {
            hole.Drop(mouth, Amount, _art, _luck);
            return;
        }

        receiver.Catch(mouth, Amount, _art, _luck);
    }

    public void PutOn(SlideView slide, Vector2 mouth)
    {
        Empty();
        slide.Receive(mouth, _art);
    }

    // 행운을 문 개미는 화면에 한 마리만 있다. 금빛 조각 그림이 없는 장물은 금빛으로 보이지 않는다.
    private BiteLuck PickLuck(BiteLuck luck, LootBiteView loot, HoleView hole)
    {
        if (loot == null || loot.GoldenCargoArt == null)
        {
            luck &= ~BiteLuck.Golden;
        }

        _luckHole = hole;

        return luck != BiteLuck.None && hole.TryTakeLuck() ? luck : BiteLuck.None;
    }

    private void Empty()
    {
        IsHeld = false;
        _body.ShowPieces(0);
        _body.SetMouthOpen(false);
        _gear.EmptyBag();
    }
}
