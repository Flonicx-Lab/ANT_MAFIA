// 판이 끝났는지와 끝날 때 생긴 돈을 들고 있다.
public class HeistEnding
{
    public bool IsFinished { get; private set; }

    // 달이 들어가며 바닥에 생긴 돈의 값이다. 이어 연 판에서는 0이다.
    public decimal FinalAmount { get; private set; }

    public void Finish(decimal finalAmount)
    {
        FinalAmount = finalAmount;
        IsFinished = true;
    }

    public void Restore(bool isFinished) => IsFinished = isFinished;
}
