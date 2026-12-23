using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

// 마우스가 개미 위에 멈추면 어떤 개미인지 설명 풍선과 발밑 고리로 알린다.
public class AntTipView : MonoBehaviour
{
    private const float RestSeconds = 0.3f;
    private const float BaseScreenHeight = 720f;
    private const float RestPixels = 4f; // BaseScreenHeight일 때의 손떨림 폭이다
    private const float ReachPerSize = 0.55f;
    private const float ReachPerViewHeight = 0.075f; // 화면이 멀어져도 잡는 넓이가 화면에서 줄지 않는다
    private const float BodyHeight = 0.3f;
    private const float LootClearance = 0.12f; // 화면 높이에 곱한다. 장물을 받치거나 둘러싼 개미까지다
    private const float NearLootReaches = 4f; // 풍선의 폭 안에 드는 장물까지 살핀다
    private const int OrderPerUnit = 100;

    [SerializeField] private Camera _camera;
    [SerializeField] private TipBubbleView _tip;
    [SerializeField] private SortingGroup _footMark;

    private readonly List<RaycastResult> _hits = new();
    private PointerEventData _pointerData;
    private HeistTuning _tuning;
    private Component _shown;
    private Rect _tipArea;
    private SortingGroup _shownSorting;
    private AntEvolution _writtenEvolution;
    private string _writtenName;
    private Vector2 _restPoint;
    private float _restSeconds;

    private struct Ant
    {
        public Transform Body;
        public HeistPurchase Type;
        public AntEvolution Evolution;
        public bool IsCapo;
        public bool IsSquadMember;
        public float Lift; // 나는 개미의 몸이 발 자리에서 뜬 높이다
    }

    private void OnDisable()
    {
        Hide();
    }

    public void Begin(HeistManager heist, HeistTuning tuning)
    {
        _tuning = tuning;
        Hide();
    }

    // 개미를 모두 옮긴 뒤에 부른다. 꺼져 있으면 결산이 떠 있어 보이지 않는다.
    // 눌러야 하는 장물 곁에서는 풍선이 누를 자리를 가리지 않게 띄우지 않는다.
    public void Follow(IReadOnlyList<HeistAntView> ants, HelperCrew helpers, IReadOnlyList<LootBiteView> loots)
    {
        Pointer pointer = Pointer.current;

        if (pointer == null || !enabled)
        {
            Hide();
            return;
        }

        Vector2 screenPoint = pointer.position.ReadValue();
        FollowRest(screenPoint);

        // 장물을 누른 손은 읽으려는 것이 아니다. 마우스를 옮긴 뒤부터 다시 센다.
        if (pointer.press.isPressed)
        {
            _restSeconds = float.NegativeInfinity;
        }

        // 가리키던 개미를 잃으면 풍선만 남지 않게 거둔다.
        if (_shown == null)
        {
            Hide();
        }

        Vector2 point = _camera.ScreenToWorldPoint(screenPoint);

        if (IsOverScreenUi(screenPoint) || IsNearPressable(loots, point))
        {
            Hide();
            return;
        }

        bool isResting = _restSeconds >= RestSeconds;

        // 멈춰 있으면 개미가 걸어가도 따라가고, 마우스를 옮겨 벗어나면 거둔다.
        if (_shown != null && !isResting && !IsWithinReach(Read(_shown), point))
        {
            Hide();
        }

        if (_shown == null && isResting)
        {
            Component found = FindNearest(ants, helpers, point);

            if (found != null)
            {
                Open(found, loots);
            }
        }

        if (_shown != null)
        {
            Place(Read(_shown));
        }
    }

    private bool IsNearPressable(IReadOnlyList<LootBiteView> loots, Vector2 point)
    {
        foreach (LootBiteView loot in loots)
        {
            Vector2 gap = point - loot.RemainingCenter;
            Vector2 reach = (loot.RemainingSize * 0.5f) + (Vector2.one * (LootClearance * _camera.orthographicSize));
            bool isPressable = loot.Loot.IsKept || loot.Loot.IsBeatLift;

            if (isPressable && Mathf.Abs(gap.x) <= reach.x && Mathf.Abs(gap.y) <= reach.y)
            {
                return true;
            }
        }

        return false;
    }

    private void FollowRest(Vector2 screenPoint)
    {
        float tolerance = RestPixels * Screen.height / BaseScreenHeight;

        if (Vector2.Distance(screenPoint, _restPoint) > tolerance)
        {
            _restPoint = screenPoint;
            _restSeconds = 0f;
            return;
        }

        _restSeconds += Time.unscaledDeltaTime;
    }

    // 월드의 충돌 영역은 개미를 가려도 되고, 상점 같은 화면 UI만 가린 것으로 본다.
    private bool IsOverScreenUi(Vector2 screenPoint)
    {
        _pointerData ??= new PointerEventData(EventSystem.current);
        _pointerData.position = screenPoint;
        EventSystem.current.RaycastAll(_pointerData, _hits);

        foreach (RaycastResult hit in _hits)
        {
            if (hit.module is GraphicRaycaster)
            {
                return true;
            }
        }

        return false;
    }

