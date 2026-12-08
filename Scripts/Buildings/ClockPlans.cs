using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MathRacer.Buildings;

/// <summary>The seven lessons of the clock plaza, in the order of the stamps of the clockmaker's card (saved by number).</summary>
internal enum ClockLessonKind
{
    /// <summary>Once round the ring, clockwise, as the numbers light up and are counted aloud.</summary>
    Round,

    /// <summary>Set the hour the cat says: stop the car by its number.</summary>
    Hand,

    /// <summary>Set the hour the tower's dials show.</summary>
    Read,

    /// <summary>Count the calls of the cuckoo and stop by that number.</summary>
    Listen,

    /// <summary>A day of the kitten Tomík: wake up, school, lunch, play, supper and sleep, with the sun and the moon.</summary>
    Day,

    /// <summary>Fetch the four stopped clocks by the roads and set each to the hour it shows.</summary>
    Stopped,

    /// <summary>The whole day without help, and the sky of the valley goes with it.</summary>
    BigDay,
}

/// <summary>What a child does at an hour of the day of the kitten Tomík.</summary>
internal enum DayActivity
{
    Wake,
    School,
    Lunch,
    Play,
    Supper,
    Sleep,
}

/// <summary>An hour of the day of Tomík: on the dial (1 to 12), of the whole day (0 to 23) and what is done then.</summary>
internal readonly record struct DayScene(int Hour, int Hour24, DayActivity Activity);

/// <summary>
/// The plan of the clock plaza of the cat clockmaker (<c>docs/CLOCK_TOWER_PLAN.md</c>) in its own frame, X across and Y
/// along from the road (<see cref="Valley.ClockSite"/>): a round plaza whose middle is <see cref="Middle"/>, a one-way
/// ring round it driven clockwise as seen from above (from 12, the far side, towards 3 on +X), twelve stones with the
/// numbers outside the ring, the tower in the middle, the way in from the road under the arch of the six; the lessons,
/// their hours, the day of Tomík, the coins and how an hour of the dial becomes a time of the valley's day.
/// </summary>
internal static class ClockPlans
{
    // ---- The plaza ----

    /// <summary>How far from the road the middle of the plaza is.</summary>
    public const float Center = 34;

    /// <summary>The middle of the ring and how far it is from the middle of the plaza on each side.</summary>
    public const float RingRadius = 16,
        RingHalf = 3.2f;

    /// <summary>The stones with the numbers stand round the ring.</summary>
    public const float StoneRadius = 21.8f;

    /// <summary>The paved plaza ends here; the hedge stands just outside.</summary>
    public const float PlazaRadius = 24.6f;

    /// <summary>The lawn round the tower, inside the ring.</summary>
    public const float LawnRadius = RingRadius - RingHalf - .4f;

    /// <summary>Half the width of the tower's square foot.</summary>
    public const float TowerHalf = 2.2f;

    /// <summary>Half the width of the way in from the road, which runs along X = 0 under the arch of the six.</summary>
    public const float WayHalf = 3.4f;

    /// <summary>The way in starts by the road and joins the ring here.</summary>
    public const float WayFrom = 3,
        WayTo = Center - RingRadius;

    /// <summary>The ground the plaza, its way in, the cat and the workshop take, in the frame.</summary>
    public const float ZoneAlongMin = 3,
        ZoneAlongMax = Center + PlazaRadius + 3,
        ZoneAcross = PlazaRadius + 3;

    public static readonly Vector2 Middle = new(0, Center);

    /// <summary>Where the cat stands, beside the way in, between the road and the hedge.</summary>
    public static readonly Vector2 CatSpot = new(-7.5f, 5.8f);

    /// <summary>The clockmaker's workshop, where the clocks set going again hang, beside the way in.</summary>
    public static readonly Vector2 Workshop = new(9.2f, 6.4f);

    /// <summary>Where a lesson puts the car: in the way in, facing the ring.</summary>
    public static readonly Vector2 Start = new(0, Center - StoneRadius - 2.7f);

    public static readonly Vector2 StartDirection = new(0, 1);

    // ---- The dial ----

    /// <summary>
    /// The angle of an hour round the middle: 0 at 12 (towards +Y), growing clockwise towards 3. The frame of the site
    /// is mirrored as seen from above (driving along +Y the right hand is towards -X), so the three lies on -X.
    /// </summary>
    public static float HourAngle(int hour) => (hour % 12) * Mathf.Tau / 12;

