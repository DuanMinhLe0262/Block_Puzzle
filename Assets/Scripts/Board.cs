using System;
using System.Collections.Generic;
using UnityEngine;

public class Board : MonoBehaviour
{
    public const int Size = 8;
    [SerializeField] private Cell cellPrefab;
    [SerializeField] private Transform cellsTransform;

    [SerializeField] private ClearBurstSpawner clearVfx;
    [SerializeField] private float clearDelay = 0.12f; 

    private readonly Cell[,] cells = new Cell[Size, Size];
    private readonly int[,] data = new int[Size, Size]; // 0: empty, 1: Hover, 2: Normal

    private readonly List<Vector2Int> hoverPoints = new();
    private readonly List<int> highlightPolyominoColumns = new();
    private readonly List<int> highlightPolyominoRows = new();
    private readonly List<int> fullLineColumns = new();
    private readonly List<int> fullLineRows = new();

    // ✅ Events: Board chỉ bắn signal, không tính điểm
    public event Action<int> OnBlocksPlaced;   // number of blocks placed (cells)
    public event Action<int> OnLinesCleared;   // number of lines cleared (rows+cols)

    private void Start()
    {
        for (var r = 0; r < Size; ++r)
        {
            for (var c = 0; c < Size; ++c)
            {
                cells[r, c] = Instantiate(cellPrefab, cellsTransform);
                cells[r, c].transform.position = new(c + 0.5f, r + 0.5f, 0.0f);
                cells[r, c].Hide();
            }
        }

        if (clearVfx == null)
            clearVfx = FindFirstObjectByType<ClearBurstSpawner>();
    }

    public void Hover(Vector2Int point, int polyominoIndex)
    {
        var polyomino = Polyominos.Get(polyominoIndex);
        var polyominoRows = polyomino.GetLength(0);
        var polyominoColumns = polyomino.GetLength(1);

        UnHover();
        UnHighlight();

        highlightPolyominoColumns.Clear();
        highlightPolyominoRows.Clear();

        HoverPoints(point, polyominoRows, polyominoColumns, polyomino);

        if (hoverPoints.Count > 0)
        {
            Hover();
            Highlight(point, polyominoColumns, polyominoRows);

            foreach (var fullLineColumn in fullLineColumns)
                highlightPolyominoColumns.Add(fullLineColumn - point.x);

            foreach (var fullLineRow in fullLineRows)
                highlightPolyominoRows.Add(fullLineRow - point.y);
        }
    }

    private void HoverPoints(Vector2Int point, int polyominoRows, int polyominoColumns, int[,] polyomino)
    {
        hoverPoints.Clear();

        for (var r = 0; r < polyominoRows; ++r)
        {
            for (var c = 0; c < polyominoColumns; ++c)
            {
                if (polyomino[r, c] <= 0) continue;

                var hoverPoint = point + new Vector2Int(c, r);
                if (!IsValidPoint(hoverPoint))
                {
                    hoverPoints.Clear();
                    return;
                }
                hoverPoints.Add(hoverPoint);
            }
        }
    }

    private bool IsValidPoint(Vector2Int point)
    {
        if (point.x < 0 || Size <= point.x) return false;
        if (point.y < 0 || Size <= point.y) return false;
        if (data[point.y, point.x] > 0) return false;
        return true;
    }

    private void Hover()
    {
        foreach (var p in hoverPoints)
        {
            data[p.y, p.x] = 1;
            cells[p.y, p.x].Hover();
        }
    }

    private void UnHover()
    {
        foreach (var p in hoverPoints)
        {
            if (data[p.y, p.x] == 1)
            {
                data[p.y, p.x] = 0;
                cells[p.y, p.x].Hide();
            }
        }
        hoverPoints.Clear();
    }

    public bool Place(Vector2Int point, int polyominoIndex)
    {
        var polyomino = Polyominos.Get(polyominoIndex);
        var polyominoRows = polyomino.GetLength(0);
        var polyominoColumns = polyomino.GetLength(1);

        UnHover();
        HoverPoints(point, polyominoRows, polyominoColumns, polyomino);

        if (hoverPoints.Count == 0) return false;

        PlaceInternal(point, polyominoColumns, polyominoRows);
        return true;
    }

    private void PlaceInternal(Vector2Int point, int polyominoColumns, int polyominoRows)
    {
        foreach (var p in hoverPoints)
        {
            data[p.y, p.x] = 2;
            cells[p.y, p.x].Normal();
        }

        OnBlocksPlaced?.Invoke(hoverPoints.Count);

        int clearedLines = ClearFullLinesAndReturnCount(point, polyominoColumns, polyominoRows);
        if (clearedLines > 0)
            OnLinesCleared?.Invoke(clearedLines);

        hoverPoints.Clear();
    }

    private int ClearFullLinesAndReturnCount(Vector2Int point, int polyominoColumns, int polyominoRows)
    {
        FullLineColumns(point.x, point.x + polyominoColumns);
        FullLineRows(point.y, point.y + polyominoRows);

        int linesCount = fullLineColumns.Count + fullLineRows.Count;
        if (linesCount == 0) return 0;

        // collect cell unique (không clear 2 lần)
        var toClear = new HashSet<Vector2Int>();

        foreach (var r in fullLineRows)
            for (var c = 0; c < Size; ++c)
                toClear.Add(new Vector2Int(c, r));

        foreach (var c in fullLineColumns)
            for (var r = 0; r < Size; ++r)
                toClear.Add(new Vector2Int(c, r));

        SpawnClearLineVfx();

        StartCoroutine(CoClearAfterDelay(toClear, clearDelay));

        return linesCount;
    }

