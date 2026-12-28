using System.Collections.Generic;
using UnityEngine;

// 개미길의 큰 길과 장물마다의 갈래 위에 꿀을 바른다. 길이 바뀌면 꿀도 흘러서 따라간다.
public class HoneyRoadView : MonoBehaviour
{
    private const int PointCount = 14;
    private const int WidthKeyCount = 9;
    private const float FollowRate = 7f;
    private const float WidthMargin = 0.12f; // 개미 발이 꿀 밖으로 나가지 않는 여유다
    private const float BranchWidthRatio = 0.72f;
    private const float TaperStart = 0.6f; // 장물 밑으로 삐져나오지 않게 여기부터 가늘어진다
    private const float EndWidthRatio = 0.35f;
    private const float OpenStartRatio = 0.5f; // 구멍 쪽 끝도 가늘게 시작한다
    private const float OpenStartLength = 0.25f;
    private const float WaveRatio = 0.16f;
    private const float BendRatio = 0.04f;
    private const float MaxBend = 0.12f; // 더 휘면 개미가 꿀 밖을 걷는다
    private const float MaxWidth = 1.3f; // 개미 한두 마리 폭이다
    private const float FadeLength = 0.14f;

    // 시작과 끝이 열렸는지에 따른 네 가지다. 매 프레임 새로 만들지 않는다.
    private static readonly Gradient[] s_fades =
    {
        CreateFade(false, false), CreateFade(true, false), CreateFade(false, true), CreateFade(true, true)
    };

    [SerializeField] private LineRenderer _fillPrefab;
    [SerializeField] private LineRenderer _rimPrefab; // 모든 가장자리보다 먼저 그려 겹친 갈래의 속을 한 덩어리로 채운다

    private readonly List<Strand> _strands = new();
    private readonly Vector3[] _points = new Vector3[PointCount];
    private int _usedCount;

    private readonly struct Course
    {
        public readonly Vector2 From;
        public readonly Vector2 To;
        public readonly float Width;

        public Course(Vector2 from, Vector2 to, float width)
        {
            From = from;
            To = to;
            Width = width;
        }
    }

    private class Strand
    {
        public bool IsStartOpen; // 구멍 앞에서 시작한다
        public bool IsEndOpen; // 장물 앞에서 끝난다
        public LineRenderer Fill;
        public LineRenderer Rim;
        public Vector2 From;
        public Vector2 To;
        public float Width;
        public int Phase; // 갈래마다 다르게 일렁이게 한다
    }

    public void Follow(AntTraffic traffic, IReadOnlyList<LootBiteView> loots, float deltaSeconds)
    {
        // 장물이 모두 들리거나 없으면 다음 장물이 놓일 때까지 바른 꿀을 그대로 둔다.
        if (!HasStandingLoot(loots))
        {
            return;
        }

        _usedCount = 0;
        Cover(traffic.HoleTrail, traffic, loots, deltaSeconds);

        if (traffic.SecondHole != null)
        {
            Cover(traffic.FarTrail, traffic, loots, deltaSeconds);
        }

        for (int i = _usedCount; i < _strands.Count; i++)
        {
            Shrink(_strands[i], deltaSeconds);
        }
    }

    private static bool HasStandingLoot(IReadOnlyList<LootBiteView> loots)
    {
        foreach (LootBiteView loot in loots)
        {
            if (!loot.Loot.IsBeingLifted && !loot.Loot.IsJammed)
            {
                return true;
            }
        }

        return false;
    }

    private void Cover(AntTrail trail, AntTraffic traffic, IReadOnlyList<LootBiteView> loots, float deltaSeconds)
    {
        bool hasMainRoad = false;
        int mainIndex = _usedCount++;
        float width = Mathf.Min((trail.HalfWidth + WidthMargin) * 2f, MaxWidth);

        foreach (LootBiteView loot in loots)
        {
            if (traffic.FindTrail(loot.Loot) != trail || loot.Loot.IsBeingLifted || loot.Loot.IsJammed)
            {
                continue;
            }

            Vector2 goal = loot.GroundPoint;
            bool usesMainRoad = trail.IsOnTheWay(trail.Start, goal);
            hasMainRoad |= usesMainRoad;
            Strand branch = GetStrand(_usedCount++);
            branch.IsStartOpen = !usesMainRoad;
            branch.IsEndOpen = true;
            Vector2 start = usesMainRoad ? trail.Fork : trail.Start;
            Move(branch, new Course(start, goal, width * BranchWidthRatio), deltaSeconds);
        }

        Strand main = GetStrand(mainIndex);
        main.IsStartOpen = true;
        main.IsEndOpen = false;
        Vector2 end = hasMainRoad ? trail.Fork : trail.Start;
        Move(main, new Course(trail.Start, end, hasMainRoad ? width : 0f), deltaSeconds);
    }