    private Component FindNearest(IReadOnlyList<HeistAntView> ants, HelperCrew helpers, Vector2 point)
    {
        Component nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (HeistAntView view in ants)
        {
            Compare(view, point, ref nearest, ref nearestDistance);
        }

        foreach (CollectorAntView view in helpers.Collectors)
        {
            Compare(view, point, ref nearest, ref nearestDistance);
        }

        foreach (HoneyPotAntView view in helpers.HoneyPots)
        {
            Compare(view, point, ref nearest, ref nearestDistance);
        }

        return nearest;
    }

    private void Compare(Component view, Vector2 point, ref Component nearest, ref float nearestDistance)
    {
        Ant ant = Read(view);
        float distance = Vector2.Distance(FindCenter(ant), point);

        if (distance < nearestDistance && IsWithinReach(ant, point))
        {
            nearest = view;
            nearestDistance = distance;
        }
    }

    private static Ant Read(Component view)
    {
        Ant ant = new() { Body = view.transform, Type = HeistPurchase.Collector };

        if (view is HoneyPotAntView)
        {
            ant.Type = HeistPurchase.HoneyPot;
        }

        if (view is HeistAntView worker)
        {
            ant.Type = AntGuide.FindType(worker.Ant.Kind);
            ant.Evolution = worker.ShownEvolution;
            ant.IsCapo = worker.IsCapo;
            ant.IsSquadMember = worker.IsSquadMember;
            ant.Lift = worker.BodyLift;
        }

        return ant;
    }

    private static Vector2 FindCenter(Ant ant)
    {
        float height = (BodyHeight * ant.Body.localScale.y) + ant.Lift;

        return (Vector2)ant.Body.position + (Vector2.up * height);
    }

    private float CalculateReach(Ant ant)
    {
        return Mathf.Max(ReachPerSize * ant.Body.localScale.y, ReachPerViewHeight * _camera.orthographicSize);
    }

    private bool IsWithinReach(Ant ant, Vector2 point) => Vector2.Distance(FindCenter(ant), point) <= CalculateReach(ant);

    private void Open(Component view, IReadOnlyList<LootBiteView> loots)
    {
        _shown = view;
        _tipArea = FindTipArea(Read(view), loots);
        _shownSorting = view.GetComponentInChildren<SortingGroup>();
        Write(Read(view));
        _footMark.gameObject.SetActive(true);
    }

    // 개미 곁의 장물까지 한 덩어리로 보아, 풍선이 누를 장물을 덮지 않고 그 위에 뜨게 한다.
    private Rect FindTipArea(Ant ant, IReadOnlyList<LootBiteView> loots)
    {
        float reach = CalculateReach(ant);
        Bounds near = new(FindCenter(ant), new Vector3(reach * NearLootReaches, reach * NearLootReaches, 1f));
        Bounds area = new(FindCenter(ant), new Vector3(reach, reach, 1f));

        foreach (LootBiteView loot in loots)
        {
            Bounds art = loot.ArtBounds;
            art.center = new Vector3(art.center.x, art.center.y, near.center.z);

            if (near.Intersects(art))
            {
                area.Encapsulate(art);
            }
        }

        Vector2 min = _camera.WorldToScreenPoint(area.min);
        Vector2 max = _camera.WorldToScreenPoint(area.max);

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private void Write(Ant ant)
    {
        _writtenEvolution = ant.Evolution;
        // 무슨 개미인지가 먼저 보이게 이름만 키워 적는다.
        _writtenName = FindName(ant);
        string text = TipBubbleView.Compose(_writtenName, DescribeJob(ant));

        if (ant.Evolution != AntEvolution.None)
        {
            text += $"\n{AntGuide.FindName(ant.Evolution)} {AntGuide.DescribeSkill(ant.Evolution, _tuning)}";
        }

        _tip.Show(text, _shown, _tipArea);
    }

    private static string FindName(Ant ant)
    {
        if (ant.IsCapo)
        {
            return AntGuide.CapoName;
        }

        return ant.IsSquadMember ? AntGuide.MemberName : AntGuide.FindName(ant.Type);
    }

    private string DescribeJob(Ant ant)
    {
        if (ant.IsCapo)
        {
            return AntGuide.DescribeCapo(_tuning);
        }

        return ant.IsSquadMember
            ? AntGuide.DescribeMember(_tuning)
            : AntGuide.DescribeJob(ant.Type, _tuning);
    }

    private void Hide()
    {
        _shown = null;
        _tip.Hide();

        if (_footMark != null)
        {
            _footMark.gameObject.SetActive(false);
        }
    }

    private void Place(Ant ant)
    {
        if (ant.Evolution != _writtenEvolution || FindName(ant) != _writtenName)
        {
            Write(ant);
        }

        float size = ant.Body.localScale.y;
        Vector2 foot = ant.Body.position;
        _footMark.transform.position = foot;
        _footMark.transform.localScale = new Vector3(size, size, 1f);
        // 나는 개미의 고리는 바닥에 남으므로 걷는 개미처럼 발 높이로 그린다.
        _footMark.sortingOrder = ant.Lift > 0f
            ? -Mathf.RoundToInt(foot.y * OrderPerUnit) - 1
            : _shownSorting.sortingOrder - 1;
    }
}
