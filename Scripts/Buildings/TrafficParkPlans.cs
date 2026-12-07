using Godot;

namespace MathRacer.Buildings;

/// <summary>The six lessons of the traffic park, in the order of the stamps of the licence (saved by number).</summary>
internal enum TrafficRule
{
    /// <summary>Red means stop, green means go.</summary>
    Light,

    /// <summary>Stop at the zebra crossing and let the animals cross.</summary>
    Crossing,

    /// <summary>Turn right, left or go straight on as the warden says, with no arrows.</summary>
    Turns,

    /// <summary>Stop completely at the octagon, then go.</summary>
    Stop,

    /// <summary>Drive slowly past the nursery.</summary>
    Slow,

    /// <summary>The whole park at once, with no arrows and at most one whistle.</summary>
    Final,
}

/// <summary>What the car did at a crossroads, seen from the way it came.</summary>
internal enum TrafficMove
{
    Straight,
    Right,
    Left,
    Back,
}

/// <summary>
/// A straight way up to a line in the park, in the park's frame (<see cref="Valley.TrafficParkSite"/>): along the axis
/// "along" (local Y) or "across" (local X), in the lane at <paramref name="Lane"/> on the other axis, from
/// <paramref name="From"/> to the line at <paramref name="Line"/>, driven in the direction of <paramref name="Sign"/>.
/// </summary>
internal readonly record struct TrafficApproach(bool AlongAxis, float Lane, float From, float Line, int Sign)
{
    /// <summary>How far a point has come from the start of the way, in the direction it is driven.</summary>
    public float Progress(Vector2 p) => ((AlongAxis ? p.Y : p.X) - From) * Sign;

    /// <summary>How far the line is from the start of the way.</summary>
    public float LineProgress => (Line - From) * Sign;

    /// <summary>How far a point is from the middle of the lane.</summary>
    public float Offset(Vector2 p) => Mathf.Abs((AlongAxis ? p.X : p.Y) - Lane);

    /// <summary>The direction the way is driven in.</summary>
    public Vector2 Direction => AlongAxis ? new(0, Sign) : new(Sign, 0);

    /// <summary>The point of the way <paramref name="progress"/> from its start.</summary>
    public Vector2 Point(float progress) =>
        AlongAxis ? new(Lane, From + progress * Sign) : new(From + progress * Sign, Lane);
}

/// <summary>
/// The plan of the traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>) in its own frame, X across and Y along from the road:
/// three streets each way that meet at nine crossroads, numbered <c>column + 3 * row</c> from the gate's left; the
/// traffic light at the middle crossroads, the zebra crossing on the near street, the STOP sign on the left street and
/// the nursery on the right one; the routes of the lessons, their goals, the speeds and the coins.
/// </summary>
internal static class TrafficParkPlans
{
    /// <summary>The middles of the three streets that run along, across the park.</summary>
    public static readonly float[] Columns = { -22, 0, 22 };

    /// <summary>The middles of the three streets that run across, from the gate inwards.</summary>
    public static readonly float[] Rows = { 17, 39, 61 };

    /// <summary>Half the width of a street; a car is 1.85 m wide.</summary>
    public const float HalfStreet = 3.5f;

    /// <summary>The width of the pavement beside a street.</summary>
    public const float Pavement = 2;

    /// <summary>The fence round the park.</summary>
    public const float FenceAcross = 29.5f,
        FenceNear = 9.5f,
        FenceFar = 68.5f;

    /// <summary>The ground the park, its gate and the way from the road take, in the frame.</summary>
    public const float ZoneAlongMin = 3,
        ZoneAlongMax = 71,
        ZoneAcross = 32;

    /// <summary>Where the warden stands, beside the gate.</summary>
    public static readonly Vector2 WardenSpot = new(-6.5f, 5.5f);

    /// <summary>Where a lesson puts the car: in the gate, facing the first crossroads.</summary>
    public static readonly Vector2 Start = new(0, 11.5f);

    public static readonly Vector2 StartDirection = new(0, 1);

    /// <summary>The number of lessons and of stamps of the licence.</summary>
    public const int Lessons = 6;

    /// <summary>Crossroads 1, the middle one of the near street, is the one the gate leads to.</summary>
    public const int GateNode = 1;

    /// <summary>Stands for the gate as the neighbour of <see cref="GateNode"/> towards the road.</summary>
    public const int Gate = -2;