    /// <summary>A point at <paramref name="radius"/> from the middle at <paramref name="angle"/>.</summary>
    public static Vector2 OnCircle(float radius, float angle) =>
        Middle + new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * radius;

    /// <summary>The middle of the pad on the ring before an hour's stone.</summary>
    public static Vector2 Pad(int hour) => OnCircle(RingRadius, HourAngle(hour));

    /// <summary>The angle of a point round the middle, 0 to τ, clockwise from 12.</summary>
    public static float AngleOf(Vector2 p)
    {
        var d = p - Middle;
        return Mathf.PosMod(Mathf.Atan2(-d.X, d.Y), Mathf.Tau);
    }

    public static float RadiusOf(Vector2 p) => (p - Middle).Length();

    /// <summary>The hour (1 to 12) whose number is nearest to an angle.</summary>
    public static int HourAt(float angle)
    {
        int hour = Mathf.RoundToInt(Mathf.PosMod(angle, Mathf.Tau) / (Mathf.Tau / 12)) % 12;
        return hour == 0 ? 12 : hour;
    }

    /// <summary>How far an angle is from an hour's angle, either way.</summary>
    public static float FromHour(float angle, int hour) => Mathf.Abs(Mathf.AngleDifference(HourAngle(hour), angle));

    /// <summary>The hour an angle shows as a float, 0 to 12, for the hands.</summary>
    public static float HourOf(float angle) => Mathf.PosMod(angle, Mathf.Tau) / (Mathf.Tau / 12);

    /// <summary>The way round the ring at an angle, clockwise seen from above.</summary>
    public static Vector2 Clockwise(float angle) => new(-Mathf.Cos(angle), -Mathf.Sin(angle));

    /// <summary>The rotation about Y that turns local +Z towards the direction at an angle from the middle.</summary>
    public static float Yaw(float angle) => -angle;

    /// <summary>The car stands on a pad within this angle of its hour.</summary>
    public const float PadHalfAngle = 13 * Mathf.Pi / 180;

    /// <summary>Whether a point is on the ring, with a little room on each side.</summary>
    public static bool OnRing(Vector2 p) => Mathf.Abs(RadiusOf(p) - RingRadius) <= RingHalf + .8f;

    /// <summary>Whether a point is on the plaza or its way in, or within <paramref name="margin"/> of it.</summary>
    public static bool InPlaza(Vector2 p, float margin = 0) =>
        RadiusOf(p) <= PlazaRadius + margin
        || Mathf.Abs(p.X) <= WayHalf + margin && p.Y >= WayFrom - margin && p.Y <= WayTo;

    // ---- Driving ----

    /// <summary>Below this the car stands (m/s); it must stand for <see cref="StopHold"/> seconds on a pad.</summary>
    public const float StopSpeed = .6f,
        StopHold = .6f;

    /// <summary>A car this far beyond the plaza for a second has left it.</summary>
    public const float LeaveMargin = 4;

    /// <summary>Faster than this the car drives; a stop counts again only after it drove.</summary>
    public const float DriveSpeed = 1.5f;

    /// <summary>The cuckoo calls the hour again after this long without a stop, in the lesson of listening.</summary>
    public const float CallAgain = 16;

    // ---- The lessons ----

    /// <summary>The number of lessons and of stamps of the card.</summary>
    public const int Lessons = 7;

    /// <summary>The stopped clocks by the roads.</summary>
    public const int Clocks = 4;

    /// <summary>How many hours a lesson sets (the round: the numbers passed; the stopped clocks: the clocks).</summary>
    public static int Goal(ClockLessonKind kind) =>
        kind switch
        {
            ClockLessonKind.Round => 12,
            ClockLessonKind.Hand or ClockLessonKind.Read or ClockLessonKind.Listen => 5,
            ClockLessonKind.Stopped => Clocks,
            _ => Day.Length,
        };

    /// <summary>The big day gives its stamp with at most this many mistakes.</summary>
    public const int BigDayMistakes = 2;

    /// <summary>The day of the kitten Tomík, in its order.</summary>
    public static readonly DayScene[] Day =
    {
        new(7, 7, DayActivity.Wake),
        new(8, 8, DayActivity.School),
        new(12, 12, DayActivity.Lunch),
        new(3, 15, DayActivity.Play),
        new(6, 18, DayActivity.Supper),
        new(8, 20, DayActivity.Sleep),
    };

