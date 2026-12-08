using System;
using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>
/// The board of the shape yard (<c>docs/SHAPES_PLAN.md</c>) without scene nodes: nine cells, each a stack of at most
/// <see cref="ShapePlans.MaxStack"/> pieces from the bottom up, and the pure rules of the lessons: whether a piece put on a
/// cell stands where the giraffe asked, whether the towers match a plan and whether the board is the house. The free
/// building is saved as the codes of its pieces (<see cref="ToCodes"/>).
/// </summary>
internal sealed class ShapeBoard
{
    private readonly List<ShapePiece>[] cells = Enumerable
        .Range(0, ShapePlans.Cells)
        .Select(_ => new List<ShapePiece>())
        .ToArray();

    internal IReadOnlyList<ShapePiece> this[int cell] => cells[cell];

    internal int Height(int cell) => cells[cell].Count;

    internal int Count => cells.Sum(cell => cell.Count);

    internal bool Empty => Count == 0;

    internal void Clear()
    {
        foreach (var cell in cells)
            cell.Clear();
    }

    /// <summary>Puts a piece on top of a cell; false when the cell is full.</summary>
    internal bool Put(int cell, ShapePiece piece)
    {
        if (!Valid(cell) || cells[cell].Count >= ShapePlans.MaxStack)
            return false;
        cells[cell].Add(piece);
        return true;
    }

    /// <summary>Puts a piece at the bottom of a cell, under everything that stands there.</summary>
    internal bool PutUnder(int cell, ShapePiece piece)
    {
        if (!Valid(cell) || cells[cell].Count >= ShapePlans.MaxStack)
            return false;
        cells[cell].Insert(0, piece);
        return true;
    }

    /// <summary>Takes the top piece of a cell away, or null when it is empty.</summary>
    internal ShapePiece? Take(int cell)
    {
        if (!Valid(cell) || cells[cell].Count == 0)
            return null;
        var top = cells[cell][^1];
        cells[cell].RemoveAt(cells[cell].Count - 1);
        return top;
    }

    private static bool Valid(int cell) => cell >= 0 && cell < ShapePlans.Cells;

    /// <summary>The cell whose middle is nearest a point of the yard's frame, if the point lies in one.</summary>
    internal static int? CellAt(Godot.Vector2 p)
    {
        for (int i = 0; i < ShapePlans.Cells; i++)
            if (ShapePlans.OnPad(ShapePlans.CellPad(i), p, ShapePlans.CellHalf))
                return i;
        return null;
    }

    /// <summary>
    /// Whether a piece put on <paramref name="cell"/> stands <paramref name="relation"/> the solid in the middle of the
    /// board: on it or under it on the middle cell, beside it on the cell to its left or right, in front of it on the
    /// cell towards the gate and behind it on the one towards the giraffe; left and right as seen from the gate.
    /// </summary>
    internal static bool Holds(ShapeRelation relation, int cell) => ShapePlans.CellsOf(relation).Contains(cell);

    /// <summary>Whether the towers on the board are exactly <paramref name="heights"/>.</summary>
    internal bool Matches(int[] heights) =>
        heights.Length == ShapePlans.Cells
        && Enumerable.Range(0, ShapePlans.Cells).All(i => cells[i].Count == heights[i]);

    /// <summary>
    /// Whether <paramref name="piece"/> is the next one of <paramref name="target"/> on <paramref name="cell"/>: the cell
    /// stands as the target does so far and the target goes on with this piece.
    /// </summary>
    internal bool NextOf(ShapePiece[][] target, int cell, ShapePiece piece)
    {
        if (!Valid(cell))
            return false;
        var want = target[cell];
        var have = cells[cell];
        if (have.Count >= want.Length)
            return false;
        for (int i = 0; i < have.Count; i++)
            if (have[i] != want[i])
                return false;
        return want[have.Count] == piece;
    }

    /// <summary>Whether the board is <paramref name="target"/> to the last piece.</summary>
    internal bool Is(ShapePiece[][] target) =>
        Enumerable.Range(0, ShapePlans.Cells).All(i => cells[i].SequenceEqual(target[i]));

    /// <summary>The codes of the pieces of each cell, from the bottom up, for the save.</summary>
    internal int[][] ToCodes() => cells.Select(cell => cell.Select(piece => piece.Code).ToArray()).ToArray();

    /// <summary>The board of a save; codes that are not pieces and cells beyond the nine are left out.</summary>
    internal static ShapeBoard FromCodes(int[][]? codes)
    {
        var board = new ShapeBoard();
        if (codes == null)
            return board;
        for (int i = 0; i < Math.Min(codes.Length, ShapePlans.Cells); i++)
            foreach (int code in codes[i] ?? Array.Empty<int>())
                if (ShapePiece.FromCode(code) is { } piece)
                    board.Put(i, piece);
        return board;
    }

    /// <summary>Whether the codes of a save make a board: nine cells of at most five known pieces.</summary>
    internal static bool ValidCodes(int[][]? codes) =>
        codes != null
        && codes.Length == ShapePlans.Cells
        && codes.All(cell =>
            cell != null && cell.Length <= ShapePlans.MaxStack && cell.All(code => ShapePiece.FromCode(code) != null)
        );

    /// <summary>A copy of the board.</summary>
    internal ShapeBoard Copy() => FromCodes(ToCodes());

    /// <summary>The stacks of the nine cells, from the bottom up, for the yard to show.</summary>
    internal IReadOnlyList<ShapePiece>[] Stacks =>
        cells.Select(cell => (IReadOnlyList<ShapePiece>)cell.ToArray()).ToArray();
}