    // ---- The places of the rules ----

    /// <summary>The way up to the traffic light from the near street, to its white line before the middle crossroads.</summary>
    public static readonly TrafficApproach Light = new(
        true,
        Columns[1],
        Rows[0] + HalfStreet,
        Rows[1] - HalfStreet - 1,
        1
    );

    /// <summary>The middle of the zebra crossing, across the near street between the left and the middle crossroads.</summary>
    public const float ZebraMiddle = -11,
        ZebraHalfWidth = 1.5f;

    /// <summary>The way along the near street to the line before the zebra.</summary>
    public static readonly TrafficApproach Crossing = new(
        false,
        Rows[0],
        Columns[0] + HalfStreet,
        ZebraMiddle - ZebraHalfWidth - 1,
        1
    );

    /// <summary>The way down the left street to the thick line of the STOP sign before the left crossroads of the middle.</summary>
    public static readonly TrafficApproach StopSign = new(
        true,
        Columns[0],
        Rows[2] - HalfStreet,
        Rows[1] + HalfStreet + 1,
        -1
    );

    /// <summary>The street of the nursery: the right street between the middle and the far crossroads.</summary>
    public static readonly float SlowLane = Columns[2],
        SlowFrom = Rows[1] + HalfStreet,
        SlowTo = Rows[2] - HalfStreet;

    // ---- The routes of the lessons ----

    /// <summary>
    /// The crossroads the golden arrows of a lesson lead through: from the gate along the first ones once, then round the
    /// loop of the rest again and again. The lessons without arrows (the turns and the final drive) have none.
    /// </summary>
    public static int[] Lead(TrafficRule rule) =>
        rule switch
        {
            TrafficRule.Stop or TrafficRule.Slow => new[] { 1 },
            _ => System.Array.Empty<int>(),
        };

    public static int[] Loop(TrafficRule rule) =>
        rule switch
        {
            TrafficRule.Light => new[] { 1, 4, 5, 2 },
            TrafficRule.Crossing => new[] { 1, 4, 3, 0 },
            TrafficRule.Stop => new[] { 4, 7, 6, 3 },
            TrafficRule.Slow => new[] { 4, 5, 8, 7 },
            _ => System.Array.Empty<int>(),
        };

    /// <summary>The final drive: past the light, round the nursery, down past the STOP sign and back over the zebra.</summary>
    public static readonly int[] FinalRoute = { 1, 4, 5, 8, 7, 6, 3, 0, 1 };

    /// <summary>How many times a lesson's rule is kept before its stamp; the final drive counts its crossroads.</summary>
    public static int Goal(TrafficRule rule) =>
        rule switch
        {
            TrafficRule.Light => 3,
            TrafficRule.Crossing => 3,
            TrafficRule.Turns => 6,
            TrafficRule.Stop => 3,
            TrafficRule.Slow => 2,
            _ => FinalRoute.Length - 1,
        };

    /// <summary>The final drive gives its stamp with at most this many whistles.</summary>
    public const int FinalMistakes = 1;

    // ---- Speeds and times ----

    /// <summary>Below this the car stands (m/s); it must stand for <see cref="StopHold"/> seconds.</summary>
    public const float StopSpeed = .6f,
        StopHold = .5f;

    /// <summary>The car stands this far before a line at most, to count as waiting at it.</summary>
    public const float WaitReach = 8;

    /// <summary>The speed allowed in the street of the nursery (m/s; the car goes 15) and how long it may be passed.</summary>
    public const float SlowLimit = 6,
        SlowGrace = .35f;

    /// <summary>How long red and amber shine together before green.</summary>
    public const float AmberSeconds = 1.2f;

    /// <summary>How long the animals take over the zebra.</summary>
    public const float CrossSeconds = 3.2f;

    /// <summary>In the final drive the light is red this often when the car comes.</summary>
    public const float FinalRedChance = .65f;

    /// <summary>A car this far beyond the fence for a second has left the park.</summary>
    public const float LeaveMargin = 3;

    // ---- Coins ----

    /// <summary>Every rule kept pays a coin; the first stamp of a lesson pays more, that of the final drive most.</summary>
    public const int CoinsPerSpot = 1,
        LessonCoins = 5,
        FinalCoins = 15;

    public static int StampCoins(TrafficRule rule) => rule == TrafficRule.Final ? FinalCoins : LessonCoins;

