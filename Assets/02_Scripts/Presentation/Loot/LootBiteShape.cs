using System;
using System.Collections.Generic;
using UnityEngine;

// 장물 그림에서 남은 칸을 들고, 문 쪽 위에서부터 파낸다.
// 열마다 위 칸이 먼저 없어지므로 남은 것은 늘 바닥에 닿은 낮은 한 덩어리다.
public class LootBiteShape
{
    private const int RimCells = 4;
    private const int OutlineCells = 4;
    private const int MouthDepthCells = 4;
    // 문 자리에서 옆으로 멀어질수록 늦게 파여 문 쪽이 더 낮아진다.
    private const float SideSlope = 0.7f;
    private const float ToothCells = 4f;
    private const float ToothWidthCells = 14f;

    private readonly bool[] _original;
    private readonly bool[] _solid;
    private int _count;

    public int Size { get; }
    public int TotalCount { get; }
    public int FirstColumn { get; private set; }
    public int LastColumn { get; private set; }
    public int BottomRow { get; private set; }
    public int TopRow { get; private set; }

    public LootBiteShape(bool[] solid, int size)
    {
        Size = size;
        _original = solid;
        _solid = (bool[])solid.Clone();
        TotalCount = Array.FindAll(solid, cell => cell).Length;
        _count = TotalCount;
        MeasureExtent();
    }

    // 뜯긴 비율만큼 될 때까지 문 쪽 위 칸부터 파낸다.
    public void Bite(float removedRatio, Vector2 center)
    {
        int removeCount = _count - Mathf.RoundToInt(TotalCount * (1f - Mathf.Clamp01(removedRatio)));

        if (removeCount <= 0)
        {
            return;
        }

        List<int> cells = new();
        List<float> costs = new();

        for (int i = 0; i < _solid.Length; i++)
        {
            if (_solid[i])
            {
                cells.Add(i);
                costs.Add(CalculateCost(i % Size, i / Size, center));
            }
        }

        int[] order = cells.ToArray();
        Array.Sort(costs.ToArray(), order);

        for (int i = 0; i < removeCount && i < order.Length; i++)
        {
            _solid[order[i]] = false;
            _count--;
        }

        MeasureExtent();
    }

    // 왼쪽이나 오른쪽에서 다가갈 때 입이 닿는 칸이다. 양쪽 개미가 포개지지 않게 남은 바깥 끝을 문다.
    public Vector2Int FindSideContact(int row, bool isFromLeft)
    {
        int inward = isFromLeft ? MouthDepthCells : -MouthDepthCells;
        int height = Mathf.Clamp(row, BottomRow, Mathf.Max(BottomRow, TopRow));
        int edge = FindEdgeColumn(height, isFromLeft);
        int x = Mathf.Clamp(edge + inward, FirstColumn, LastColumn);
        int y = FindHighestCell(x, height);

        return y >= 0 ? new Vector2Int(x, y) : new Vector2Int(edge, height);
    }

    // 앞에서 다가갈 때 닿는 칸이다.
    public Vector2Int FindFrontContact(int column, int row)
    {
        int x = Mathf.Clamp(column, FirstColumn, LastColumn);

        for (int y = 0; y < Size; y++)
        {
            if (_solid[(y * Size) + x])
            {
                return new Vector2Int(x, Mathf.Clamp(row, y, FindTopRow(x)));
            }
        }

        return FindSideContact(row, true);
    }

    // 그 열에서 가장 높은 남은 칸의 줄이다. 비었으면 바닥 줄이다.
    public int FindTopRow(int column) => Mathf.Max(BottomRow, FindHighestCell(column, Size - 1));

    // 모양이 통째로 비어도 거짓을 돌려준다.
    public bool HasCellAbove(int column, int row) => FindHighestCell(column, Size - 1) > row;

