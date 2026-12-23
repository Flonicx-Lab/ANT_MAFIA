using UnityEngine;

// 통째로 든 장물이 구멍 한가운데로 기울어 빨려 드는 동안의 자리, 기울기, 크기를 셈한다.
public readonly struct HoleSlide
{
    public const float EnterRatio = 0.4f; // 처진 끝이 구멍에 들어서는 때다
    public const float StartRatio = 0.35f; // 기울기 시작해 미끄러지기까지다

    private const float FallingWidth = 0.62f; // 통로의 두 기둥 사이다
    private const float FallingLength = 1.3f;
    private const float TipDegrees = 36f;
    private const float SlideDegrees = 62f;
    private const float RoundDegrees = 10f; // 둥근 달은 눕히지 않고 그대로 구멍에 얹힌다
    private const float LeadRatio = 0.3f; // 처진 끝이 구멍 가운데를 조금 지나게 한다
    private const float RoundRise = 0.3f; // 달은 이만큼 위로 솟아 걸린다

    public Vector2 Center { get; }
    public float Degrees { get; }
    public float Scale { get; }

    // 구멍 앞에서 다 기운 뒤부터 미끄러진다.
    public static float FindRatio(float tipRatio) => Mathf.Clamp01((tipRatio - StartRatio) / (1f - StartRatio));

    // 처진 끝이 구멍 턱에 닿은 뒤 rimRatio만큼 멈췄다가 마저 미끄러진다.
    public static float CatchOnRim(float slide, float rimRatio)
    {
        float moving = 1f - rimRatio;

        return slide < EnterRatio * moving ? slide / moving : Mathf.Max(EnterRatio, (slide - rimRatio) / moving);
    }

    // 통로에 세로로 들어맞는 배율과 그때 길이의 절반이다. 화면이 멀어지면 통로가 그 비율만큼 커진다.
    public static (float Scale, float HalfLength) FitInPassage(Vector2 size, float passageRatio)
    {
        float scale = Mathf.Min(1f, FallingWidth * passageRatio / size.y, FallingLength * passageRatio / size.x);

        return (scale, size.x * scale * 0.5f);
    }

    // tip은 구멍 앞에서 기운 만큼, slide는 빨려 든 만큼으로 0에서 1까지다. carried는 들고 온 장물의 가운데다.
    public HoleSlide(HoleView hole, Vector2 size, bool isRound, float tip, float slide, Vector2 carried)
    {
        float lastDegrees = isRound ? RoundDegrees : SlideDegrees;
        Degrees = Mathf.Lerp((isRound ? RoundDegrees : TipDegrees) * tip, lastDegrees, slide);
        Scale = Mathf.Lerp(1f, Mathf.Min(1f, hole.OpeningWidth / size.x), slide);

        Vector2 lastSize = size * Mathf.Min(1f, hole.OpeningWidth / size.x);
        float radians = lastDegrees * Mathf.Deg2Rad;
        Vector2 axis = new(Mathf.Cos(radians), Mathf.Sin(radians));
        Vector2 entry = hole.Center + (isRound ? new Vector2(0f, lastSize.y * RoundRise) : axis * (lastSize.x * LeadRatio));
        float halfHeight = ((lastSize.x * axis.y) + (lastSize.y * axis.x)) * 0.5f;
        float enter = Mathf.SmoothStep(0f, 1f, slide / EnterRatio);
        float sink = Mathf.Clamp01((slide - EnterRatio) / (1f - EnterRatio));
        Center = Vector2.Lerp(Vector2.Lerp(carried, entry, enter), hole.FindSunkPoint(halfHeight), sink * sink);
    }
}
