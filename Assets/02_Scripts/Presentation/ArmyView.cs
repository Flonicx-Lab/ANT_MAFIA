using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 결산에서 첫 개미와 지금 군단을 놀이 화면의 개미 모습 그대로 같은 배율로 늘어놓는다.
public class ArmyView : MonoBehaviour
{
    private const int WholeColumns = 12;
    private const int SharedColumns = 8; // 달 부하가 곁에 설 때다. 개미의 크기는 그대로다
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

    // 캔버스가 자리를 잡은 뒤에 불러야 칸의 크기가 맞다.
    public void Show(IReadOnlyList<ColonyAnt> ants, IReadOnlyList<Henchman> hired)
    {
        Canvas.ForceUpdateCanvases();
        Rect whole = FindWorldRect(_armySlot);
        int columns = hired.Count > 0 ? SharedColumns : WholeColumns;
        var army = new Rect(whole.position, new Vector2(whole.width * columns / WholeColumns, whole.height));
        _henchmen.Show(hired, Rect.MinMaxRect(army.xMax, whole.yMin, whole.xMax, whole.yMax));
        int rows = Mathf.Max(1, Mathf.CeilToInt(ants.Count / (float)columns));
        // 줄이 적어도 첫 개미와 같은 높이에서 시작하게 줄 높이를 칸 너비까지로 막는다.
        var cell = new Vector2(army.width / columns, Mathf.Min(army.height / rows, army.width / columns));
        float scale = Mathf.Min(cell.x, cell.y) * FillRatio / AntWidth;

        for (int i = 0; i < ants.Count; i++)
        {
            var position = new Vector2(army.xMin + (cell.x * ((i % columns) + 0.5f)),
                army.yMax - (cell.y * ((i / columns) + 1f - FootRatio)));
            Spawn(ants[i], position, scale);
        }

        Rect first = FindWorldRect(_firstSlot);
        Spawn(new ColonyAnt(ColonyAntKind.Worker, 0d), new Vector2(first.center.x, first.center.y), scale);
    }

    private void Spawn(ColonyAnt member, Vector2 position, float scale)
    {
        // 캔버스의 자식으로 두면 캔버스 배율만큼 작아진다.
        HeistAntView ant = Instantiate(_antPrefabs[(int)member.Kind]);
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
