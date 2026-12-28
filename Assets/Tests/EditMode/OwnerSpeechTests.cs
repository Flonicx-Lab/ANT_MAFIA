using System.Linq;
using NUnit.Framework;

// 주인의 말이 글자마다 제때 뜨고 알맞은 목소리로 나뉘는지 확인한다.
public class OwnerSpeechTests
{
    private const float LetterSeconds = 0.1f;

    [Test]
    public void 빈칸은_절반_문장_부호는_두_배_쉰다()
    {
        OwnerSpeech speech = new("가 나.다", LetterSeconds);

        float[] expected = { 0f, 0.1f, 0.15f, 0.25f, 0.45f };
        Assert.That(speech.Letters.Select(letter => letter.Seconds), Is.EqualTo(expected).Within(0.0001f));
        Assert.That(speech.Seconds, Is.EqualTo(0.55f).Within(0.0001f));
    }

    // 모음 아, 어, 오, 우, 으, 이, 에마다 부드러운 것, 터지는 것의 순서다.
    [TestCase('아', 0)]
    [TestCase('카', 1)]
    [TestCase('너', 2)]
    [TestCase('노', 4)]
    [TestCase('국', 7)]
    [TestCase('를', 8)]
    [TestCase('지', 11)]
    [TestCase('왜', 12)]
    [TestCase('세', 13)]
    public void 글자를_모음과_첫소리로_나눈다(char letter, int voiceIndex)
    {
        Assert.That(new OwnerSpeech(letter.ToString(), LetterSeconds).Letters[0].VoiceIndex, Is.EqualTo(voiceIndex));
    }

    [Test]
    public void 숫자와_달러_표시는_읽는_소리가_나고_기호는_조용하다()
    {
        int[] written = Voices("$1,280");
        int[] read = Voices("달일,이팔영");

        Assert.That(written, Is.EqualTo(read));
        Assert.That(written[2], Is.EqualTo(OwnerSpeech.Silent));
        Assert.That(written.Count(voice => voice == OwnerSpeech.Silent), Is.EqualTo(1));
    }

    [Test]
    public void 묻는_말은_끝이_오르고_보통_말은_내려간다()
    {
        float[] asking = Pitches("안 돼요?");
        float[] telling = Pitches("안 돼요.");

        Assert.That(asking[2], Is.GreaterThan(asking[1]));
        Assert.That(asking[1], Is.GreaterThan(asking[0]));
        Assert.That(telling[2], Is.LessThan(telling[0]));
    }

    [Test]
    public void 외치는_말은_크고_높다()
    {
        OwnerSpeech shouting = new("안돼!", LetterSeconds);
        OwnerSpeech telling = new("안돼.", LetterSeconds);

        Assert.That(shouting.VolumeRatio, Is.GreaterThan(telling.VolumeRatio));
        Assert.That(shouting.Letters[0].Pitch, Is.GreaterThan(telling.Letters[0].Pitch));
    }

    private static int[] Voices(string line)
    {
        return new OwnerSpeech(line, LetterSeconds).Letters.Select(letter => letter.VoiceIndex).ToArray();
    }

    private static float[] Pitches(string line)
    {
        return new OwnerSpeech(line, LetterSeconds).Letters
            .Where(letter => letter.VoiceIndex != OwnerSpeech.Silent).Select(letter => letter.Pitch).ToArray();
    }
}