    // 겉은 빨강과 초록에, 속은 파랑과 알파에 칠한다. 앞 값은 남은 부분, 뒤 값은 뜯긴 자리에 맞닿은 단면이다.
    public void PaintMask(Color32[] pixels, bool isInner)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            SetSolid(ref pixels[i], isInner, byte.MaxValue);
            SetRim(ref pixels[i], isInner, 0);
        }

        for (int i = 0; i < _solid.Length; i++)
        {
            if (_original[i] && !_solid[i])
            {
                PaintAroundCut(pixels, isInner, i);
            }
        }
    }

    // 그 높이 아래에서 가장 높은 남은 칸의 줄이다. 없으면 -1이다.
    private int FindHighestCell(int column, int row)
    {
        for (int y = Mathf.Min(row, Size - 1); y >= 0; y--)
        {
            if (_solid[(y * Size) + column])
            {
                return y;
            }
        }

        return -1;
    }

    // 파낸 칸은 비우고, 곁의 남은 칸은 단면으로 칠하고, 곁의 옅은 외곽선은 함께 지운다.
    private void PaintAroundCut(Color32[] pixels, bool isInner, int cut)
    {
        int cutX = cut % Size;
        int cutY = cut / Size;
        SetSolid(ref pixels[cut], isInner, 0);

        for (int y = Mathf.Max(0, cutY - RimCells); y <= Mathf.Min(Size - 1, cutY + RimCells); y++)
        {
            for (int x = Mathf.Max(0, cutX - RimCells); x <= Mathf.Min(Size - 1, cutX + RimCells); x++)
            {
                int index = (y * Size) + x;
                int distance = ((x - cutX) * (x - cutX)) + ((y - cutY) * (y - cutY));

                if (_solid[index] && distance <= RimCells * RimCells)
                {
                    SetRim(ref pixels[index], isInner, byte.MaxValue);
                }
                else if (!_original[index] && distance <= OutlineCells * OutlineCells)
                {
                    SetSolid(ref pixels[index], isInner, 0);
                }
            }
        }
    }

    private static void SetSolid(ref Color32 pixel, bool isInner, byte amount)
    {
        if (isInner)
        {
            pixel.b = amount;
        }
        else
        {
            pixel.r = amount;
        }
    }

    private static void SetRim(ref Color32 pixel, bool isInner, byte amount)
    {
        if (isInner)
        {
            pixel.a = amount;
        }
        else
        {
            pixel.g = amount;
        }
    }

    // 그 줄에서 가장 바깥에 남은 열이다. 비었으면 남은 바깥 끝 열이다.
    private int FindEdgeColumn(int row, bool isFromLeft)
    {
        int step = isFromLeft ? 1 : -1;

        for (int x = isFromLeft ? FirstColumn : LastColumn; x >= FirstColumn && x <= LastColumn; x += step)
        {
            if (_solid[(row * Size) + x])
            {
                return x;
            }
        }

        return isFromLeft ? FirstColumn : LastColumn;
    }

    // 작은 값부터 파낸다. 가로로만 흔들어 이로 문 듯한 가장자리를 만들되 열 안의 순서는 바꾸지 않는다.
    private static float CalculateCost(int x, int y, Vector2 center)
    {
        float tooth = Mathf.Abs(Mathf.Sin((x - center.x) / ToothWidthCells * Mathf.PI));

        return (SideSlope * Mathf.Abs(x - center.x)) - y - (ToothCells * tooth);
    }

    private void MeasureExtent()
    {
        FirstColumn = Size - 1;
        LastColumn = 0;
        BottomRow = Size - 1;
        TopRow = 0;

        for (int i = 0; i < _solid.Length; i++)
        {
            if (_solid[i])
            {
                FirstColumn = Mathf.Min(FirstColumn, i % Size);
                LastColumn = Mathf.Max(LastColumn, i % Size);
                BottomRow = Mathf.Min(BottomRow, i / Size);
                TopRow = Mathf.Max(TopRow, i / Size);
            }
        }
    }
}
