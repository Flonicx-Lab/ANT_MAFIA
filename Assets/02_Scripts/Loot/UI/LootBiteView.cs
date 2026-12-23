using System.Collections.Generic;
using UnityEngine;

// 장물 하나가 뜯긴 만큼 파인 모습과, 개미가 붙어 서는 자리를 맡는다.
public class LootBiteView : MonoBehaviour
{
    // 하늘의 장물은 발이 이만큼 낮은 둘레의 개미까지 뒤에 둔다. 다리 끝, 겉, 받치는 개미가 가리지 않게 한다.
    public const int SkyOrderBoost = 200;
    private const int MaskSize = 128;
    private const float PressMargin = 0.1f;
    private const float InnerLagRatio = 0.3f; // 속은 겉보다 이만큼 늦게 파인다
    private const int RestoredBiteCount = 3;
    private const float PushDistance = 0.02f; // 개미 한 마리가 미는 거리다
    private const float LongestPush = 0.03f;
    private const float PushStiffness = 420f;
    private const float PushDamping = 20f; // 뜯기는 순간 한 번 튕겨 돌아올 만큼 덜 죽인다
    private const float LongestPushStep = 0.03f;
    private const float MoonShownRatio = 0.5f; // 달은 이보다 얇게 파이면 달로 알아보이지 않는다
    private static readonly int s_biteMaskId = Shader.PropertyToID("_BiteMask");
    private static readonly int s_goldId = Shader.PropertyToID("_Gold");
    private static readonly Color s_goldenColor = new(1f, 0.8f, 0.25f);
    private static readonly int s_innerId = Shader.PropertyToID("_InnerTex");
    private static readonly Dictionary<Texture, bool[]> s_solidByTexture = new();

    [SerializeField] private LootDropView _drop;
    [SerializeField] private LootLiftView _lift;
    [SerializeField] private LootMarkView _mark;
    [SerializeField] private SpriteRenderer _art;
    [SerializeField] private Transform _shadow;
    [SerializeField] private float _width = 1.02f; // 온전할 때 화면에 보이는 폭이다
    [SerializeField] private Texture2D _innerArt; // 겉 그림과 크기, 자리가 같다. 각설탕은 없다
    [SerializeField] private Sprite _cargoArt;
    [SerializeField] private Sprite _goldenCargoArt; // 달은 황금이 되지 않아 비운다
    [SerializeField] private Color _crumbColor = new(1f, 0.87f, 0.64f);
    [SerializeField] private LootWheelView[] _wheels; // 자동차만 둔다
    [SerializeField] private LootLockView _lock; // 현금 가방만 둔다

    private readonly List<Vector2> _bitePoints = new();
    private HeistAntView[] _ants;
    private LootSpotLayout _spots;
    private LootBiteShape _shape; // 붙는 자리, 크기, 바닥이 따르는 모양이다. 속이 있으면 속이다
    private LootBiteShape _skin; // 속이 있을 때의 겉이다
    private Color32[] _maskPixels;
    private Vector2Int[] _wheelCells; // 그 열의 남은 높이가 이 줄까지 내려오면 바퀴가 빠진다
    private Vector2 _wholeSize;
    private float _wheelClearance;
    private Texture2D _mask;
    private MaterialPropertyBlock _properties;
    private Vector3 _artHome;
    private Vector3 _shadowHome;
    private Vector3 _shadowScale;
    private MoonBridgeView _bridge; // 하늘에 떠 있는 장물만 있다
    private int _totalPieces;
    private int _shownPieces;
    private int _wholeBottom;
    private float _wholeWidth;
    private float _wholeMiddle;
    private float _pushGoal;
    private float _pushed; // 개미가 박고 당겨 밀린 거리다. 붙는 자리는 따라가지 않아 개미의 발이 미끄러지지 않는다
    private float _pushSpeed;

    public Loot Loot { get; private set; }
    public LootLiftView Lift => _lift;
    public LootMarkView Mark => _mark;
    public LiftSound LiftSound { get; } = new();
    public LootLockView Lock => _lock;
    public Sprite CargoArt => Loot.IsGolden ? _goldenCargoArt : _cargoArt;