    private Strand GetStrand(int index)
    {
        while (_strands.Count <= index)
        {
            _strands.Add(new Strand
            {
                Phase = _strands.Count,
                Fill = Instantiate(_fillPrefab, transform),
                Rim = Instantiate(_rimPrefab, transform)
            });
        }

        return _strands[index];
    }

    private void Move(Strand strand, Course course, float deltaSeconds)
    {
        // 새로 생긴 갈래는 제자리에서 폭만 자란다.
        if (strand.Width <= 0f)
        {
            strand.From = course.From;
            strand.To = course.To;
        }

        float ratio = 1f - Mathf.Exp(-FollowRate * deltaSeconds);
        strand.From = Vector2.Lerp(strand.From, course.From, ratio);
        strand.To = Vector2.Lerp(strand.To, course.To, ratio);
        strand.Width = Mathf.Lerp(strand.Width, course.Width, ratio);
        Draw(strand);
    }

    private void Shrink(Strand strand, float deltaSeconds)
    {
        strand.Width = Mathf.MoveTowards(strand.Width, 0f, FollowRate * deltaSeconds);
        strand.Fill.enabled = strand.Rim.enabled = strand.Width > 0f;

        if (strand.Fill.enabled)
        {
            strand.Fill.widthMultiplier = strand.Width;
            strand.Rim.widthMultiplier = strand.Width;
        }
    }

    // 살짝 휘고 폭이 일렁이며 끝이 둥글어, 자로 그은 띠로 보이지 않는다.
    private void Draw(Strand strand)
    {
        Vector2 path = strand.To - strand.From;
        float length = path.magnitude;
        bool isVisible = strand.Width > 0.05f && length > 0.05f;
        strand.Fill.enabled = strand.Rim.enabled = isVisible;

        if (!isVisible)
        {
            return;
        }

        Vector2 side = new Vector2(-path.y, path.x) / length;

        for (int i = 0; i < PointCount; i++)
        {
            float ratio = i / (PointCount - 1f);
            float bend = Mathf.Sin(ratio * Mathf.PI) * Mathf.Sin((ratio * 7f) + strand.Phase) * length * BendRatio;
            _points[i] = strand.From + (path * ratio) + (side * Mathf.Clamp(bend, -MaxBend, MaxBend));
        }

        AnimationCurve curve = CreateWave(strand, length);
        Gradient fade = s_fades[(strand.IsStartOpen ? 1 : 0) + (strand.IsEndOpen ? 2 : 0)];
        strand.Fill.colorGradient = strand.Rim.colorGradient = fade;
        Apply(strand.Fill, curve, strand.Width);
        Apply(strand.Rim, curve, strand.Width);
    }

    private void Apply(LineRenderer line, AnimationCurve curve, float width)
    {
        line.positionCount = PointCount;
        line.SetPositions(_points);
        line.widthCurve = curve;
        line.widthMultiplier = width;
    }

    // 열린 끝은 서서히 사라져, 잘라 붙인 자국이 남지 않는다.
    private static Gradient CreateFade(bool isStartOpen, bool isEndOpen)
    {
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(isStartOpen ? 0f : 1f, 0f),
                new GradientAlphaKey(1f, FadeLength),
                new GradientAlphaKey(1f, 1f - FadeLength),
                new GradientAlphaKey(isEndOpen ? 0f : 1f, 1f)
            });

        return fade;
    }

    private static AnimationCurve CreateWave(Strand strand, float length)
    {
        var keys = new Keyframe[WidthKeyCount];

        for (int i = 0; i < WidthKeyCount; i++)
        {
            float ratio = i / (WidthKeyCount - 1f);
            float wave = Mathf.Sin((ratio * length * 1.7f) + (strand.Phase * 2.3f));
            float taper = strand.IsEndOpen ? Mathf.Lerp(1f, EndWidthRatio, Mathf.InverseLerp(TaperStart, 1f, ratio)) : 1f;
            taper *= strand.IsStartOpen ? Mathf.Lerp(OpenStartRatio, 1f, ratio / OpenStartLength) : 1f;
            keys[i] = new Keyframe(ratio, (1f + (wave * WaveRatio)) * taper);
        }

        return new AnimationCurve(keys);
    }
}
