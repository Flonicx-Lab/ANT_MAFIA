// 달 부하의 소리를 음원의 큰 소리가 화면의 타격과 겹치게 미리 튼다.
public class HenchmanSounds
{
    private static readonly SoundCue[] s_cues =
    {
        SoundCue.MoonFly, SoundCue.MoonMantis, SoundCue.MoonRoach, SoundCue.MoonStag
    };

    // 음원을 틀고 큰 소리가 날 때까지다. 음원을 바꾸면 함께 고친다.
    private static readonly double[] s_leadSeconds = { 0.1d, 0.12d, 0d, 0.6d };

    private readonly int[] _playedStrikes = new int[s_cues.Length];

    public void Follow(Henchman henchman, HenchmanJob job)
    {
        int index = (int)henchman;

        // 타격 전에 그만둔 한 번은 다음에 다시 낸다.
        if (!job.IsWorking)
        {
            _playedStrikes[index] = job.StrikeCount;
            return;
        }

        int strike = job.HasStruck ? job.StrikeCount : job.StrikeCount + 1;

        if (_playedStrikes[index] == strike || job.ElapsedSeconds < job.StrikeSeconds - s_leadSeconds[index])
        {
            return;
        }

        _playedStrikes[index] = strike;
        SoundPlayer.Instance.Play(s_cues[index]);
    }
}