    // 행운으로 뜯은 금빛 조각이다. 달과 특수한 물건은 없어 null이다.
    public Sprite GoldenCargoArt => Loot.Kind == LootKind.Moon ? null : _goldenCargoArt;
    // 밑에서 떠받친 힘으로 들린 높이다. 매 프레임 새로 받는다.
    public float RaisedHeight { private get; set; }
    public Color CrumbColor => Loot.IsGolden ? s_goldenColor : _crumbColor;
    public float WholeHalfWidth => _wholeSize.x * 0.5f;
    public Vector2 WholeSize => _wholeSize;
    public bool IsLanded => _drop.IsLanded;
    public int SortingOrder => _drop.RestingOrder;
    public int ArtOrder => _art.sortingOrder;
    public Vector2 Center => _art.bounds.center;
    public Bounds ArtBounds => _art.bounds;
    public bool HasFreeSlot => System.Array.IndexOf(_ants, null) >= 0;
    public int SlotCount => _ants.Length;
    public bool IsInSky => _bridge != null;

    // 큰 길과 땅의 물건이 향할 자리다. 하늘의 장물은 다리 밑동이다.
    public Vector2 GroundPoint => IsInSky ? _bridge.Curve.Foot : (Vector2)transform.position;

    // 뜯기고 남은 부분의 가운데다.
    public Vector2 RemainingCenter => _art.transform.TransformPoint(ToLocal(RemainingCenterCell));

    // 뜯기고 남은 부분의 크기다.
    public Vector2 RemainingSize => ToWorldSize(new Vector2(
        _shape.LastColumn - _shape.FirstColumn + 1,
        _shape.TopRow - _shape.BottomRow + 1));

    public Vector2 RemainingCenterInBody => _art.transform.localPosition + (_art.transform.localRotation
        * Vector3.Scale(ToLocal(RemainingCenterCell), _art.transform.localScale));

    // 남은 부분의 가운데 열에서 맨 위다.
    public Vector2 TopPoint
    {
        get
        {
            int column = Mathf.FloorToInt(RemainingCenterCell.x);

            return ToWorld(new Vector2Int(column, _shape.FindTopRow(column)));
        }
    }

    // 파인 곳까지 따라간, 그 자리에서 남은 부분의 맨 위 높이다.
    public float FindTopY(float x)
    {
        int column = ToCell(new Vector2(x, RemainingCenter.y)).x;

        return ToWorld(new Vector2Int(column, _shape.FindTopRow(column))).y;
    }

    private Vector2 RemainingCenterCell => new(
        CalculateMiddle(),
        (_shape.BottomRow + _shape.TopRow + 1) * 0.5f);

    private void OnDestroy()
    {
        Destroy(_mask);
    }

