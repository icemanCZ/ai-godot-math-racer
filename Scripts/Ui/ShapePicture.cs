using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>What a <see cref="ShapePicture"/> shows.</summary>
internal enum ShapePictureKind
{
    /// <summary>The store: a shelf with a cube, a ball and a cone.</summary>
    Store,

    /// <summary>What rolls: a ball on a ramp.</summary>
    Rolling,

    /// <summary>Prints and holes: a wall with a round hole and a ball before it.</summary>
    Holes,

    /// <summary>Places: a cube on a cylinder, an arrow pointing at it.</summary>
    Places,

    /// <summary>Left and right: two arrows turning away from each other.</summary>
    LeftRight,

    /// <summary>Patterns: red, blue, red, blue and a question.</summary>
    Patterns,

    /// <summary>Towers by a plan: three towers of one, two and three cubes.</summary>
    Towers,

    /// <summary>The hedgehogs' house: a cube with a roof, a block with a roof and a tower with a cone.</summary>
    House,

    /// <summary>Free building: the crane's hook with a cube.</summary>
    Free,

    /// <summary>The little builder's card.</summary>
    Card,

    /// <summary>A solid (<see cref="ShapeSketch.Piece"/>).</summary>
    Solid,

    /// <summary>The skittles and a ball.</summary>
    Skittles,

    /// <summary>A hole of the wall (<see cref="ShapeSketch.Hole"/>).</summary>
    Hole,

    /// <summary>The board seen from the gate, with the cells where the piece goes lit.</summary>
    Board,

    /// <summary>An arrow turning left or right (<see cref="ShapeSketch.Left"/>).</summary>
    Hands,

    /// <summary>A row of the posts with a question where it goes on.</summary>
    Row,

    /// <summary>A plan: the board from above with the height of each tower as a number and its dots.</summary>
    Plan,

    /// <summary>A picture of towers to build as they stand.</summary>
    Model,

    /// <summary>The hedgehogs at their new house.</summary>
    Hedgehogs,
}

/// <summary>What a corner panel or a card draws: a kind and what it is drawn for.</summary>
internal sealed record ShapeSketch(ShapePictureKind Kind)
{
    public ShapePiece Piece { get; init; }

    public ShapeHole Hole { get; init; }

    /// <summary>The stacks of the board, from the bottom up.</summary>
    public IReadOnlyList<ShapePiece>[]? Board { get; init; }

    /// <summary>The cells where the piece may go, lit gold.</summary>
    public int[] Cells { get; init; } = Array.Empty<int>();

    /// <summary>The piece goes under what stands on its cell.</summary>
    public bool Under { get; init; }

    public bool Left { get; init; }

    public ShapePiece[] Row { get; init; } = Array.Empty<ShapePiece>();

    /// <summary>How many pieces of the row stand before the question.</summary>
    public int Shown { get; init; }

    public int[] Heights { get; init; } = Array.Empty<int>();
}

/// <summary>
/// The pictures of the shape yard (<c>docs/SHAPES_PLAN.md</c>), drawn for a child who cannot read: the lessons of the
/// little builder's card, the solids in their colours, the board as it is seen from the gate, the plans with their
/// numbers and dots, a row with its question, the holes of the wall, a turn and the hedgehogs' house. Only the numbers of
/// the plans are written. A picture may be faded and may carry the green stamp of a lesson done.
/// </summary>
public partial class ShapePicture : Control
{
    private static readonly Color Ink = new("2a2c30");
    private static readonly Color Gold = new("ffc928");
    private static readonly Color Wood = new("b07a45");
    private static readonly Color Paper = new("fbf6ea");

    private ShapeSketch sketch = new(ShapePictureKind.Card);

    internal ShapeSketch Sketch
    {
        get => sketch;
        set
        {
            if (sketch != value)
                QueueRedraw();
            sketch = value;
        }
    }

    internal ShapePictureKind Kind
    {
        get => sketch.Kind;
        set => Sketch = new ShapeSketch(value);
    }

    internal bool Faded { get; init; }

    internal bool Stamped { get; init; }

    /// <summary>The picture of a lesson in the order of <see cref="ShapeLessonKind"/>.</summary>
    internal static ShapePictureKind OfLesson(int lesson) =>
        lesson is >= 0 and <= (int)ShapeLessonKind.Free ? (ShapePictureKind)lesson : ShapePictureKind.Card;

    public override void _Ready()
    {
        Resized += QueueRedraw;
        if (Faded)
            Modulate = new Color(1, 1, 1, .35f);
    }