    // ---- The grid ----

    /// <summary>A crossroads' middle.</summary>
    public static Vector2 Node(int node) => new(Columns[node % 3], Rows[node / 3]);

    /// <summary>The four directions of the grid: 0 across (+X), 1 along (+Y), 2 back across, 3 back along.</summary>
    public static Vector2 Direction(int direction) =>
        (direction & 3) switch
        {
            0 => new(1, 0),
            1 => new(0, 1),
            2 => new(-1, 0),
            _ => new(0, -1),
        };

    /// <summary>The direction of the grid nearest to <paramref name="d"/>.</summary>
    public static int DirectionOf(Vector2 d) =>
        Mathf.Abs(d.X) >= Mathf.Abs(d.Y) ? (d.X >= 0 ? 0 : 2)
        : d.Y >= 0 ? 1
        : 3;

    /// <summary>The crossroads next to <paramref name="node"/> in a direction, <see cref="Gate"/>, or -1 at the fence.</summary>
    public static int Neighbour(int node, int direction)
    {
        if (node == GateNode && (direction & 3) == 3)
            return Gate;
        var d = Direction(direction);
        int column = node % 3 + (int)d.X,
            row = node / 3 + (int)d.Y;
        return column is < 0 or > 2 || row is < 0 or > 2 ? -1 : column + 3 * row;
    }

    /// <summary>The direction from a crossroads to its neighbour.</summary>
    public static int DirectionTo(int from, int to) => DirectionOf(Node(to) - Node(from));

    /// <summary>
    /// Seen from the way the car came (<paramref name="travel"/>), the way it left. Turning right turns the grid's
    /// direction by one: driving along +Y the right hand is towards -X, as everywhere in the world (forward -Z, right +X).
    /// </summary>
    public static TrafficMove MoveOf(int travel, int exit) =>
        ((exit - travel) & 3) switch
        {
            0 => TrafficMove.Straight,
            1 => TrafficMove.Right,
            3 => TrafficMove.Left,
            _ => TrafficMove.Back,
        };

    /// <summary>The direction a move leaves in, from the way the car came.</summary>
    public static int Turn(int travel, TrafficMove move) =>
        (
            travel
            + move switch
            {
                TrafficMove.Right => 1,
                TrafficMove.Left => 3,
                TrafficMove.Back => 2,
                _ => 0,
            }
        ) & 3;

    /// <summary>The crossroads whose square a point is on, or -1.</summary>
    public static int NodeAt(Vector2 p)
    {
        for (int node = 0; node < 9; node++)
        {
            var c = Node(node);
            if (Mathf.Abs(p.X - c.X) <= HalfStreet + .3f && Mathf.Abs(p.Y - c.Y) <= HalfStreet + .3f)
                return node;
        }
        return -1;
    }

    /// <summary>Whether a point is inside the fence, or within <paramref name="margin"/> of it.</summary>
    public static bool InPark(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= FenceAcross + margin && p.Y >= FenceNear - margin && p.Y <= FenceFar + margin;

    /// <summary>Whether a point is on a street (or a crossroads) of the park rather than on a block or its pavement.</summary>
    public static bool OnStreet(Vector2 p)
    {
        foreach (float x in Columns)
            if (Mathf.Abs(p.X - x) <= HalfStreet && p.Y >= Rows[0] - HalfStreet && p.Y <= Rows[2] + HalfStreet)
                return true;
        foreach (float y in Rows)
            if (Mathf.Abs(p.Y - y) <= HalfStreet && p.X >= Columns[0] - HalfStreet && p.X <= Columns[2] + HalfStreet)
                return true;
        return Mathf.Abs(p.X - Columns[1]) <= HalfStreet && p.Y >= ZoneAlongMin && p.Y < Rows[0];
    }

    /// <summary>The blocks between the streets: their middles and half sizes.</summary>
    public static Rect2 Block(int column, int row)
    {
        float x0 = Columns[column] + HalfStreet,
            x1 = Columns[column + 1] - HalfStreet,
            y0 = Rows[row] + HalfStreet,
            y1 = Rows[row + 1] - HalfStreet;
        return new Rect2(x0, y0, x1 - x0, y1 - y0);
    }

    /// <summary>The block of the nursery, beside its street: between the middle and the right street, at the far side.</summary>
    public static Rect2 NurseryBlock => Block(1, 1);
}
