using System;
using System.Collections.Generic;
using Godot;

namespace MathRacer.Buildings;

/// <summary>The lessons of the ants' card for two (<c>docs/DUO_PLAN.md</c>), in their order; the free play comes after.</summary>
public enum DuoLessonKind
{
    /// <summary>Both cars stop on the lit leaves at the same time.</summary>
    Together,

    /// <summary>Both cars stop on the same number, each in its own grid.</summary>
    Same,

    /// <summary>The two numbers make 2 to 5 together.</summary>
    Five,

    /// <summary>The two numbers make 6 to 10 together.</summary>
    Ten,

    /// <summary>Tak has so many more than Tik (or fewer, or the same).</summary>
    More,

    /// <summary>A long log on both cars to the ants' store.</summary>
    Log,

    /// <summary>After the full card: the board adds up whatever the cars stand on.</summary>
    Free,
}

/// <summary>
/// A round of a lesson: the number of the lit leaves (<see cref="DuoLessonKind.Together"/>), the number both stop on
/// (<see cref="DuoLessonKind.Same"/>), the sum (<see cref="DuoLessonKind.Five"/>, <see cref="DuoLessonKind.Ten"/>) or how
/// many more Tak has than Tik (<see cref="DuoLessonKind.More"/>, negative when Tik has more).
/// </summary>
public readonly record struct DuoTask(int Target);

/// <summary>
/// The plan of the ants' meadow for two (<c>docs/DUO_PLAN.md</c>) in the frame of its site (X across, +X on the left
/// seen from the gate; Z along, from the road inward): the fence, the two grids of numbered leaves, the board, the
/// anthill and the pile of logs; and the numbers of the lessons, the rounds they draw and the coins they give. The first
/// car of the game for two is Tik and stops on the left grid; the second is Tak and stops on the right one.
/// </summary>
internal static class DuoPlans
{
    /// <summary>The stamps of the card: five lessons with numbers and the log.</summary>
    public const int Lessons = 6;

    /// <summary>The numbers of a grid, 0 to <see cref="Numbers"/> - 1.</summary>
    public const int Numbers = 11;

    /// <summary>Coins for a round right at the first try, and for a lesson's first stamp.</summary>
    public const int RoundCoins = 2,
        StampCoins = 10;

    /// <summary>How many logs the last lesson carries to the store.</summary>
    public const int Logs = 3;

    public const float FenceAcross = 22,
        FenceNear = 6,
        FenceFar = 52,
        GateHalf = 7;

    public const float ZoneAlongMin = 2,
        ZoneAlongMax = FenceFar + 3,
        ZoneAcross = FenceAcross + 2.5f;

    /// <summary>The radius of a leaf, and how near its middle a car stands on it.</summary>
    public const float LeafRadius = 1.9f,
        OnLeaf = 2.2f;

    /// <summary>The columns of a grid from the gate's left to its right, and its rows from the gate inward.</summary>
    private static readonly float[] Columns = { 16, 11, 6 };
    private static readonly float[] Rows = { 13, 18, 23, 28 };

    /// <summary>Where the ants stand, the board between the grids, the anthill and the pile of logs.</summary>
    public static readonly Vector2 AntsSpot = new(0, 39),
        BoardSpot = new(0, 34),
        Anthill = new(0, 46.5f),
        LogPile = new(0, 18),
        PetSpot = new(2.8f, 39.5f),
        SecondPetSpot = new(-2.8f, 39.5f);

    public const float AnthillRadius = 4.5f;

    /// <summary>Where the two cars are set at the gate when a lesson begins: Tik on the left, Tak on the right.</summary>
    public static readonly Vector2 TikStart = new(3.5f, 8),
        TakStart = new(-3.5f, 8),
        StartDirection = new(0, 1);

    /// <summary>How near the log both cars stand to load it, and how near the store the log is laid down.</summary>
    public const float LoadReach = 9,
        StoreReach = 11;

    /// <summary>How far apart the cars carry the log, and how far after <see cref="WideAfter"/> drops.</summary>
    public const float LogMin = 5,
        LogMax = 14,
        WideMin = 4,
        WideMax = 18;

    public const int WideAfter = 3;

    /// <summary>The store of the ants is found along the road this far from the gate (m).</summary>
    public static readonly float[] StoreDistances = { 150, 130, 170, 110, 190, 90, 210, 70 };

    /// <summary>How long a car stands still before its stop counts (s), and how slow is still (m/s).</summary>
    public const float StandTime = .5f,
        StillSpeed = 1.2f;

    /// <summary>The colours of Tik's grid and car marks (blue) and of Tak's (orange), and the red of the game for two.</summary>
    public const string TikColor = "3f86e0",
        TakColor = "f09a2c",
        Red = "ff3b30";

    /// <summary>The middle of a leaf of a grid (<paramref name="tik"/>: the left one, of the first car).</summary>
    public static Vector2 Leaf(bool tik, int number)
    {
        float across = Columns[number % 3];
        return new Vector2(tik ? across : -across, Rows[number / 3]);
    }

    /// <summary>The number of the leaf of a grid a point of the frame is on, or null.</summary>
    public static int? LeafAt(bool tik, Vector2 p)
    {
        for (int n = 0; n < Numbers; n++)
            if (p.DistanceTo(Leaf(tik, n)) <= OnLeaf)
                return n;
        return null;
    }

    /// <summary>Whether a point of the frame is inside the fence, or <paramref name="margin"/> metres round it.</summary>
    public static bool InMeadow(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= FenceAcross + margin && p.Y >= FenceNear - margin && p.Y <= FenceFar + margin;

    /// <summary>How many rounds a lesson has (the log: logs); the free play has no end.</summary>
    public static int Goal(DuoLessonKind kind) =>
        kind switch
        {
            DuoLessonKind.Together => 5,
            DuoLessonKind.Log => Logs,
            DuoLessonKind.Free => 0,
            _ => 6,
        };

    /// <summary>
    /// The rounds of a lesson drawn by <paramref name="seed"/>: never the same target twice in a row, and the sums and
    /// the differences each once before any comes again.
    /// </summary>
    public static IReadOnlyList<DuoTask> Tasks(DuoLessonKind kind, int seed)
    {
        var random = new Random(seed);
        int[] pool = kind switch
        {
            DuoLessonKind.Together => Range(1, 10),
            DuoLessonKind.Same => Range(1, 10),
            DuoLessonKind.Five => Range(2, 5),
            DuoLessonKind.Ten => Range(6, 10),
            DuoLessonKind.More => new[] { 0, 1, 2, 3, -1, -2 },
            _ => Array.Empty<int>(),
        };
        var tasks = new List<DuoTask>();
        if (pool.Length == 0)
            return tasks;
        var bag = new List<int>();
        int last = int.MinValue;
        while (tasks.Count < Goal(kind))
        {
            if (bag.Count == 0)
                bag.AddRange(pool);
            int index = random.Next(bag.Count);
            if (bag[index] == last && bag.Count > 1)
                index = (index + 1) % bag.Count;
            last = bag[index];
            bag.RemoveAt(index);
            tasks.Add(new DuoTask(last));
        }
        return tasks;
    }

    private static int[] Range(int from, int to)
    {
        var numbers = new int[to - from + 1];
        for (int i = 0; i < numbers.Length; i++)
            numbers[i] = from + i;
        return numbers;
    }

    /// <summary>The dots of a number as a child counts them: up to five in a row, then a second row.</summary>
    public static string Dots(int number) =>
        number <= 0 ? "·"
        : number <= 5 ? new string('●', number)
        : new string('●', 5) + "\n" + new string('●', number - 5);
}
