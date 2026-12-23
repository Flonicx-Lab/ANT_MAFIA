using System.Collections.Generic;
using TMPro;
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
    private const float GapPixels = 6f;
    private const int OrderPerUnit = 100;

    [SerializeField] private Camera _camera;
    [SerializeField] private Canvas _canvas;
    [SerializeField] private RectTransform _bubble;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private SortingGroup _footMark;

    private readonly List<RaycastResult> _hits = new();
    private PointerEventData _pointerData;
    private HeistTuning _tuning;
    private CapoRanks _capos;
    private Component _shown;
    private SortingGroup _shownSorting;
    private AntEvolution _writtenEvolution;
    private bool _isWrittenCapo;
    private Vector2 _restPoint;
    private float _restSeconds;

    private struct Ant
    {
        public Transform Body;
        public HeistPurchase Type;
        public AntEvolution Evolution;
        public bool IsCapo;
        public float Lift; // 나는 개미의 몸이 발 자리에서 뜬 높이다
    }

    private void OnDisable()
    {
        Hide();
    }

    public void Begin(HeistGame game, HeistTuning tuning)
    {
        _capos = game.Capos;
        _tuning = tuning;
        Hide();
    }

    // 개미를 모두 옮긴 뒤에 부른다. 꺼져 있으면 결산이 떠 있어 보이지 않는다.
    public void Follow(IReadOnlyList<HeistAntView> ants, HelperCrew helpers)
    {
        Pointer pointer = Pointer.current;

        if (pointer == null || !enabled)
        {
            Hide();
            return;
        }

        Vector2 screenPoint = pointer.position.ReadValue();
        FollowRest(screenPoint);

        // 가리키던 개미를 잃으면 풍선만 남지 않게 거둔다.
        if (_shown == null)
        {
            Hide();
        }

        if (IsOverScreenUi(screenPoint))
        {
            Hide();
            return;
        }

        Vector2 point = _camera.ScreenToWorldPoint(screenPoint);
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
                Open(found);
            }
        }

        if (_shown != null)
        {
            Place(Read(_shown));
        }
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

    private void Open(Component view)
    {
        _shown = view;
        _shownSorting = view.GetComponentInChildren<SortingGroup>();
        // 켜진 뒤에 써야 풍선의 크기를 바로 잴 수 있다.
        _bubble.gameObject.SetActive(true);
        Write(Read(view));
        _footMark.gameObject.SetActive(true);
    }

    private void Write(Ant ant)
    {
        _writtenEvolution = ant.Evolution;
        _isWrittenCapo = ant.IsCapo;
        // 무슨 개미인지가 먼저 보이게 이름만 키우고 금빛으로 적는다.
        string name = ant.IsCapo ? AntGuide.CapoName : AntGuide.FindName(ant.Type);
        string job = ant.IsCapo
            ? $"{AntGuide.DescribeCapo(_tuning)}\n지금 간부는 {_capos.Limit}마리 가운데 {_capos.Count}마리다"
            : AntGuide.DescribeJob(ant.Type, _tuning);
        string text = HideoutTipView.Compose(name, job);

        if (ant.Evolution != AntEvolution.None)
        {
            string skill = AntGuide.DescribeSkill(ant.Evolution, _tuning);
            text += $"\n{LootShopRow.FindName((LootKind)((int)ant.Evolution - 1))} 조각을 걸친 {skill}";
        }

        _label.text = text;
        LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);
    }

    private void Hide()
    {
        _shown = null;
        _bubble.gameObject.SetActive(false);

        if (_footMark != null)
        {
            _footMark.gameObject.SetActive(false);
        }
    }

    private void Place(Ant ant)
    {
        if (ant.Evolution != _writtenEvolution || ant.IsCapo != _isWrittenCapo)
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
        PlaceBubble(ant);
    }

    // 개미 위에 두고, 위가 모자라면 발 아래로 내린다.
    private void PlaceBubble(Ant ant)
    {
        float reach = CalculateReach(ant);
        Vector2 above = _camera.WorldToScreenPoint(FindCenter(ant) + (Vector2.up * reach));
        Vector2 below = _camera.WorldToScreenPoint((Vector2)ant.Body.position + (Vector2.down * (reach * 0.5f)));
        Vector2 size = _bubble.rect.size * _canvas.scaleFactor;
        float gap = GapPixels * _canvas.scaleFactor;
        float bottom = above.y + gap + size.y <= Screen.height ? above.y + gap : below.y - gap - size.y;
        float left = Mathf.Clamp(above.x - (size.x * 0.5f), gap, Screen.width - size.x - gap);
        bottom = Mathf.Clamp(bottom, gap, Screen.height - size.y - gap);
        _bubble.position = new Vector2(left, bottom) + Vector2.Scale(size, _bubble.pivot);
    }
}
