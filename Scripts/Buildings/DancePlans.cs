using System;
using System.Collections.Generic;
using Godot;

namespace MathRacer.Buildings;

/// <summary>The lessons of the dance card in their order (their numbers are the stamps), and the free dances.</summary>
internal enum DanceLessonKind
{
    /// <summary>The heart and the pencil: balloons passed on the side said, then a slalom.</summary>
    Sides,

    /// <summary>The left and the right shoe: shoes and gloves sorted to the rack of their side.</summary>
    Shoes,

    /// <summary>In a row: a story read from the left, numbers put in their place, a guest counted from a side.</summary>
    Row,

    /// <summary>The magic mirror: a shoe, a wing and a number turned to the other side.</summary>
    Mirror,

    /// <summary>Dance steps: a strip of cards danced across the floor.</summary>
    Steps,

    /// <summary>Face to face: the hands and the side of the dancer who looks at the car.</summary>
    Face,

    /// <summary>The pup programmed: a strip of cards tapped in that the pup walks.</summary>
    Program,

    /// <summary>The great ball: a bit of everything, with at most two mistakes.</summary>
    Ball,

    /// <summary>The free dances of a full card: the pup walks whatever strip is tapped in.</summary>
    Free,
}

/// <summary>A side said by the dancer: the heart is the left, the pencil the right (the hand that holds it).</summary>
internal enum DanceSide
{
    None,
    Heart,
    Pencil,
}

/// <summary>What the trailer carries in a lesson of the dance floor.</summary>
internal enum DanceThing
{
    ShoeLeft,
    ShoeRight,
    GloveLeft,
    GloveRight,

    /// <summary>A sock: it fits both feet.</summary>
    Sock,

    /// <summary>A cap: it has no side either.</summary>
    Cap,

    /// <summary>A board with a number, maybe turned back to front.</summary>
    Number,

    /// <summary>A wing of the butterfly on the stage.</summary>
    Wing,

    /// <summary>A ribbon for a guest on the bench.</summary>
    Ribbon,
}

/// <summary>A card of a strip of dance steps: one tile straight on, to the heart side or to the pencil side.</summary>
internal enum DanceCard
{
    Forward,
    Heart,
    Pencil,
}

/// <summary>Where the car stops on the dance meadow.</summary>
internal enum DanceSpotKind
{
    None,

    /// <summary>The counter of the shoe shop, where a shoe or a glove is loaded.</summary>
    Counter,

    /// <summary>A rack: 0 of the heart (left), 1 of the pencil (right), 2 the basket of things for both.</summary>
    Rack,

    /// <summary>One of the six boards of the row, counted from the left.</summary>
    Board,

    /// <summary>One of the five seats of the guests' bench, counted from the left.</summary>
    Seat,

    /// <summary>Before the dancer, where she takes what is brought to her.</summary>
    Talk,

    /// <summary>Before the stage with the butterfly.</summary>
    Stage,
}

internal readonly record struct DanceSpot(DanceSpotKind Kind, int Index = 0);

/// <summary>What a task of a lesson wants.</summary>
internal enum DanceTaskKind
{
    /// <summary>Pass the balloon <see cref="DanceTask.Cone"/> keeping it on <see cref="DanceTask.Side"/>.</summary>
    Balloon,

    /// <summary>Load <see cref="DanceTask.Thing"/> at the counter and bring it to the rack of its side.</summary>
    Sort,

    /// <summary>Stop at the picture <see cref="DanceTask.Board"/> of the story, in its order from the left.</summary>
    Story,

    /// <summary>Bring <see cref="DanceTask.Number"/> to its board, where the numbers grow to the right.</summary>
    Number,

    /// <summary>Bring the ribbon to the guest counted <see cref="DanceTask.Ordinal"/> from a side.</summary>
    Seat,

    /// <summary>Bring the dancer the other shoe of her pair: the one loaded, turned by the mirror.</summary>
    MirrorShoe,

    /// <summary>Bring the butterfly its other wing, turned by the mirror.</summary>
    MirrorWing,

    /// <summary>Bring a number to its board the right way round, through the mirror if it came back to front.</summary>
    MirrorNumber,

    /// <summary>Dance the strip of <see cref="DanceTask.Cards"/> from the start tile.</summary>
    Steps,

    /// <summary>Bring a shoe to the dancer's hand of <see cref="DanceTask.Side"/>; she looks at the car if <see cref="DanceTask.Facing"/>.</summary>
    Hand,

    /// <summary>Step to the car's own <see cref="DanceTask.Side"/> while the dancer, facing the car, steps to hers.</summary>
    Step,

