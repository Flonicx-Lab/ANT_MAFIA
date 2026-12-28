using System;

// 서버에서 받은 자료가 약속한 모양과 달라 쓸 수 없음을 알린다.
public class BrokenDataException : Exception
{
    public BrokenDataException(string message) : base(message)
    {
    }

    public BrokenDataException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
