using System.Collections.Generic;
using UnityEngine;

// 장물 하나가 뜯긴 만큼 파인 모습과, 개미가 붙어 서는 자리를 맡는다.
public class LootBiteView : MonoBehaviour
{
    private const int MaskSize = 128;
    private const float PressMargin = 0.1f;
    private static readonly int s_biteMaskId = Shader.PropertyToID("_BiteMask");
    // 붙는 자리의 입 높이다. 순서는 왼쪽, 오른쪽, 앞쪽이다.
    private static readonly Vector2[] s_mouthGoals = { new(-0.6f, 0.62f), new(0.6f, 0.56f), new(0.08f, 0.16f) };
    private static readonly Dictionary<Texture, bool[]> s_solidByTexture = new();

    [SerializeField] private LootDropView _drop;
    [SerializeField] private LootLiftView _lift;
    [SerializeField] private LootMarkView _mark;
    [SerializeField] private SpriteRenderer _art;
    [SerializeField] private Transform _shadow;

    private readonly HeistAntView[] _ants = new HeistAntView[3];
    private readonly List<Vector2> _bitePoints = new();
    private LootBiteShape _shape;
    private Texture2D _mask;
    private MaterialPropertyBlock _properties;
    private Vector3 _artHome;
    private Vector3 _shadowHome;
    private Vector3 _shadowScale;
    private int _totalPieces;
    private int _shownPieces;
    private int _wholeBottom;
    private float _wholeWidth;
    private float _wholeMiddle;

    public Loot Loot { get; private set; }
    public LootLiftView Lift => _lift;
    public LootMarkView Mark => _mark;
    public bool IsLanded => _drop.IsLanded;
    public int SortingOrder => _drop.RestingOrder;
    public int ArtOrder => _art.sortingOrder;
    public Vector2 Center => _art.bounds.center;
    public bool HasFreeSlot => System.Array.IndexOf(_ants, null) >= 0;
    public int ShownPieces => _shownPieces;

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

    private Vector2 RemainingCenterCell => new(
        CalculateMiddle(),
        (_shape.BottomRow + _shape.TopRow + 1) * 0.5f);

    private void OnDestroy()
    {
        Destroy(_mask);
    }

    // 이어 연 판의 장물은 이미 뜯겨 있을 수 있어, 온전할 때의 조각 수를 함께 받는다.
    public void Show(Loot loot, int wholePieces, HoleView hole)
    {
        Loot = loot;
        _lift.Begin(hole);
        _totalPieces = Mathf.Max(wholePieces, loot.RemainingPieces);
        _shownPieces = _totalPieces;
        _shape = new LootBiteShape(ReadSolidCells(_art.sprite.texture), MaskSize);
        _wholeBottom = _shape.BottomRow;
        _wholeWidth = _shape.LastColumn - _shape.FirstColumn + 1;
        _wholeMiddle = CalculateMiddle();
        _mask = new Texture2D(MaskSize, MaskSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        _properties = new MaterialPropertyBlock();
        _artHome = _art.transform.localPosition;
        _shadowHome = _shadow.localPosition;
        _shadowScale = _shadow.localScale;
        ApplyMask();
        _mark.Begin(_mask);

        // 문 자리는 저장하지 않으므로 개미가 붙는 세 곳에 나눠 판다. 뜯긴 것이 없으면 그대로다.
        for (int i = 0; i < s_mouthGoals.Length; i++)
        {
            AddBite(FindContact(i));
        }

        ApplyBites();
    }

    public void Drop() => _drop.Drop();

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

    // 그 자리의 개미 입이 닿아야 하는 남은 겉면이다.
    public Vector2 FindContact(int slot)
    {
        Vector2 goal = (Vector2)transform.position + s_mouthGoals[slot];
        Vector2Int cell = ToCell(goal);
        Vector2Int contact = slot == 2
            ? _shape.FindFrontContact(cell.x, cell.y)
            : _shape.FindSideContact(cell.y, slot == 0);

        return ToWorld(contact);
    }

    // 다 뜯겨 작아진 장물도 누를 수 있게 남은 부분을 둘러싼 네모보다 조금 넓게 본다.
    public bool Contains(Vector2 point)
    {
        Vector2 reach = (RemainingSize * 0.5f) + (Vector2.one * PressMargin);
        Vector2 gap = point - (Vector2)_art.transform.TransformPoint(ToLocal(RemainingCenterCell));

        return Mathf.Abs(gap.x) <= reach.x && Mathf.Abs(gap.y) <= reach.y;
    }

    public void AddBite(Vector2 point) => _bitePoints.Add(point);

    // 엔진에 남은 조각이 줄었으면 그만큼 파낸다. 한 번에 여럿이 뜯었으면 문 자리마다 나눠 판다.
    // 통째로 들어간 장물은 남은 조각이 0이 되어도 뜯긴 것이 아니므로 그대로 둔다.
    public void ApplyBites()
    {
        if (Loot.IsBeingLifted && Loot.RemainingPieces == 0)
        {
            return;
        }

        int bitten = _shownPieces - Loot.RemainingPieces;

        if (bitten > 0)
        {
            if (_bitePoints.Count == 0)
            {
                _bitePoints.Add(Center);
            }

            for (int i = 0; i < _bitePoints.Count; i++)
            {
                float remaining = _shownPieces - (bitten * (i + 1f) / _bitePoints.Count);
                _shape.Bite(1f - (remaining / _totalPieces), ToCell(_bitePoints[i]));
            }

            _shownPieces = Loot.RemainingPieces;
            ApplyMask();
        }

        _bitePoints.Clear();
    }

    private void ApplyMask()
    {
        _shape.WriteMask(_mask);
        _art.GetPropertyBlock(_properties);
        _properties.SetTexture(s_biteMaskId, _mask);
        _art.SetPropertyBlock(_properties);
        FitToGround();
    }

    // 남은 아랫면이 바닥에 닿게 내리고, 그림자를 남은 폭에 맞춘다.
    private void FitToGround()
    {
        float cellUnits = CellSize().y * _art.transform.localScale.y;
        float drop = (_shape.BottomRow - _wholeBottom) * cellUnits;
        _art.transform.localPosition = _artHome + (Vector3.down * drop);

        float widthRatio = (_shape.LastColumn - _shape.FirstColumn + 1) / _wholeWidth;
        float shift = (CalculateMiddle() - _wholeMiddle) * CellSize().x * _art.transform.localScale.x;
        _shadow.localScale = new Vector3(_shadowScale.x * widthRatio, _shadowScale.y * widthRatio, _shadowScale.z);
        _shadow.localPosition = new Vector3(_shadowHome.x + shift, _shadowHome.y * widthRatio, _shadowHome.z);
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
