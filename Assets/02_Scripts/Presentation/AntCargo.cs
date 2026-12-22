using UnityEngine;

// 개미 한 마리가 입과 배낭에 실은 조각을 들고 있다가 구멍, 꿀단지개미, 미끄럼틀에 넘긴다.
public class AntCargo
{
    private readonly AntBodyView _body;
    private readonly AntGearView _gear;
    private Sprite _art;

    // 구멍이 낸 짐의 값이다. 물고 있는 동안에는 웃돈이 붙기 전 값이다.
    public decimal Amount { get; private set; }
    public bool IsHeld { get; private set; }

    public AntCargo(AntBodyView body, AntGearView gear)
    {
        _body = body;
        _gear = gear;
        _body.ShowPieces(0);
    }

    // 뜯은 장물이 화면에서 이미 없어졌으면 art는 null이고, 앞서 물었던 그림을 그대로 쓴다.
    public void Take(ColonyAnt ant, Sprite art)
    {
        if (art != null)
        {
            _art = art;
            _body.SetPieceArt(art);
        }

        IsHeld = true;
        Amount = ant.CargoAmount;
        _body.SetMouthOpen(true);
        _body.ShowPieces(ant.CargoPieces - _gear.LoadBag(ant.CargoPieces, _art));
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
            hole.Drop(mouth, Amount, _art);
            return;
        }

        receiver.Catch(mouth, Amount, _art);
    }

    public void PutOn(SlideView slide, Vector2 mouth)
    {
        Empty();
        slide.Receive(mouth, _art);
    }

    private void Empty()
    {
        IsHeld = false;
        _body.ShowPieces(0);
        _body.SetMouthOpen(false);
        _gear.EmptyBag();
    }
}
