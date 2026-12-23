using UnityEngine;

// 달 부하의 타격이 달에 남기는 것을 보인다. 떼어 낸 조각은 엔진의 시계에 맞춰 구멍에 닿는다.
public class HenchmanStrikeView : MonoBehaviour
{
    private const int FlyingOrder = 700; // 달과 개미보다 앞이다
    private const int CutCrumbs = 16;
    private const int HeaveCrumbs = 8;
    private const float CutShakePixels = 7f; // 1280x720 기준이다
    private const float HeaveShakePixels = 5f;
    private const float CutSeconds = 0.2f;
    private const float CutWidth = 1.1f;
    private const float ChunkArc = 3.2f;
    private const float ChunkTurnDegrees = 420f;
    private static readonly Vector2 s_carryOffset = new(-0.45f, -0.1f); // 앞발이 쥔 자리다
    // 두 낫이 위에서 아래로 긋는 자리를 달 크기에 곱해 잰다.
    private static readonly Vector2 s_cutTop = new(0.2f, 0.5f);
    private static readonly Vector2 s_cutBottom = new(-0.22f, -0.42f);
    private static readonly Vector2 s_cutGap = new(-0.13f, 0.02f);

    [SerializeField] private SpriteRenderer _carried; // 파리가 나르는 조각이다
    [SerializeField] private SpriteRenderer _chunk; // 사마귀가 베어 낸 덩어리다
    [SerializeField] private CrumbView _crumbs;
    [SerializeField] private ZoneView _zone;
    [SerializeField] private HoleView _hole;
    [SerializeField] private Material _strokeMaterial;
    [SerializeField] private Color _cutColor = new(1f, 0.97f, 0.85f, 1f);

    private BrushRing[] _cuts;
    private Vector2 _chunkStart;
    private Vector2 _cutCenter;
    private Vector2 _cutSize;
    private float _cutAge = CutSeconds;

    private void Awake()
    {
        _cuts = new[]
        {
            new BrushRing("CutA", transform, _strokeMaterial), new BrushRing("CutB", transform, _strokeMaterial)
        };
        _carried.sortingOrder = FlyingOrder;
        _chunk.sortingOrder = FlyingOrder;
        _carried.enabled = false;
        _chunk.enabled = false;
    }

    // 파리가 작은 조각 하나를 떼었다.
    public void Pluck(LootBiteView moon, Vector2 point)
    {
        moon.AddBite(point);
        _crumbs.Tear(point, moon.GroundPoint.y, moon.CrumbColor);
    }

    // 낫 두 개가 달을 크게 베었다.
    public void Cut(LootBiteView moon, Vector2 point)
    {
        moon.AddBite(point);
        _chunkStart = point;
        _cutCenter = point;
        _cutSize = moon.RemainingSize;
        _cutAge = 0f;
        _crumbs.Burst(point, moon.GroundPoint.y, CutCrumbs, moon.CrumbColor);
        _zone.Shake(CutShakePixels);
    }

    // 뿔이 달을 밑에서 받아 올렸다.
    public void Heave(LootBiteView moon, Vector2 point)
    {
        _crumbs.Burst(point, moon.GroundPoint.y, HeaveCrumbs, moon.CrumbColor);
        _zone.Shake(HeaveShakePixels);
    }

    public void Follow(HenchmanCrew crew, Vector2 flyFoot)
    {
        _cutAge += Time.deltaTime;
        ShowCuts();
        float carried = FindFlightRatio(crew.FindJob(Henchman.Fly), (float)HenchmanCrew.FlyFlightSeconds);
        _carried.enabled = carried < 1f;
        _carried.transform.position = flyFoot + s_carryOffset;
        float thrown = FindFlightRatio(crew.FindJob(Henchman.Mantis), (float)HenchmanCrew.ChunkFlightSeconds);
        _chunk.enabled = thrown < 1f;
        Vector2 arc = Vector2.up * (ChunkArc * Mathf.Sin(thrown * Mathf.PI));
        _chunk.transform.SetPositionAndRotation(
            Vector2.Lerp(_chunkStart, _hole.Center, thrown) + arc, Quaternion.Euler(0f, 0f, ChunkTurnDegrees * thrown));
    }

    // 나르는 중이 아니면 1이다.
    private static float FindFlightRatio(HenchmanJob job, float seconds)
    {
        return job == null || !job.HasStruck
            ? 1f
            : Mathf.Clamp01((float)(job.ElapsedSeconds - job.StrikeSeconds) / seconds);
    }

    private void ShowCuts()
    {
        for (int i = 0; i < _cuts.Length; i++)
        {
            if (_cutAge >= CutSeconds)
            {
                _cuts[i].Hide();
                continue;
            }

            float ratio = _cutAge / CutSeconds;
            Vector2 shift = s_cutGap * i;
            Vector2 top = _cutCenter + Vector2.Scale(_cutSize, s_cutTop + shift);
            Vector2 bottom = _cutCenter + Vector2.Scale(_cutSize, s_cutBottom + shift);
            Color color = _cutColor;
            color.a *= 1f - (ratio * ratio);
            float width = CutWidth * (1f - (ratio * 0.5f));
            _cuts[i].DrawStroke(bottom, Vector2.Lerp(top, bottom, ratio * 0.6f), width, color);
        }
    }
}
