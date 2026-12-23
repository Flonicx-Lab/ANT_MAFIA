using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 결산에서 첫 개미와 지금 군단을 놀이 화면의 개미 모습 그대로 같은 배율로 늘어놓는다.
public class ArmyView : MonoBehaviour
{
    private const float SharedRatio = 0.5f; // 달 부하가 곁에 설 때 개미가 쓰는 폭이다
    private const float LargestCellRatio = 0.6f; // 몇 마리 없어도 첫 개미보다 훨씬 커 보이지 않게 칸 높이에 곱한다
    private const float FootRatio = 0.2f; // 개미의 원점은 발이라 칸의 아래쪽에 둔다
    private const float FillRatio = 0.9f;
    private const float AntWidth = 1f;
    private const int AntOrder = 3001; // 결산 바탕보다 앞이다

    [SerializeField] private Camera _camera;
    [SerializeField] private HeistAntView[] _antPrefabs; // ColonyAntKind 순서다
    [SerializeField] private RectTransform _firstSlot;
    [SerializeField] private RectTransform _armySlot;
    [SerializeField] private ArmyBowView _henchmen;

    private readonly Vector3[] _corners = new Vector3[4];
    private Transform _first;
    private Transform _crew;

    // 캔버스가 자리를 잡은 뒤에 불러야 칸의 크기가 맞다. Reveal을 부를 때까지 보이지 않는다.
    public void Show(IReadOnlyList<ColonyAnt> ants, IReadOnlyList<Henchman> hired)
    {
        Canvas.ForceUpdateCanvases();
        Rect whole = FindWorldRect(_armySlot);
        // 캔버스의 자식으로 두면 캔버스 배율만큼 작아진다.
        _first = new GameObject("FirstAnt").transform;
        _crew = new GameObject("Crew").transform;
        float width = whole.width * (hired.Count > 0 ? SharedRatio : 1f);
        var army = new Rect(whole.position, new Vector2(width, whole.height));
        _henchmen.Show(hired, Rect.MinMaxRect(army.xMax, whole.yMin, whole.xMax, whole.yMax), _crew);
        int columns = FindColumns(ants.Count, army.size);
        int rows = Mathf.CeilToInt(ants.Count / (float)columns);
        float cell = FindCell(ants.Count, columns, army.size);
        float scale = cell * FillRatio / AntWidth;
        // 남는 자리는 네 쪽에 고르게 둔다.
        var corner = new Vector2(army.center.x - (cell * columns * 0.5f), army.center.y + (cell * rows * 0.5f));

        for (int i = 0; i < ants.Count; i++)
        {
            var place = new Vector2((i % columns) + 0.5f, -((i / columns) + 1f - FootRatio));
            Spawn(ants[i], corner + (place * cell), scale, _crew);
        }

        var firstAnt = new ColonyAnt(ColonyAntKind.Worker, 0d);
        Vector2 firstCenter = FindWorldRect(_firstSlot).center;
        Spawn(firstAnt, firstCenter + (Vector2.down * (cell * (0.5f - FootRatio))), scale, _first);
        _first.gameObject.SetActive(false);
        _crew.gameObject.SetActive(false);
    }

    public void RevealFirst() => _first.gameObject.SetActive(true);

    public void RevealCrew() => _crew.gameObject.SetActive(true);

    // 개미가 가장 크게 보이는 줄 나눔을 고른다.
    private static int FindColumns(int count, Vector2 size)
    {
        int best = 1;

        for (int columns = 2; columns <= count; columns++)
        {
            if (FindCell(count, columns, size) > FindCell(count, best, size))
            {
                best = columns;
            }
        }

        return best;
    }

    private static float FindCell(int count, int columns, Vector2 size)
    {
        int rows = Mathf.CeilToInt(count / (float)columns);

        return Mathf.Min(size.x / columns, size.y / rows, size.y * LargestCellRatio);
    }

    private void Spawn(ColonyAnt member, Vector2 position, float scale, Transform parent)
    {
        HeistAntView ant = Instantiate(_antPrefabs[(int)member.Kind], parent);
        ant.enabled = false;
        ant.GetComponentInChildren<AntBodyView>().ShowPieces(0);
        ant.transform.position = position;
        AntCapoView capo = ant.GetComponentInChildren<AntCapoView>();
        ant.GetComponentInChildren<AntSquadView>().Restore(member);
        ant.transform.localScale *= scale * capo.SizeRatio;
        SortingGroup group = ant.gameObject.AddComponent<SortingGroup>();
        group.sortingOrder = AntOrder;
        AntEvolutionView look = ant.GetComponentInChildren<AntEvolutionView>();
        look.Restore(member.Evolution);
        look.Follow(0f, AntState.Waiting);
    }

    private Rect FindWorldRect(RectTransform slot)
    {
        slot.GetWorldCorners(_corners);
        Vector2 min = _camera.ScreenToWorldPoint(RectTransformUtility.WorldToScreenPoint(_camera, _corners[0]));
        Vector2 max = _camera.ScreenToWorldPoint(RectTransformUtility.WorldToScreenPoint(_camera, _corners[2]));

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