    /// <summary>Whether the pad of a lesson's hour glows gold for its <paramref name="index"/>-th hour.</summary>
    public static bool GoldPad(ClockLessonKind kind, int index) =>
        kind switch
        {
            ClockLessonKind.Hand => index < 2,
            ClockLessonKind.Day => index < 1,
            _ => false,
        };

    /// <summary>
    /// The hours a lesson asks for, drawn by <paramref name="seed"/>: five different hours for setting and reading (none
    /// of them six, where the car comes in), five calls of the cuckoo (three up to seven, then two of eight and more), the
    /// day in its order. The round and the stopped clocks have none here.
    /// </summary>
    public static int[] Targets(ClockLessonKind kind, int seed)
    {
        var random = new Random(seed);
        int[] Drawn(IEnumerable<int> from, int count) => from.OrderBy(_ => random.Next()).Take(count).ToArray();
        var allButSix = Enumerable.Range(1, 12).Where(hour => hour != 6);
        return kind switch
        {
            ClockLessonKind.Hand or ClockLessonKind.Read => Drawn(allButSix, 5),
            ClockLessonKind.Listen => Drawn(Enumerable.Range(1, 7).Where(hour => hour != 6), 3)
                .Concat(Drawn(Enumerable.Range(8, 5), 2))
                .ToArray(),
            ClockLessonKind.Day or ClockLessonKind.BigDay => Day.Select(scene => scene.Hour).ToArray(),
            _ => Array.Empty<int>(),
        };
    }

    /// <summary>The hours the four stopped clocks show, four different ones drawn by <paramref name="seed"/>.</summary>
    public static int[] StoppedHours(int seed)
    {
        var random = new Random(seed * 7919 + 13);
        return Enumerable.Range(1, 12).OrderBy(_ => random.Next()).Take(Clocks).ToArray();
    }

    // ---- The time of the valley ----

    /// <summary>
    /// The second of the valley's day (<see cref="Valley.Weather.Clock"/>) an hour of the whole day falls on: the day
    /// starts at six in the morning, the evening at six in the evening, the night at eight and the dawn at five.
    /// </summary>
    public static float ValleyClock(float hour24)
    {
        float h = Mathf.PosMod(hour24, 24);
        if (h >= 6 && h < 18)
            return (h - 6) * 60;
        if (h >= 18 && h < 20)
            return 720 + (h - 18) * 60;
        if (h >= 5 && h < 6)
            return 1140 + (h - 5) * 60;
        float night = h >= 20 ? h - 20 : h + 4;
        return 840 + night * 300 / 9;
    }

    /// <summary>The hour of the whole day (0 to 24) at a second of the valley's day; the inverse of <see cref="ValleyClock"/>.</summary>
    public static float HourOfValley(float clock)
    {
        float c = Mathf.PosMod(clock, 1200);
        if (c < 720)
            return 6 + c / 60;
        if (c < 840)
            return 18 + (c - 720) / 60;
        if (c < 1140)
            return Mathf.PosMod(20 + (c - 840) * 9 / 300, 24);
        return 5 + (c - 1140) / 60;
    }

    /// <summary>
    /// The hour of the whole day an hour of the dial is: with the sun from six in the morning to five in the afternoon,
    /// with the moon from six in the evening to five in the morning (twelve is noon or midnight).
    /// </summary>
    public static int Hour24(int hour, bool night)
    {
        int h = hour % 12;
        bool morning = h >= 6;
        return night ? (morning ? h + 12 : h) : (morning ? h : h + 12);
    }

    // ---- Coins ----

    /// <summary>A lesson's first stamp pays its coins, the big day's most; a clock set going again pays its own.</summary>
    public const int StampCoins = 10,
        BigDayCoins = 15,
        HourCoins = 3,
        ReplayCoins = 1,
        ClockCoins = 5;

    public static int CoinsOfStamp(ClockLessonKind kind) => kind == ClockLessonKind.BigDay ? BigDayCoins : StampCoins;

    // ---- The stopped clocks by the roads ----

    /// <summary>The clocks stand this far from the plaza at least and at most, this far apart and this far off the road.</summary>
    public const float ClockNearest = 100,
        ClockFarthest = 600,
        ClockSpacing = 80,
        ClockVerge = 5.5f;

    /// <summary>The car takes a clock when it stands this near its post.</summary>
    public const float ClockReach = 7;
}