    // 이어 연 판의 장물은 이미 뜯겨 있을 수 있어, 온전할 때의 조각 수를 함께 받는다.
    public void Show(Loot loot, LootSpec spec, HoleView hole)
    {
        Loot = loot;
        _lift.Begin(hole);
        _totalPieces = Mathf.Max(spec.Pieces, loot.RemainingPieces);
        _shownPieces = _totalPieces;
        CreateShapes();
        _mask = new Texture2D(MaskSize, MaskSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        _maskPixels = new Color32[MaskSize * MaskSize];
        _properties = new MaterialPropertyBlock();
        _shadowHome = _shadow.localPosition;
        _shadowScale = _shadow.localScale;
        FitSize();
        MeasureWheels();
        _ants = new HeistAntView[spec.BiteSpots];
        _spots = new LootSpotLayout(spec.BiteSpots, _wholeSize, loot.Kind == LootKind.Moon);
        ApplyMask();
        _mark.Begin(_mask);

        // 남은 조각은 자물쇠의 것이라 가방은 파이지 않는다.
        if (_lock != null)
        {
            _lock.Begin(_totalPieces);
            return;
        }

        // 문 자리는 저장하지 않으므로 처음 세 자리에 나눠 판다. 뜯긴 것이 없으면 그대로다.
        for (int i = 0; i < Mathf.Min(RestoredBiteCount, _ants.Length); i++)
        {
            AddBite(FindContact(i));
        }

        ApplyBites();

        // 이어 연 판에서 이미 빠진 바퀴는 굴러가는 모습 없이 없앤다.
        foreach (LootWheelView wheel in _wheels)
        {
            if (!wheel.IsAttached)
            {
                wheel.Remove();
            }
        }
    }

    public void HangOver(MoonBridgeView bridge)
    {
        _bridge = bridge;
        Loot.IsReachable = bridge.IsComplete;
        _drop.RaiseOrder(SkyOrderBoost);
        _lift.UseBridge(bridge);
        FitToGround();
    }

    public void Drop(System.Action<LootBiteView> onLanded)
    {
        _drop.Drop(() =>
        {
            SoundPlayer.Instance.PlayLanding(Loot.Kind);
            onLanded(this);
        });
    }

    public void Rest() => _drop.Rest();

    // 자리가 다 찼으면 거짓이다. 이미 깨물 차례인 개미는 걸어오는 개미의 자리를 넘겨받는다.
    public bool TryClaim(HeistAntView ant, bool isBiting, out int slot)
    {
        slot = System.Array.IndexOf(_ants, null);

        if (slot < 0 && isBiting)
        {
            slot = System.Array.FindIndex(_ants, other => !other.IsBiting);

            if (slot >= 0)
            {
                _ants[slot].LeaveSpot();
            }
        }

        if (slot < 0)
        {
            return false;
        }

        _ants[slot] = ant;

        return true;
    }

    public void Release(int slot) => _ants[slot] = null;

    public bool IsRightSide(int slot) => _spots.IsRightSide(slot);

    // 하늘의 장물에 붙은 개미는 장물 뒤에 그린다.
    public int FindSlotOrder(int slot) => IsInSky ? -_spots.FindOrder(slot) : _spots.FindOrder(slot);

    // 그 자리의 개미 입이 닿아야 하는 남은 겉면이다. 장물이 작아지면 자리도 그 비율로 모인다.
    public Vector2 FindContact(int slot)
    {
        Vector2 shrink = RemainingSize / _wholeSize;
        Vector2 goal = (Vector2)transform.position + (_spots.FindGoal(slot) * shrink);
        Vector2 pushed = Vector2.right * _pushed;
        Vector2Int cell = ToCell(goal + pushed);
        Vector2Int contact = _spots.IsFront(slot)
            ? _shape.FindFrontContact(cell.x, cell.y)
            : _shape.FindSideContact(cell.y, !_spots.IsRightSide(slot));

        return ToWorld(contact) - pushed;
    }

    // 다 뜯겨 작아진 장물도 누를 수 있게 남은 부분을 둘러싼 네모보다 조금 넓게 본다.
    public bool Contains(Vector2 point)
    {
        Vector2 reach = (RemainingSize * 0.5f) + (Vector2.one * PressMargin);
        Vector2 gap = point - RemainingCenter;

        return Mathf.Abs(gap.x) <= reach.x && Mathf.Abs(gap.y) <= reach.y;
    }

    // 이번 프레임에 개미 한 마리가 박거나 당긴 힘이다. 오른쪽이 1이다.
    public void Push(float force) => _pushGoal += force * PushDistance;

    public void AddBite(Vector2 point) => _bitePoints.Add(point);

    // 엔진에 남은 조각이 줄었으면 그만큼 파낸다. 한 번에 여럿이 뜯었으면 문 자리마다 나눠 판다.
    // 통째로 들어간 장물은 남은 조각이 0이 되어도 뜯긴 것이 아니므로 그대로 둔다.
    public void ApplyBites()
    {
        FollowPush(Mathf.Min(Time.deltaTime, LongestPushStep));
        LiftSound.Follow(Loot, _lift.IsCarried);
        Loot.IsReachable = !IsInSky || _bridge.IsComplete;

        if ((Loot.IsBeingLifted && Loot.RemainingPieces == 0) || _lock != null)
        {
            _bitePoints.Clear();
            return;
        }

        // 이 규칙 전에 저장한 판의 달은 절반보다 적게 남았을 수 있다.
        int shownFloor = Loot.Kind == LootKind.Moon ? Mathf.CeilToInt(_totalPieces * MoonShownRatio) : 0;
        int shownTarget = Mathf.Max(Loot.RemainingPieces, shownFloor);
        int bitten = _shownPieces - shownTarget;

        if (bitten > 0)
        {
            if (_bitePoints.Count == 0)
            {
                _bitePoints.Add(Center);
            }

            for (int i = 0; i < _bitePoints.Count; i++)
            {
                float remaining = _shownPieces - (bitten * (i + 1f) / _bitePoints.Count);
                Bite(1f - (remaining / _totalPieces), ToCell(_bitePoints[i]));
            }

            _shownPieces = shownTarget;
            DetachWheels();
            ApplyMask();
        }

        _bitePoints.Clear();
    }

    // 여럿이 물면 힘을 더하되 정한 거리 안에 머문다.
    private void FollowPush(float deltaSeconds)
    {
        float gap = Mathf.Clamp(_pushGoal, -LongestPush, LongestPush) - _pushed;
        _pushGoal = 0f;
        _pushSpeed += ((gap * PushStiffness) - (_pushSpeed * PushDamping)) * deltaSeconds;
        _pushed = Mathf.Clamp(_pushed + (_pushSpeed * deltaSeconds), -LongestPush, LongestPush);

        if (IsLanded && !Loot.IsBeingLifted && !_lift.IsCarried)
        {
            _art.transform.parent.SetLocalPositionAndRotation(
                new Vector3(_pushed, _mark.RestlessHeight + RaisedHeight, 0f), Quaternion.Euler(0f, 0f, _mark.RestlessTilt));
        }
    }

    private void CreateShapes()
    {
        bool[] solid = ReadSolidCells(_art.sprite.texture);
        _shape = new LootBiteShape(solid, MaskSize);
        _skin = _innerArt == null ? null : new LootBiteShape(solid, MaskSize);
        _wholeBottom = _shape.BottomRow;
        _wholeWidth = _shape.LastColumn - _shape.FirstColumn + 1;
        _wholeMiddle = CalculateMiddle();
    }

    // 원화의 크기와 여백이 달라도 보이는 폭이 같고 바닥에 닿게 놓는다.
    private void FitSize()
    {
        Vector2 cell = CellSize();
        float scale = _width / (_wholeWidth * cell.x);
        Vector2 pivot = _art.sprite.pivot / _art.sprite.pixelsPerUnit;
        Vector2 bottomMiddle = new Vector2(_wholeMiddle * cell.x, _wholeBottom * cell.y) - pivot;
        _art.transform.localScale = new Vector3(scale, scale, 1f);
        _artHome = -bottomMiddle * scale;
        _art.transform.localPosition = _artHome;
        _wholeSize = RemainingSize;
    }

    private void MeasureWheels()
    {
        _wheelCells = new Vector2Int[_wheels.Length];

        for (int i = 0; i < _wheels.Length; i++)
        {
            int column = ToCell(_wheels[i].transform.position).x;
            int archRow = ToCell(_wheels[i].TopPoint).y;
            _wheelCells[i] = new Vector2Int(column, (_shape.FindTopRow(column) + archRow) / 2);
            float wheelBottom = _artHome.y + (_wheels[i].BottomInArt * _art.transform.localScale.y);
            _wheelClearance = Mathf.Max(_wheelClearance, -wheelBottom);
            _wheels[i].Begin(_art, Loot.IsGolden ? s_goldenColor : Color.white);
        }
    }

    private void Bite(float removedRatio, Vector2Int cell)
    {
        if (_skin == null)
        {
            _shape.Bite(removedRatio, cell);
            return;
        }

        _skin.Bite(removedRatio / (1f - InnerLagRatio), cell);
        _shape.Bite((removedRatio - InnerLagRatio) / (1f - InnerLagRatio), cell);
    }

    private void DetachWheels()
    {
        for (int i = 0; i < _wheels.Length; i++)
        {
            Vector2Int cell = _wheelCells[i];

            if (_wheels[i].IsAttached && !(_skin ?? _shape).HasCellAbove(cell.x, cell.y))
            {
                float side = Mathf.Sign(_wheels[i].transform.position.x - transform.position.x);
                // 차를 통째로 들 때 빠진 바퀴가 딸려 가지 않게 장물 밖에 둔다.
                _wheels[i].Detach(transform.parent, side);
            }
        }
    }

    private void ApplyMask()
    {
        _shape.PaintMask(_maskPixels, _skin != null);

        if (_skin != null)
        {
            _skin.PaintMask(_maskPixels, false);
        }

        _mask.SetPixels32(_maskPixels);
        _mask.Apply(false);
        _art.GetPropertyBlock(_properties);
        _properties.SetTexture(s_biteMaskId, _mask);
        _properties.SetFloat(s_goldId, Loot.IsGolden ? 1f : 0f);

        if (_innerArt != null)
        {
            _properties.SetTexture(s_innerId, _innerArt);
        }

        _art.SetPropertyBlock(_properties);
        FitToGround();
    }

    // 남은 아랫면이 바닥에 닿게 내리고, 그림자를 남은 폭에 맞춘다.
    private void FitToGround()
    {
        float cellUnits = CellSize().y * _art.transform.localScale.y;
        float drop = (_shape.BottomRow - _wholeBottom) * cellUnits;
        _art.transform.localPosition = _artHome + (Vector3.down * drop);
        _art.transform.localRotation = Quaternion.identity;
        StandOnWheels();

        float widthRatio = (_shape.LastColumn - _shape.FirstColumn + 1) / _wholeWidth;
        float shift = (CalculateMiddle() - _wholeMiddle) * CellSize().x * _art.transform.localScale.x;

        // 한쪽만 남아도 다리 끝에서 떨어져 떠 있지 않게 남은 가운데를 끝에 맞춘다.
        if (IsInSky)
        {
            _art.transform.localPosition += Vector3.left * shift;
            shift = 0f;
        }

        _shadow.localScale = new Vector3(_shadowScale.x * widthRatio, _shadowScale.y * widthRatio, _shadowScale.z);
        _shadow.localPosition = new Vector3(_shadowHome.x + shift, _shadowHome.y * widthRatio, _shadowHome.z);
    }

    // 바퀴가 남아 있으면 그 위에 서고, 한쪽만 남으면 빠진 쪽이 바닥에 내려앉는다.
    private void StandOnWheels()
    {
        LootWheelView standing = System.Array.Find(_wheels, wheel => wheel.IsAttached);

        if (standing == null)
        {
            return;
        }

        Vector3 position = _artHome + (Vector3.up * _wheelClearance);
        LootWheelView fallen = System.Array.Find(_wheels, wheel => !wheel.IsAttached);

        if (fallen != null)
        {
            float scale = _art.transform.localScale.x;
            float gap = (fallen.XInArt - standing.XInArt) * scale;
            float degrees = Mathf.Atan2(_wheelClearance, Mathf.Abs(gap)) * Mathf.Rad2Deg;
            var tilt = Quaternion.Euler(0f, 0f, -Mathf.Sign(gap) * degrees);

            var ground = new Vector3(position.x + (standing.XInArt * scale), 0f, 0f);
            position = ground + (tilt * (position - ground));
            _art.transform.localRotation = tilt;
        }

        _art.transform.localPosition = position;
    }

    private float CalculateMiddle() => (_shape.FirstColumn + _shape.LastColumn + 1) * 0.5f;

    // 그림 원점 좌표로 잰 마스크 한 칸의 크기다.
    private Vector2 CellSize()
    {
        Sprite sprite = _art.sprite;

        return sprite.rect.size / sprite.pixelsPerUnit / MaskSize;
    }

    private Vector2Int ToCell(Vector2 world)
    {
        Sprite sprite = _art.sprite;
        Vector2 local = _art.transform.InverseTransformPoint(world);
        Vector2 cell = ((local * sprite.pixelsPerUnit) + sprite.pivot) / sprite.rect.size * MaskSize;

        return Vector2Int.FloorToInt(cell);
    }

    private Vector2 ToWorld(Vector2Int cell) => _art.transform.TransformPoint(ToLocal(cell + (Vector2.one * 0.5f)));

    private Vector2 ToLocal(Vector2 cell)
    {
        Sprite sprite = _art.sprite;

        return ((cell / MaskSize * sprite.rect.size) - sprite.pivot) / sprite.pixelsPerUnit;
    }

    private Vector2 ToWorldSize(Vector2 cells) => cells * CellSize() * (Vector2)_art.transform.localScale;

    // 원화 텍스처는 읽을 수 없으므로 작게 그려 옮긴 뒤 읽는다. 텍스처마다 한 번만 한다.
    private static bool[] ReadSolidCells(Texture texture)
    {
        if (s_solidByTexture.TryGetValue(texture, out bool[] cached))
        {
            return cached;
        }

        var target = RenderTexture.GetTemporary(MaskSize, MaskSize, 0, RenderTextureFormat.ARGB32);
        RenderTexture previous = RenderTexture.active;
        Graphics.Blit(texture, target);
        RenderTexture.active = target;
        Texture2D copy = new(MaskSize, MaskSize, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(0f, 0f, MaskSize, MaskSize), 0, 0);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);

        bool[] solid = System.Array.ConvertAll(copy.GetPixels32(), pixel => pixel.a > 127);
        Destroy(copy);
        s_solidByTexture[texture] = solid;

        return solid;
    }
}
