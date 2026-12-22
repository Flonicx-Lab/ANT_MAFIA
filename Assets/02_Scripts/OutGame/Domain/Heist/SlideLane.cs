using System.Collections.Generic;

// 미끄럼틀 위의 짐을 굴리고, 구멍 앞에 먼저 온 개미와의 차례를 지킨다.
public class SlideLane
{
    private readonly List<SlideCargo> _cargos = new();

    // 먼저 내려놓은 짐이 앞이다. 모두 같은 시간을 구르므로 닿는 차례도 같다.
    public IReadOnlyList<SlideCargo> Cargos => _cargos;

    // 다음에 구멍이 받을 차례가 개미가 아니라 미끄럼틀의 짐이면 참이다.
    public bool IsNext => _cargos.Count > 0 && _cargos[0].IsWaiting && _cargos[0].AntsAhead == 0;

    public int NextPieces => _cargos[0].Pieces;

    public void Add(decimal amount, double seconds, int pieces = 0)
    {
        _cargos.Add(new SlideCargo(amount, seconds, pieces));
    }

    public void Advance(double seconds, int queuedAntCount)
    {
        foreach (SlideCargo cargo in _cargos)
        {
            if (cargo.Roll(seconds))
            {
                cargo.Wait(queuedAntCount);
            }
        }
    }

    public decimal TakeNext(decimal priceRatio = 1m)
    {
        SlideCargo cargo = _cargos[0];
        cargo.Pay(priceRatio);
        _cargos.RemoveAt(0);

        return cargo.PaidAmount;
    }

    public void LetAntPass() => _cargos.ForEach(cargo => cargo.LetAntPass());
}