    private static ShapePiece Shelf(ShapeSolid solid) => ShapePlans.ShelfPiece(solid);

    public override void _Draw()
    {
        float s = Mathf.Min(Size.X, Size.Y);
        var c = Size / 2;
        var k = Sketch;
        switch (k.Kind)
        {
            case ShapePictureKind.Store:
                DrawRect(new Rect2(c.X - s * .44f, c.Y + s * .16f, s * .88f, s * .07f), Wood);
                DrawPiece(Shelf(ShapeSolid.Cube), c + new Vector2(-s * .28f, s * .16f), s * .22f);
                DrawPiece(Shelf(ShapeSolid.Ball), c + new Vector2(0, s * .16f), s * .22f);
                DrawPiece(Shelf(ShapeSolid.Cone), c + new Vector2(s * .28f, s * .16f), s * .22f);
                break;
            case ShapePictureKind.Rolling:
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(-s * .44f, -s * .18f),
                        c + new Vector2(s * .44f, s * .3f),
                        c + new Vector2(-s * .44f, s * .3f),
                    },
                    Wood
                );
                DrawPiece(Shelf(ShapeSolid.Ball), c + new Vector2(-s * .1f, s * .04f), s * .2f);
                for (int i = 0; i < 3; i++)
                    DrawLine(
                        c + new Vector2(s * (.1f + i * .08f), -s * .14f),
                        c + new Vector2(s * (.2f + i * .08f), -s * .08f),
                        Ink,
                        Mathf.Max(2, s * .02f),
                        true
                    );
                break;
            case ShapePictureKind.Holes:
                DrawRect(new Rect2(c.X - s * .1f, c.Y - s * .4f, s * .5f, s * .8f), new Color("c9b18a"));
                DrawCircle(c + new Vector2(s * .15f, 0), s * .14f, Ink);
                DrawPiece(Shelf(ShapeSolid.Ball), c + new Vector2(-s * .3f, s * .13f), s * .22f);
                break;
            case ShapePictureKind.Places:
                DrawPiece(Shelf(ShapeSolid.Cylinder), c + new Vector2(-s * .08f, s * .38f), s * .32f);
                DrawPiece(Shelf(ShapeSolid.Cube), c + new Vector2(-s * .08f, s * .06f), s * .26f);
                DrawArrow(c + new Vector2(s * .42f, -s * .3f), c + new Vector2(s * .14f, -s * .12f), s * .05f, Gold);
                break;
            case ShapePictureKind.LeftRight:
                DrawTurn(c + new Vector2(-s * .02f, 0), s * .4f, true, new Color("3a74d8"));
                DrawTurn(c + new Vector2(s * .02f, 0), s * .4f, false, new Color("e0433a"));
                break;
            case ShapePictureKind.Patterns:
                for (int i = 0; i < 4; i++)
                    DrawPiece(
                        new ShapePiece(ShapeSolid.Cube, i % 2 == 0 ? ShapeColor.Red : ShapeColor.Blue),
                        c + new Vector2((i - 2) * s * .2f, s * .1f),
                        s * .17f
                    );
                DrawQuestion(c + new Vector2(s * .4f, s * .02f), s * .17f);
                break;
            case ShapePictureKind.Towers:
                for (int t = 0; t < 3; t++)
                for (int h = 0; h <= t; h++)
                    DrawPiece(
                        Shelf(ShapeSolid.Cube) with
                        {
                            Color = ShapePlans.BinColors[t],
                        },
                        c + new Vector2((t - 1) * s * .3f, s * .4f - h * s * .24f),
                        s * .24f
                    );
                break;
            case ShapePictureKind.House:
                DrawHouse(c, s, k.Board);
                break;
            case ShapePictureKind.Free:
                DrawLine(c + new Vector2(0, -s * .46f), c + new Vector2(0, -s * .12f), Ink, Mathf.Max(2, s * .03f));
                DrawArc(
                    c + new Vector2(0, -s * .08f),
                    s * .07f,
                    0,
                    Mathf.Pi * 1.3f,
                    12,
                    Gold,
                    Mathf.Max(2, s * .03f),
                    true
                );
                DrawPiece(Shelf(ShapeSolid.Roof), c + new Vector2(0, s * .14f), s * .3f);
                DrawPiece(Shelf(ShapeSolid.Cube), c + new Vector2(-s * .22f, s * .44f), s * .26f);
                DrawPiece(Shelf(ShapeSolid.Ball), c + new Vector2(s * .22f, s * .44f), s * .26f);
                break;
            case ShapePictureKind.Card:
                DrawRect(new Rect2(c.X - s * .4f, c.Y - s * .3f, s * .8f, s * .6f), Paper);
                DrawRect(
                    new Rect2(c.X - s * .4f, c.Y - s * .3f, s * .8f, s * .6f),
                    Wood,
                    false,
                    Mathf.Max(2, s * .03f)
                );
                DrawPiece(Shelf(ShapeSolid.Cube), c + new Vector2(-s * .2f, s * .2f), s * .2f);
                DrawPiece(Shelf(ShapeSolid.Cone), c + new Vector2(0, s * .2f), s * .2f);
                DrawPiece(Shelf(ShapeSolid.Ball), c + new Vector2(s * .2f, s * .2f), s * .2f);
                break;
            case ShapePictureKind.Solid:
                DrawPiece(k.Piece, c + new Vector2(0, s * .36f), s * .6f);
                break;
            case ShapePictureKind.Skittles:
                for (int i = 0; i < 3; i++)
                    DrawSkittle(c + new Vector2(s * (.05f + i * .15f), s * .34f), s * .36f);
                DrawPiece(Shelf(ShapeSolid.Ball), c + new Vector2(-s * .3f, s * .34f), s * .26f);
                break;
            case ShapePictureKind.Hole:
                DrawRect(new Rect2(c.X - s * .4f, c.Y - s * .4f, s * .8f, s * .8f), new Color("c9b18a"));
                DrawFace(k.Hole, c, s * .5f, Ink);
                break;
            case ShapePictureKind.Board:
                DrawBoard(c, s, k.Board, k.Cells, k.Piece, k.Under);
                break;
            case ShapePictureKind.Hands:
                DrawTurn(c, s * .7f, k.Left, new Color("45a852"));
                break;
            case ShapePictureKind.Row:
                DrawRow(c, k.Row, k.Shown);
                break;
            case ShapePictureKind.Plan:
                DrawPlan(c, s, k.Heights);
                break;
            case ShapePictureKind.Model:
                DrawModel(c, s, k.Heights);
                break;
            case ShapePictureKind.Hedgehogs:
                DrawHouse(c + new Vector2(0, -s * .06f), s * .8f, null);
                DrawHedgehog(c + new Vector2(-s * .3f, s * .36f), s * .11f);
                DrawHedgehog(c + new Vector2(s * .3f, s * .38f), s * .08f);
                break;
        }
        if (Stamped)
            DrawStamp(c + new Vector2(s * .3f, s * .3f), s * .18f);
    }

    /// <summary>A solid of width <paramref name="w"/> standing on <paramref name="bottom"/>, faded when a ghost.</summary>
    private void DrawPiece(ShapePiece piece, Vector2 bottom, float w, float alpha = 1)
    {
        var color = new Color(ShapePlans.Hex(piece.Color)) with { A = alpha };
        var dark = color.Darkened(.3f) with { A = alpha };
        var light = color.Lightened(.35f) with { A = alpha };
        var line = Ink with { A = alpha };
        float h = w * ShapePlans.Height(piece.Solid) / ShapePlans.Unit;
        float lw = Mathf.Max(1.5f, w * .04f);
        float x = bottom.X,
            y = bottom.Y;
        switch (piece.Solid)
        {
            case ShapeSolid.Cube:
            case ShapeSolid.Block:
            {
                float d = w * .2f;
                var front = new Rect2(x - w / 2, y - h, w * .85f, h);
                DrawColoredPolygon(
                    new[]
                    {
                        front.Position,
                        front.Position + new Vector2(d, -d),
                        front.Position + new Vector2(front.Size.X + d, -d),
                        front.Position + new Vector2(front.Size.X, 0),
                    },
                    light
                );
                DrawColoredPolygon(
                    new[]
                    {
                        front.End with
                        {
                            Y = front.Position.Y,
                        },
                        front.End with { Y = front.Position.Y } + new Vector2(d, -d),
                        front.End + new Vector2(d, -d),
                        front.End,
                    },
                    dark
                );
                DrawRect(front, color);
                DrawRect(front, line, false, lw);
                if (piece.Solid == ShapeSolid.Cube)
                    DrawCircle(front.GetCenter(), w * .09f, new Color("fbfbf7") with { A = alpha });
                break;
            }
            case ShapeSolid.Ball:
                DrawCircle(new Vector2(x, y - w / 2), w / 2, color);
                DrawArc(new Vector2(x, y - w / 2), w / 2, 0, Mathf.Tau, 28, line, lw, true);
                DrawCircle(new Vector2(x + w * .14f, y - w * .7f), w * .09f, new Color("fff6d0") with { A = alpha });
                break;
            case ShapeSolid.Cylinder:
                DrawRect(new Rect2(x - w / 2, y - h, w, h), color);
                Oval(new Vector2(x, y), new Vector2(w / 2, w * .14f), color);
                Oval(new Vector2(x, y - h), new Vector2(w / 2, w * .14f), light);
                DrawLine(new Vector2(x - w / 2, y), new Vector2(x - w / 2, y - h), line, lw);
                DrawLine(new Vector2(x + w / 2, y), new Vector2(x + w / 2, y - h), line, lw);
                break;
            case ShapeSolid.Cone:
                Oval(new Vector2(x, y), new Vector2(w / 2, w * .14f), dark);
                DrawColoredPolygon(new[] { new(x - w / 2, y), new(x, y - h), new Vector2(x + w / 2, y) }, color);
                DrawPolyline(new[] { new(x - w / 2, y), new(x, y - h), new Vector2(x + w / 2, y) }, line, lw, true);
                break;
            default:
            {
                float d = w * .2f;
                DrawColoredPolygon(
                    new[]
                    {
                        new(x, y - h),
                        new(x + d, y - h - d),
                        new(x + w * .42f + d, y - d),
                        new Vector2(x + w * .42f, y),
                    },
                    dark
                );
                var front = new[] { new(x - w / 2, y), new(x, y - h), new Vector2(x + w * .42f, y) };
                DrawColoredPolygon(front, color);
                DrawPolyline(front.Append(front[0]).ToArray(), line, lw, true);
                break;
            }
        }
    }

    /// <summary>A stack of pieces of width <paramref name="w"/> from <paramref name="bottom"/> up; returns its top.</summary>
    private float DrawStack(IEnumerable<ShapePiece> pieces, Vector2 bottom, float w, float alpha = 1)
    {
        float y = bottom.Y;
        foreach (var piece in pieces)
        {
            DrawPiece(piece, new Vector2(bottom.X, y), w, alpha);
            y -= w * ShapePlans.Height(piece.Solid) / ShapePlans.Unit;
        }
        return y;
    }

    /// <summary>
    /// The board seen from the gate: three rows of three cells, the far row higher and smaller, each with its stack;
    /// the cells of <paramref name="lit"/> gold and <paramref name="piece"/> ghosted on the first of them.
    /// </summary>
    private void DrawBoard(
        Vector2 c,
        float s,
        IReadOnlyList<ShapePiece>[]? board,
        int[] lit,
        ShapePiece piece,
        bool under
    )
    {
        for (int row = ShapePlans.Cells / 3 - 1; row >= 0; row--)
        {
            float scale = 1 - row * .14f;
            float step = s * .3f * scale;
            float y = c.Y + s * .4f - row * s * .17f;
            for (int col = 0; col < 3; col++)
            {
                int cell = ShapePlans.CellAt(row, col);
                var at = new Vector2(c.X + (col - 1) * step, y);
                var plate = new Rect2(at.X - step * .45f, at.Y - step * .12f, step * .9f, step * .24f);
                bool gold = lit.Contains(cell);
                DrawRect(plate, gold ? Gold : new Color("d8cdb8"));
                DrawRect(plate, Ink, false, Mathf.Max(1, s * .01f));
                var stack = board?[cell] ?? Array.Empty<ShapePiece>();
                float w = step * .55f;
                if (gold && cell == lit[0])
                {
                    if (under && stack.Count > 0)
                    {
                        DrawPiece(piece, at, w, .45f);
                        float lift = w * ShapePlans.Height(piece.Solid) / ShapePlans.Unit;
                        DrawStack(stack, at - new Vector2(0, lift), w);
                        DrawArrow(
                            at + new Vector2(-w * 1.1f, -lift * .5f),
                            at + new Vector2(-w * .55f, -lift * .5f),
                            w * .12f,
                            Gold
                        );
                        continue;
                    }
                    float top = DrawStack(stack, at, w);
                    DrawPiece(piece, new Vector2(at.X, top), w, .45f);
                    continue;
                }
                DrawStack(stack, at, w);
            }
        }
    }

    /// <summary>The house of the last lesson; the pieces not on the board yet faded.</summary>
    private void DrawHouse(Vector2 c, float s, IReadOnlyList<ShapePiece>[]? board)
    {
        var target = ShapePlans.HouseTarget();
        DrawRect(new Rect2(c.X - s * .46f, c.Y + s * .34f, s * .92f, s * .05f), new Color("6fae4f"));
        for (int col = 0; col < 3; col++)
        {
            int cell = ShapePlans.CellAt(1, col);
            float w = s * .26f;
            float y = c.Y + s * .34f;
            var have = board?[cell];
            for (int i = 0; i < target[cell].Length; i++)
            {
                var piece = target[cell][i];
                bool placed = board == null || have != null && have.Count > i && have[i] == piece;
                var at = new Vector2(c.X + (col - 1) * s * .3f, y);
                DrawPiece(piece, at, w, placed ? 1 : .3f);
                y -= w * ShapePlans.Height(piece.Solid) / ShapePlans.Unit;
            }
        }
    }

    /// <summary>A row of the posts: the pieces that stand, then a question where it goes on.</summary>
    private void DrawRow(Vector2 c, ShapePiece[] row, int shown)
    {
        int n = Math.Min(shown, row.Length) + 1;
        float step = Mathf.Min(Size.X / n, Size.Y * .7f);
        float w = step * .78f;
        float left = c.X - step * (n - 1) / 2;
        float bottom = c.Y + Size.Y * .34f;
        for (int i = 0; i < n - 1; i++)
            DrawPiece(row[i], new Vector2(left + i * step, bottom), w * .85f);
        DrawQuestion(new Vector2(left + (n - 1) * step, bottom - w * .5f), w * .5f);
    }

    /// <summary>A plan: the board from above, each cell with the number of cubes of its tower and as many dots.</summary>
    private void DrawPlan(Vector2 c, float s, int[] heights)
    {
        DrawRect(new Rect2(c.X - s * .48f, c.Y - s * .48f, s * .96f, s * .96f), Paper);
        float step = s * .31f;
        for (int cell = 0; cell < ShapePlans.Cells; cell++)
        {
            int col = ShapePlans.Column(cell),
                row = ShapePlans.Row(cell);
            // The far row at the top, left as seen from the gate on the left.
            var at = c + new Vector2((col - 1) * step, (1 - row) * step);
            var rect = new Rect2(at - Vector2.One * step * .46f, Vector2.One * step * .92f);
            int h = cell < heights.Length ? heights[cell] : 0;
            DrawRect(rect, h > 0 ? new Color("ffe9a8") : new Color("e8e1d2"));
            DrawRect(rect, Ink, false, Mathf.Max(1, s * .01f));
            if (h == 0)
                continue;
            Label(at + new Vector2(0, -step * .1f), step, (int)(step * .5f), h.ToString(), Ink);
            for (int d = 0; d < h; d++)
                DrawCircle(
                    at + new Vector2((d - (h - 1) / 2f) * step * .16f, step * .3f),
                    step * .06f,
                    new Color("e0433a")
                );
        }
    }

    /// <summary>A picture of the towers as they stand, seen from the gate, the far row higher.</summary>
    private void DrawModel(Vector2 c, float s, int[] heights)
    {
        var board = new IReadOnlyList<ShapePiece>[ShapePlans.Cells];
        for (int cell = 0; cell < board.Length; cell++)
            board[cell] = Enumerable
                .Range(0, cell < heights.Length ? heights[cell] : 0)
                .Select(i => new ShapePiece(ShapeSolid.Cube, ShapePlans.BinColors[(cell + i) % 4]))
                .ToArray();
        DrawBoard(c + new Vector2(0, s * .06f), s * .9f, board, Array.Empty<int>(), default, false);
    }

    /// <summary>A big arrow that goes up and turns to the left or to the right.</summary>
    private void DrawTurn(Vector2 c, float s, bool left, Color color)
    {
        float side = left ? -1 : 1;
        float width = Mathf.Max(4, s * .12f);
        var start = c + new Vector2(0, s * .45f);
        var bend = c + new Vector2(0, -s * .05f);
        DrawLine(start, bend, color, width, true);
        var points = new List<Vector2>();
        for (int i = 0; i <= 8; i++)
        {
            float a = i / 8f * Mathf.Pi / 2;
            points.Add(bend + new Vector2(side * (s * .2f - Mathf.Cos(a) * s * .2f), -Mathf.Sin(a) * s * .2f));
        }
        DrawPolyline(points.ToArray(), color, width, true);
        var tip = points[^1] + new Vector2(side * s * .22f, 0);
        DrawLine(points[^1], tip, color, width, true);
        DrawColoredPolygon(
            new[]
            {
                tip + new Vector2(side * s * .1f, 0),
                tip + new Vector2(0, -s * .12f),
                tip + new Vector2(0, s * .12f),
            },
            color
        );
    }

    private void DrawArrow(Vector2 from, Vector2 to, float width, Color color)
    {
        var dir = (to - from).Normalized();
        var normal = new Vector2(-dir.Y, dir.X);
        DrawLine(from, to - dir * width * 2, Ink, width * 1.6f, true);
        DrawLine(from, to - dir * width * 2, color, width, true);
        DrawColoredPolygon(
            new[] { to, to - dir * width * 3 + normal * width * 2, to - dir * width * 3 - normal * width * 2 },
            color
        );
    }

    private void DrawQuestion(Vector2 c, float r)
    {
        DrawRect(new Rect2(c - Vector2.One * r, Vector2.One * r * 2), Paper);
        DrawRect(new Rect2(c - Vector2.One * r, Vector2.One * r * 2), Gold, false, Mathf.Max(2, r * .16f));
        Label(c, r * 2, (int)(r * 1.5f), "?", Ink);
    }

    /// <summary>The face of a hole: a circle, a square, a triangle or a long rectangle.</summary>
    private void DrawFace(ShapeHole face, Vector2 c, float size, Color color)
    {
        float r = size / 2;
        switch (face)
        {
            case ShapeHole.Circle:
                DrawCircle(c, r, color);
                break;
            case ShapeHole.Square:
                DrawRect(new Rect2(c - Vector2.One * r * .85f, Vector2.One * r * 1.7f), color);
                break;
            case ShapeHole.Triangle:
                DrawColoredPolygon(
                    new[] { c + new Vector2(-r, r * .8f), c + new Vector2(0, -r), c + new Vector2(r, r * .8f) },
                    color
                );
                break;
            default:
                DrawRect(new Rect2(c - new Vector2(r * .55f, r), new Vector2(r * 1.1f, r * 2)), color);
                break;
        }
    }

    private void DrawSkittle(Vector2 bottom, float h)
    {
        Oval(bottom + new Vector2(0, -h * .3f), new Vector2(h * .16f, h * .3f), Colors.White);
        DrawCircle(bottom + new Vector2(0, -h * .75f), h * .1f, Colors.White);
        DrawRect(new Rect2(bottom.X - h * .1f, bottom.Y - h * .56f, h * .2f, h * .06f), new Color("e0433a"));
    }

    private void DrawHedgehog(Vector2 c, float r)
    {
        Oval(c, new Vector2(r * 1.3f, r), new Color("6b4a32"));
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.Pi + i * Mathf.Pi / 5;
            DrawLine(
                c,
                c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 1.6f,
                new Color("4a3020"),
                Mathf.Max(1, r * .2f)
            );
        }
        Oval(c + new Vector2(r * 1.2f, r * .2f), new Vector2(r * .55f, r * .4f), new Color("e3c49a"));
        DrawCircle(c + new Vector2(r * 1.7f, r * .2f), r * .12f, Ink);
        DrawCircle(c + new Vector2(r * 1.2f, 0), r * .1f, Ink);
    }

    private void Label(Vector2 c, float width, int size, string text, Color color) =>
        DrawString(
            ThemeDB.FallbackFont,
            c + new Vector2(-width / 2, size * .36f),
            text,
            HorizontalAlignment.Center,
            width,
            Math.Max(8, size),
            color
        );

    private void Oval(Vector2 c, Vector2 radius, Color color)
    {
        var points = new Vector2[24];
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.Tau / points.Length;
            points[i] = c + new Vector2(Mathf.Cos(a) * radius.X, Mathf.Sin(a) * radius.Y);
        }
        DrawColoredPolygon(points, color);
    }

    private void DrawStamp(Vector2 c, float r)
    {
        DrawCircle(c, r, new Color("4f9d5e"));
        DrawArc(c, r, 0, Mathf.Tau, 24, Colors.White, Mathf.Max(1, r * .14f), true);
        DrawPolyline(
            new[]
            {
                c + new Vector2(-r * .45f, 0),
                c + new Vector2(-r * .1f, r * .4f),
                c + new Vector2(r * .5f, -r * .4f),
            },
            Colors.White,
            Mathf.Max(1, r * .2f),
            true
        );
    }
}