    /// <summary>Tap in a strip of cards that walks the pup to the flower.</summary>
    Program,
}

/// <summary>
/// One task of a lesson. Tiles of the floor are numbered <c>column + 5 × row</c>, columns from the left and rows from the
/// gate as seen from the gate; a facing is 0 away from the gate, 1 to the right, 2 toward the gate, 3 to the left.
/// </summary>
internal sealed record DanceTask(DanceTaskKind Kind)
{
    public int Cone { get; init; }

    public DanceSide Side { get; init; }

    public DanceThing Thing { get; init; }

    /// <summary>The number of a board, 0–10.</summary>
    public int Number { get; init; }

    /// <summary>A number that came back to front.</summary>
    public bool Mirrored { get; init; }

    /// <summary>The board of a story picture or of a number, 0–5 from the left.</summary>
    public int Board { get; init; }

    /// <summary>The numbers shown on the six boards, −1 where one is missing.</summary>
    public int[] Numbers { get; init; } = Array.Empty<int>();

    /// <summary>The story of the boards (<see cref="DancePlans.Stories"/>).</summary>
    public int Story { get; init; }

    /// <summary>The seat of the guest, 0–4 from the left.</summary>
    public int Seat { get; init; }

    /// <summary>Whether the guest is counted from the left; otherwise from the right.</summary>
    public bool FromLeft { get; init; } = true;

    /// <summary>The count from the side, 1–5.</summary>
    public int Ordinal { get; init; } = 1;

    public DanceCard[] Cards { get; init; } = Array.Empty<DanceCard>();

    public int StartTile { get; init; }

    public int StartFacing { get; init; }

    public int GoalTile { get; init; } = -1;

    public int[] Pots { get; init; } = Array.Empty<int>();

    /// <summary>The dancer looks at the car.</summary>
    public bool Facing { get; init; }

    /// <summary>The way is shown: the side named, the flag blinking, the next tile gold.</summary>
    public bool Gold { get; init; }

    /// <summary>The slalom: the dancer says the sides of the next balloons at once.</summary>
    public bool Slalom { get; init; }
}

/// <summary>
/// The plan of the dance meadow of the centipede dancer (<c>docs/DANCE_PLAN.md</c>) in the frame of its site
/// (<see cref="Valley.DanceSite"/>): X across, Y along from the road into the yard. The frame is mirrored as seen from
/// above: for one who comes in at the gate, +X is on the LEFT. A fenced yard with a wide gate: in the middle the dance
/// floor of 5 × 5 tiles; on the left the shoe shop by the gate, the racks along the fence and the mirror gate in the lane
/// between them and the floor; on the right the balloon lane; across the far side the six boards, the stage with the
/// great mirror and the guests' bench.
/// </summary>
internal static class DancePlans
{
    // ---- The yard ----

    /// <summary>Half the width of the yard inside its fence, and its near (gate) and far sides.</summary>
    public const float FenceAcross = 30,
        FenceNear = 8,
        FenceFar = 60;

    public const float GateHalf = 7;

    /// <summary>The ground the yard and its gate take, in the frame.</summary>
    public const float ZoneAlongMin = 3,
        ZoneAlongMax = FenceFar + 3,
        ZoneAcross = FenceAcross + 2.5f;

