using System.Collections.Generic;
using UnityEngine;

// 치즈에서 퍼지는 냄새와 벌집에서 흐른 꿀이 땅 어디까지 닿는지 보여 준다.
public class LootAuraView : MonoBehaviour
{
    private const int WispCount = 9;
    private const int WispPoints = 20;
    private const float WispSeconds = 3.2f;
    private const float WispLength = 1.7f;
    private const float WispWave = 0.13f;
    private const float WispWaveSpeed = 3f;
    private const float WispRise = 0.45f; // 땅에서 살짝 떠오르며 퍼진다
    private const float WispAlpha = 0.42f;
    private const int StreamCount = 5;
    private const int StreamPoints = 10;
    private const float StreamWidth = 0.5f;
    private const float StreamShortest = 0.4f; // 닿는 거리에서 잰 가장 짧은 줄기와 긴 줄기의 비율이다
    private const float StreamLongest = 0.8f;
    private const float PoolHalfLength = 0.75f; // 첫 줄기는 벌집 밑에 고인 웅덩이다
    private const float PoolWidth = 1.15f;
    private const float StreamBend = 0.16f;
    private const float FlowSeconds = 1.4f;
    private const float DryRatio = 0.35f; // 꿀이 이만큼 남았을 때부터 마르며 옅어진다
    private const float GoldenAngle = 137.5f; // 줄기가 한 방향으로 몰리지 않고 서로 어긋난다
    private const float GroundDepth = 0.6f; // 비스듬히 본 땅이라 앞뒤가 짧다
    private const float Spread = 0.618f;

    [SerializeField] private LineRenderer _wispPrefab;
    [SerializeField] private LineRenderer _honeyFillPrefab;
    [SerializeField] private LineRenderer _honeyRimPrefab;

    private readonly List<LineRenderer> _wisps = new();
    private readonly List<LineRenderer> _streams = new(); // 줄기마다 속과 가장자리가 차례로 있다
    private readonly Vector3[] _wispPath = new Vector3[WispPoints];
    private readonly Vector3[] _streamPath = new Vector3[StreamPoints];
    private HeistManager _heist;
    private HeistTuning _tuning;
    private Loot _shownHive;
    private float _flowRatio;
    private float _age;

    public void Begin(HeistManager heist, HeistTuning tuning)
    {
        _heist = heist;
        _tuning = tuning;

        for (int i = 0; i < WispCount; i++)
        {
            _wisps.Add(Instantiate(_wispPrefab, transform));
        }

        for (int i = 0; i < StreamCount; i++)
        {
            _streams.Add(Instantiate(_honeyFillPrefab, transform));
            _streams.Add(Instantiate(_honeyRimPrefab, transform));
        }
    }

    public void Follow(IReadOnlyList<LootBiteView> loots, float deltaSeconds)
    {
        _age += deltaSeconds;
        LootBiteView cheese = FindCheese(loots);

        for (int i = 0; i < _wisps.Count; i++)
        {
            _wisps[i].enabled = cheese != null;

            if (cheese != null)
            {
                DrawWisp(i, cheese.RemainingCenter);
            }
        }

        FollowHoney(deltaSeconds);
    }

    // 떨어지는 중이거나 들려 가는 치즈는 냄새를 풍기지 않는다.
    private static LootBiteView FindCheese(IReadOnlyList<LootBiteView> loots)
    {
        foreach (LootBiteView loot in loots)
        {
            if (loot.Loot.Kind == LootKind.Cheese && loot.IsLanded && !loot.Loot.IsBeingLifted
                && loot.Loot.RemainingPieces > 0)
            {
                return loot;
            }
        }

        return null;
    }

    private static Vector2 FindDirection(int index)
    {
        float angle = index * GoldenAngle * Mathf.Deg2Rad;

        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * GroundDepth);
    }

    private void DrawWisp(int index, Vector2 center)
    {
        LineRenderer wisp = _wisps[index];
        float progress = Mathf.Repeat((_age / WispSeconds) + (index * Spread), 1f);
        Vector2 direction = FindDirection(index);
        Vector2 side = Vector2.Perpendicular(direction).normalized;
        float head = progress * (float)_tuning.AromaRadius;

        for (int i = 0; i < WispPoints; i++)
        {
            float ratio = i / (WispPoints - 1f);
            float reach = Mathf.Max(0f, head - (WispLength * (1f - ratio)));
            float wave = Mathf.Sin((reach * 4f) - (_age * WispWaveSpeed) + index) * WispWave;
            _wispPath[i] = center + (direction * reach) + (side * wave) + (Vector2.up * (WispRise * progress));
        }

        wisp.positionCount = WispPoints;
        wisp.SetPositions(_wispPath);
        Color color = _wispPrefab.startColor;
        color.a = Mathf.Sin(progress * Mathf.PI) * WispAlpha;
        wisp.endColor = color;
        color.a = 0f;
        wisp.startColor = color;
    }

    // 벌집을 다 뜯어도 꿀은 마를 때까지 그 자리에 남는다.
    private void FollowHoney(float deltaSeconds)
    {
        Loot hive = _heist.Ant.Aura.HoneySource;

        if (hive != _shownHive)
        {
            _shownHive = hive;
            _flowRatio = 0f;
        }

        _flowRatio = Mathf.Clamp01(_flowRatio + (deltaSeconds / FlowSeconds));
        float dry = Mathf.Clamp01((float)_heist.Ant.Aura.HoneyRatio / DryRatio);

        for (int i = 0; i < StreamCount; i++)
        {
            LineRenderer fill = _streams[i * 2];
            LineRenderer rim = _streams[(i * 2) + 1];
            fill.enabled = rim.enabled = hive != null;

            if (hive == null)
            {
                continue;
            }

            ShapeStream(i, new Vector2((float)hive.X, (float)hive.Y));
            float width = i == 0 ? PoolWidth : StreamWidth;
            Apply(fill, width, dry);
            Apply(rim, width, dry);
        }
    }

    // 줄기마다 길이와 휜 쪽이 달라, 자로 그은 별 모양이 되지 않는다.
    private void ShapeStream(int index, Vector2 center)
    {
        if (index == 0)
        {
            ShapePool(center);
            return;
        }

        Vector2 direction = FindDirection(index);
        Vector2 side = Vector2.Perpendicular(direction).normalized;
        float length = Mathf.Lerp(StreamShortest, StreamLongest, Mathf.Repeat(index * Spread, 1f)) * (float)_tuning.HoneyRadius;
        length *= Mathf.SmoothStep(0f, 1f, _flowRatio);

        for (int i = 0; i < StreamPoints; i++)
        {
            float ratio = i / (StreamPoints - 1f);
            float bend = Mathf.Sin((ratio * Mathf.PI * 1.5f) + index) * StreamBend * ratio * length;
            _streamPath[i] = center + (direction * (ratio * length)) + (side * bend);
        }
    }

    private void ShapePool(Vector2 center)
    {
        float half = PoolHalfLength * Mathf.SmoothStep(0f, 1f, _flowRatio);

        for (int i = 0; i < StreamPoints; i++)
        {
            float ratio = i / (StreamPoints - 1f);
            _streamPath[i] = center + new Vector2(Mathf.Lerp(-half, half, ratio), Mathf.Sin(ratio * 5f) * StreamBend * half);
        }
    }

    private void Apply(LineRenderer line, float width, float dry)
    {
        line.positionCount = StreamPoints;
        line.SetPositions(_streamPath);
        line.widthMultiplier = width * Mathf.Clamp01(_flowRatio * 2f);
        line.startColor = line.endColor = new Color(1f, 1f, 1f, dry);
    }
}