    private void SpawnClearLineVfx()
    {
        if (clearVfx == null) return;

        // center row: (Size/2, r+0.5)
        foreach (var r in fullLineRows)
        {
            Vector3 center = new Vector3(Size * 0.5f, r + 0.5f, 0f);
            clearVfx.Spawn(center);
        }

        // center column: (c+0.5, Size/2)
        foreach (var c in fullLineColumns)
        {
            Vector3 center = new Vector3(c + 0.5f, Size * 0.5f, 0f);
            clearVfx.Spawn(center);
        }
    }

    private System.Collections.IEnumerator CoClearAfterDelay(HashSet<Vector2Int> toClear, float delay)
    {
        yield return new WaitForSeconds(delay);

        foreach (var p in toClear)
        {
            data[p.y, p.x] = 0;
            cells[p.y, p.x].Hide();
        }
    }

    private void FullLineRows(int fromRow, int toRowExclusive)
    {
        fullLineRows.Clear();

        // clamp để tránh out-of-range nếu piece sát biên
        fromRow = Mathf.Clamp(fromRow, 0, Size);
        toRowExclusive = Mathf.Clamp(toRowExclusive, 0, Size);

        for (var r = fromRow; r < toRowExclusive; ++r)
        {
            bool isFullLine = true;
            for (var c = 0; c < Size; ++c)
            {
                if (data[r, c] != 2) { isFullLine = false; break; }
            }
            if (isFullLine) fullLineRows.Add(r);
        }
    }

    private void FullLineColumns(int fromColumn, int toColumnExclusive)
    {
        fullLineColumns.Clear();

        fromColumn = Mathf.Clamp(fromColumn, 0, Size);
        toColumnExclusive = Mathf.Clamp(toColumnExclusive, 0, Size);

        for (var c = fromColumn; c < toColumnExclusive; ++c)
        {
            bool isFullLine = true;
            for (var r = 0; r < Size; ++r)
            {
                if (data[r, c] != 2) { isFullLine = false; break; }
            }
            if (isFullLine) fullLineColumns.Add(c);
        }
    }

    private void UnHighlight()
    {
        UnHighlightFullLineColumns();
        UnHighlightFullLineRows();
    }

    private void Highlight(Vector2Int point, int polyominoColumns, int polyominoRows)
    {
        PredictFullLineColumns(point.x, point.x + polyominoColumns);
        PredictFullLineRows(point.y, point.y + polyominoRows);
        HighlightFullLineColumns();
        HighlightFullLineRows();
    }

    private void PredictFullLineColumns(int fromColumn, int toColumnExclusive)
    {
        fullLineColumns.Clear();
        fromColumn = Mathf.Clamp(fromColumn, 0, Size);
        toColumnExclusive = Mathf.Clamp(toColumnExclusive, 0, Size);

        for (var c = fromColumn; c < toColumnExclusive; ++c)
        {
            bool isFullLine = true;
            for (var r = 0; r < Size; ++r)
            {
                if (data[r, c] != 1 && data[r, c] != 2) { isFullLine = false; break; }
            }
            if (isFullLine) fullLineColumns.Add(c);
        }
    }

    private void PredictFullLineRows(int fromRow, int toRowExclusive)
    {
        fullLineRows.Clear();
        fromRow = Mathf.Clamp(fromRow, 0, Size);
        toRowExclusive = Mathf.Clamp(toRowExclusive, 0, Size);

        for (var r = fromRow; r < toRowExclusive; ++r)
        {
            bool isFullLine = true;
            for (var c = 0; c < Size; ++c)
            {
                if (data[r, c] != 1 && data[r, c] != 2) { isFullLine = false; break; }
            }
            if (isFullLine) fullLineRows.Add(r);
        }
    }

    private void HighlightFullLineRows()
    {
        foreach (var r in fullLineRows)
        {
            for (var c = 0; c < Size; ++c)
                if (data[r, c] == 2) cells[r, c].Highlight();
        }
    }

    private void HighlightFullLineColumns()
    {
        foreach (var c in fullLineColumns)
        {
            for (var r = 0; r < Size; ++r)
                if (data[r, c] == 2) cells[r, c].Highlight();
        }
    }

    private void UnHighlightFullLineRows()
    {
        foreach (var r in fullLineRows)
        {
            for (var c = 0; c < Size; ++c)
                if (data[r, c] == 2) cells[r, c].Normal();
        }
    }

    private void UnHighlightFullLineColumns()
    {
        foreach (var c in fullLineColumns)
        {
            for (var r = 0; r < Size; ++r)
                if (data[r, c] == 2) cells[r, c].Normal();
        }
    }

    public bool CheckPlace(int polyominoIndex)
    {
        var polyomino = Polyominos.Get(polyominoIndex);
        var polyominoRows = polyomino.GetLength(0);
        var polyominoColumns = polyomino.GetLength(1);

        for (var r = 0; r <= Size - polyominoRows; ++r)
        {
            for (var c = 0; c <= Size - polyominoColumns; ++c)
            {
                if (CheckPlaceAt(c, r, polyominoColumns, polyominoRows, polyomino))
                    return true;
            }
        }
        return false;
    }

    private bool CheckPlaceAt(int column, int row, int polyominoColumns, int polyominoRows, int[,] polyomino)
    {
        for (var r = 0; r < polyominoRows; ++r)
        {
            for (var c = 0; c < polyominoColumns; ++c)
            {
                if (polyomino[r, c] > 0 && data[row + r, column + c] == 2)
                    return false;
            }
        }
        return true;
    }

    public List<int> HighlightPolyominoColumns => highlightPolyominoColumns;
    public List<int> HighlightPolyominoRows => highlightPolyominoRows;
}