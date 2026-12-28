// 통째로 드는 장물 하나가 들리고, 구멍에 걸리고, 상자에 떨어지는 소리를 한 번씩 부른다.
public class LiftSound
{
    private bool _wasCarried;
    private bool _wasJammed;
    private bool _isFirstSteal; // 박자를 맞춰 처음 훔친 종류다
    private bool _isPressed; // 저절로 들린 것이 아니다
    private bool _isMoon;

    // 장물이 이번 프레임의 모습을 정한 뒤에 부른다.
    public void Follow(Loot loot, bool isCarried)
    {
        if (isCarried && !_wasCarried)
        {
            StartCarry(loot);
        }

        if (loot.IsJammed && !_wasJammed)
        {
            SoundPlayer.Instance.PlayLanding(loot.Kind);
        }

        _wasCarried = isCarried;
        _wasJammed = loot.IsJammed;
    }

    // 처음 훔친 장물은 떨어지는 동안 소리를 모두 끊어, 상자에 닿는 쿵이 크게 들리게 한다.
    public void BeginFall()
    {
        if (_isFirstSteal)
        {
            SoundPlayer.Instance.BeginSilence();
        }
    }

    public void EndFall()
    {
        if (_isFirstSteal)
        {
            SoundPlayer.Instance.EndSilence();
        }

        if (_isPressed)
        {
            SoundPlayer.Instance.Play(SoundCue.Thump);
        }
        else
        {
            SoundPlayer.Instance.PlayQuietly(SoundCue.Thump);
        }

        // 달이 상자에 닿으면 판이 끝난다.
        if (_isMoon)
        {
            SoundPlayer.Instance.PlayLanding(LootKind.Moon);
            SoundPlayer.Instance.Play(SoundCue.Cheer);
        }
    }

    // 구멍에 걸리면 엔진이 이 표시를 지우므로 들어 올릴 때 기억한다.
    private void StartCarry(Loot loot)
    {
        _isMoon = loot.Kind == LootKind.Moon;
        _isFirstSteal = loot.IsBeatLift;
        _isPressed = loot.IsBeatLift || loot.IsMarked;

        // 처음 훔칠 때의 북은 박자가 친다. 저절로 드는 것은 잦아서 상자에 닿는 소리만 낸다.
        if (_isPressed && !_isFirstSteal)
        {
            SoundPlayer.Instance.Play(SoundCue.BeatHit);
        }
    }
}
