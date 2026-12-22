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
    private readonly Color32[] _maskPixels;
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
        _maskPixels = new Color32[size * size];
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
        int x = Mathf.Clamp((isFromLeft ? FirstColumn : LastColumn) + inward, FirstColumn, LastColumn);
        int y = FindHighestCell(x, row);

        return new Vector2Int(x, y >= 0 ? y : BottomRow);
    }

    // 앞에서 다가갈 때 닿는 칸이다.
    public Vector2Int FindFrontContact(int column, int row)
    {
        int x = Mathf.Clamp(column, FirstColumn, LastColumn);

        for (int y = 0; y < Size; y++)
        {
            if (_solid[(y * Size) + x])
            {
                return new Vector2Int(x, Mathf.Max(y, row));
            }
        }

        return FindSideContact(row, true);
    }

    // 그 열에서 가장 높은 남은 칸의 줄이다. 비었으면 바닥 줄이다.
    public int FindTopRow(int column) => Mathf.Max(BottomRow, FindHighestCell(column, Size - 1));

    // 빨강은 남은 부분, 초록은 뜯긴 자리에 맞닿은 단면이다.
    public void WriteMask(Texture2D mask)
    {
        for (int i = 0; i < _maskPixels.Length; i++)
        {
            _maskPixels[i] = new Color32(byte.MaxValue, 0, 0, byte.MaxValue);
        }

        for (int i = 0; i < _solid.Length; i++)
        {
            if (_original[i] && !_solid[i])
            {
                PaintAroundCut(i % Size, i / Size);
            }
        }

        mask.SetPixels32(_maskPixels);
        mask.Apply(false);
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
    private void PaintAroundCut(int cutX, int cutY)
    {
        _maskPixels[(cutY * Size) + cutX].r = 0;

        for (int y = Mathf.Max(0, cutY - RimCells); y <= Mathf.Min(Size - 1, cutY + RimCells); y++)
        {
            for (int x = Mathf.Max(0, cutX - RimCells); x <= Mathf.Min(Size - 1, cutX + RimCells); x++)
            {
                int index = (y * Size) + x;
                int distance = ((x - cutX) * (x - cutX)) + ((y - cutY) * (y - cutY));

                if (_solid[index] && distance <= RimCells * RimCells)
                {
                    _maskPixels[index].g = byte.MaxValue;
                }
                else if (!_original[index] && distance <= OutlineCells * OutlineCells)
                {
                    _maskPixels[index].r = 0;
                }
            }
        }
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
