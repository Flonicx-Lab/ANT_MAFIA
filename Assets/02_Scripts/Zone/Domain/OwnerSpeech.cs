using System.Collections.Generic;

// 주인의 말 한 줄을 글자마다 뜨는 때와 목소리로 나눈다.
public class OwnerSpeech
{
    public const int Silent = -1;

    private const string DigitReadings = "영일이삼사오육칠팔구";
    private const char DollarReading = '달';
    private const char FirstSyllable = '가';
    private const char LastSyllable = '힣';
    private const int MedialCount = 21;
    private const int FinalCount = 28;
    private const float SpaceRatio = 0.5f;
    private const float MarkRatio = 2f;
    private const float RisePitch = 1.12f; // 묻는 말의 끝에서 두 번째 소리다
    private const float LastRisePitch = 1.22f;
    private const float ShoutPitch = 1.06f;
    private const float FallRatio = 0.06f; // 보통 말은 끝으로 갈수록 이만큼까지 낮아진다
    private const float CalmVolume = 0.85f;

    // 가운뎃소리 스물하나를 아, 어, 오, 우, 으, 이, 에 일곱으로 줄인다.
    private static readonly int[] s_vowels = { 0, 6, 0, 6, 1, 6, 1, 6, 2, 0, 6, 6, 2, 3, 1, 6, 5, 3, 4, 5, 5 };
    private static readonly HashSet<int> s_softInitials = new() { 2, 5, 6, 11 }; // ㄴ, ㄹ, ㅁ, ㅇ이다

    private readonly List<Letter> _letters = new();

    public IReadOnlyList<Letter> Letters => _letters;

    // 마지막 글자까지 다 뜨고 그 글자만큼 쉰 때다.
    public float Seconds { get; }

    // 외치는 말이 조금 크다.
    public float VolumeRatio { get; }

    // 목소리 번호는 모음마다 부드러운 것, 터지는 것의 순서다. 소리가 없으면 Silent다.
    public readonly struct Letter
    {
        public readonly float Seconds;
        public readonly int VoiceIndex;
        public readonly float Pitch;

        public Letter(float seconds, int voiceIndex, float pitch)
        {
            Seconds = seconds;
            VoiceIndex = voiceIndex;
            Pitch = pitch;
        }
    }

    public OwnerSpeech(string line, float letterSeconds)
    {
        int[] voices = System.Array.ConvertAll(line.ToCharArray(), FindVoice);
        int voicedCount = System.Array.FindAll(voices, voice => voice != Silent).Length;
        char last = line[^1];
        int voicedIndex = 0;

        for (int i = 0; i < line.Length; i++)
        {
            bool isVoiced = voices[i] != Silent;
            float pitch = isVoiced ? CalculatePitch(last, voicedIndex, voicedCount) : 1f;
            _letters.Add(new Letter(Seconds, voices[i], pitch));
            voicedIndex += isVoiced ? 1 : 0;
            Seconds += letterSeconds * FindRestRatio(line[i], isVoiced);
        }

        VolumeRatio = last == '!' ? 1f : CalmVolume;
    }

    // 숫자는 하나씩 읽고, 달러 표시는 달러의 첫 글자로 읽는다. 나머지 기호는 소리가 없다.
    private static int FindVoice(char letter)
    {
        if (letter == '$')
        {
            letter = DollarReading;
        }
        else if (letter is >= '0' and <= '9')
        {
            letter = DigitReadings[letter - '0'];
        }

        if (letter is < FirstSyllable or > LastSyllable)
        {
            return Silent;
        }

        int code = letter - FirstSyllable;
        int vowel = s_vowels[code / FinalCount % MedialCount];
        bool isSoft = s_softInitials.Contains(code / (FinalCount * MedialCount));

        return (vowel * 2) + (isSoft ? 0 : 1);
    }

    private static float FindRestRatio(char letter, bool isVoiced)
    {
        if (isVoiced)
        {
            return 1f;
        }

        return letter == ' ' ? SpaceRatio : MarkRatio;
    }

    private static float CalculatePitch(char last, int index, int count)
    {
        if (last == '?' && index >= count - 2)
        {
            return index == count - 1 ? LastRisePitch : RisePitch;
        }

        return last == '!' ? ShoutPitch : 1f - (FallRatio * index / count);
    }
}
