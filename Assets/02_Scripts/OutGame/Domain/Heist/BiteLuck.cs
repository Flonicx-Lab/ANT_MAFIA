using System;

// 한 번 깨물어 난 행운이다. 화면이 그 개미를 알아보게 보이는 데만 쓰고 저장하지 않는다.
[Flags]
public enum BiteLuck
{
    None = 0,
    Golden = 1, // 조각이 몇 배 값이다
    Big = 2 // 급소를 물어 몇 배로 뜯었다
}