    public static bool InYard(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= FenceAcross + margin && p.Y >= FenceNear - margin && p.Y <= FenceFar + margin;

    /// <summary>Where a lesson puts the car: inside the gate, facing in.</summary>
    public static readonly Vector2 Start = new(0, 12),
        StartDirection = new(0, 1);

    // ---- The floor ----

    public const int Columns = 5,
        Rows = 5,
        Tiles = Columns * Rows;

    public const float Tile = 4,
        FloorNear = 18;

    /// <summary>The middle of a tile: column 0 is the left one seen from the gate (+X), row 0 the one by the gate.</summary>
    public static Vector2 TileAt(int tile) => new(8 - Tile * (tile % Columns), FloorNear + 2 + Tile * (tile / Columns));

    public static int TileOf(int column, int row) =>
        column is >= 0 and < Columns && row is >= 0 and < Rows ? column + Columns * row : -1;

    /// <summary>The tile under a point of the frame, or −1 off the floor.</summary>
    public static int TileUnder(Vector2 p)
    {
        int column = Mathf.FloorToInt((10 - p.X) / Tile);
        int row = Mathf.FloorToInt((p.Y - FloorNear) / Tile);
        return TileOf(column, row);
    }

    /// <summary>A facing (0 away from the gate, 1 right, 2 toward the gate, 3 left) as a step of column and row.</summary>
    public static (int Column, int Row) StepOf(int facing) =>
        ((facing % 4 + 4) % 4) switch
        {
            0 => (0, 1),
            1 => (1, 0),
            2 => (0, -1),
            _ => (-1, 0),
        };

    /// <summary>A facing as a direction of the frame (columns grow toward −X).</summary>
    public static Vector2 DirectionOf(int facing)
    {
        var (column, row) = StepOf(facing);
        return new Vector2(-column, row);
    }

    /// <summary>The facing nearest to a direction of the frame.</summary>
    public static int FacingOf(Vector2 direction)
    {
        int best = 0;
        float most = float.MinValue;
        for (int f = 0; f < 4; f++)
        {
            float dot = DirectionOf(f).Dot(direction);
            if (dot > most)
                (best, most) = (f, dot);
        }
        return best;
    }

    /// <summary>The tile one step from <paramref name="tile"/> toward <paramref name="facing"/>, or −1 off the floor.</summary>
    public static int Next(int tile, int facing)
    {
        if (tile < 0)
            return -1;
        var (column, row) = StepOf(facing);
        return TileOf(tile % Columns + column, tile / Columns + row);
    }

    /// <summary>Where the dancer stands on the floor in the lesson face to face, and where the car starts.</summary>
    public static readonly int FaceTile = TileOf(2, 3),
        FaceStart = TileOf(2, 0);

    /// <summary>Where the pup of the program lesson waits before the floor, and where the car watches from.</summary>
    public static readonly Vector2 Watch = new(0, 13);

    // ---- The shop, the racks and the mirror ----

    public static readonly Vector2 Shop = new(25.5f, 14),
        CounterPad = new(20, 14);

    public const int Racks = 3;

    public static Vector2 RackAt(int rack) => new(27, 22 + rack * 7);

    public static Vector2 RackPad(int rack) => new(21.5f, 22 + rack * 7);

    /// <summary>The mirror gate across the lane between the floor and the racks; it turns what is driven through it away from the gate.</summary>
    public const float MirrorAlong = 30,
        MirrorFrom = 11.5f,
        MirrorTo = 16.5f;

    public static float MirrorMiddle => (MirrorFrom + MirrorTo) / 2;

    // ---- The dancer ----

    /// <summary>Where the dancer stands right of the gate (facing it), the pad before her, and where her pup waits.</summary>
    public static readonly Vector2 DancerSpot = new(-12, 14.5f),
        TalkPad = new(-12, 10.5f),
        PupSpot = new(-8.5f, 14);

    // ---- The far side ----

    public const int Boards = 6;

    /// <summary>A board of the row, 0 the left one seen from the floor.</summary>
    public static Vector2 BoardAt(int board) => new(27 - 3.4f * board, 53);

    public static Vector2 BoardPad(int board) => new(27 - 3.4f * board, 48);

    public const int Seats = 5;

    /// <summary>A seat of the guests' bench, 0 the left one seen from the floor.</summary>
    public static Vector2 SeatAt(int seat) => new(-10 - 4 * seat, 53);

    public static Vector2 SeatPad(int seat) => new(-10 - 4 * seat, 48);

    public static readonly Vector2 StageAt = new(0, 55),
        StagePad = new(0, 47.5f);

    /// <summary>The great mirror on the back of the stage.</summary>
    public const float GreatMirrorAlong = 58.6f,
        GreatMirrorHalf = 5;

    // ---- The balloon lane ----

    public const int Cones = 6;

    public static Vector2 ConeAt(int cone) => new(-21, 16 + 5.5f * cone);

    /// <summary>A car passes a balloon when it crosses the line across the lane this near to it.</summary>
    public const float ConeReach = 7;

    // ---- Pads ----

    public static readonly Vector2 PadHalf = new(2.2f, 2.2f),
        BoardHalf = new(1.5f, 2.2f),
        SeatHalf = new(1.8f, 2.2f),
        StageHalf = new(3, 2.2f);

    public static Vector2 PadOf(DanceSpot spot) =>
        spot.Kind switch
        {
            DanceSpotKind.Counter => CounterPad,
            DanceSpotKind.Rack => RackPad(spot.Index),
            DanceSpotKind.Board => BoardPad(spot.Index),
            DanceSpotKind.Seat => SeatPad(spot.Index),
            DanceSpotKind.Talk => TalkPad,
            DanceSpotKind.Stage => StagePad,
            _ => Start,
        };

    public static Vector2 HalfOf(DanceSpot spot) =>
        spot.Kind switch
        {
            DanceSpotKind.Board => BoardHalf,
            DanceSpotKind.Seat => SeatHalf,
            DanceSpotKind.Stage => StageHalf,
            _ => PadHalf,
        };

    public static bool OnPad(Vector2 pad, Vector2 p, Vector2 half)
    {
        var d = p - pad;
        return Mathf.Abs(d.X) <= half.X && Mathf.Abs(d.Y) <= half.Y;
    }

    /// <summary>Every spot of the yard, in a fixed order.</summary>
    public static DanceSpot[] AllSpots()
    {
        var spots = new List<DanceSpot> { new(DanceSpotKind.Counter) };
        for (int i = 0; i < Racks; i++)
            spots.Add(new(DanceSpotKind.Rack, i));
        for (int i = 0; i < Boards; i++)
            spots.Add(new(DanceSpotKind.Board, i));
        for (int i = 0; i < Seats; i++)
            spots.Add(new(DanceSpotKind.Seat, i));
        spots.Add(new(DanceSpotKind.Talk));
        spots.Add(new(DanceSpotKind.Stage));
        return spots.ToArray();
    }

    /// <summary>A board or a seat is taken only by a car that looks at it, not one passing across.</summary>
    public static bool Faces(DanceSpot spot) => spot.Kind is DanceSpotKind.Board or DanceSpotKind.Seat;

    // ---- What is carried ----

    /// <summary>The side of a thing: a left shoe or glove the heart, a right one the pencil, a sock or a cap none.</summary>
    public static DanceSide SideOf(DanceThing thing) =>
        thing switch
        {
            DanceThing.ShoeLeft or DanceThing.GloveLeft => DanceSide.Heart,
            DanceThing.ShoeRight or DanceThing.GloveRight => DanceSide.Pencil,
            _ => DanceSide.None,
        };

    /// <summary>The rack a thing goes to: of the heart, of the pencil, or the basket.</summary>
    public static int RackFor(DanceThing thing) =>
        SideOf(thing) switch
        {
            DanceSide.Heart => 0,
            DanceSide.Pencil => 1,
            _ => 2,
        };

    /// <summary>What the mirror makes of a thing: a left shoe a right one and back; a sock stays a sock.</summary>
    public static DanceThing Mirrored(DanceThing thing) =>
        thing switch
        {
            DanceThing.ShoeLeft => DanceThing.ShoeRight,
            DanceThing.ShoeRight => DanceThing.ShoeLeft,
            DanceThing.GloveLeft => DanceThing.GloveRight,
            DanceThing.GloveRight => DanceThing.GloveLeft,
            _ => thing,
        };

    /// <summary>The digits that look different back to front (0, 1 and 8 do not, so they never come mirrored).</summary>
    public static bool Turnable(int number) => number is 2 or 3 or 4 or 5 or 6 or 7 or 9 or 10;

    // ---- The stories of the boards ----

    /// <summary>The stories told by four pictures from the left: a seed growing, a chick hatching, a snowman.</summary>
    public const int Stories = 3;

    public const int StoryPictures = 4;

    // ---- Driving ----

    public const float StopSpeed = .6f,
        StopHold = .5f;

    public const float LeaveMargin = 6;

    public const float Jump = 40;

    /// <summary>A car that stands on a board or a seat must look at it within this angle (cos 60°).</summary>
    public const float FacingDot = .5f;

    /// <summary>A step of the dance is decided once the car has driven this far since the last one.</summary>
    public const float StepLength = 4.2f;

    /// <summary>A step that turns more than this (rad) is to a side; more than <see cref="StepBack"/> is back.</summary>
    public const float StepTurn = .55f,
        StepBack = 2.4f;

    /// <summary>In the lesson face to face, so many mistakes in one task turn the dancer's back to the car.</summary>
    public const int FaceHelp = 3;

    /// <summary>The pup takes a card every this many seconds.</summary>
    public const float PupStep = .8f;

    /// <summary>A strip of the lessons has at most this many cards, a free dance this many.</summary>
    public const int LessonCards = 8,
        FreeCards = 12;

    // ---- The lessons ----

    public const int Lessons = 8;

    public const int BallMistakes = 2;

    public const int StampCoins = 10,
        BallCoins = 15,
        TaskCoins = 2,
        ReplayCoins = 1;

    public static int CoinsOfStamp(DanceLessonKind kind) => kind == DanceLessonKind.Ball ? BallCoins : StampCoins;
}
