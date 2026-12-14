using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>
/// The rules of time of the wheel of the year (<c>docs/SEASONS_PLAN.md</c>), without a scene: which season comes after
/// and before another, which way round the ring the year goes and when a car went through one of its gates, the days of
/// the week as a wheel of their own (tomorrow, yesterday, how many days until), and whether looks of the tree are in the
/// year's order. The angles are those of <see cref="SeasonsPlans.AngleOf(Vector2)"/>, clockwise seen from above.
/// </summary>
internal static class Calendar
{
    public static int Tomorrow(int day) => (day + 1) % SeasonsPlans.Days;

    public static int Yesterday(int day) => (day + SeasonsPlans.Days - 1) % SeasonsPlans.Days;

    /// <summary>How many days on from <paramref name="from"/> to <paramref name="to"/>, 1 to 7 (a week to itself).</summary>
    public static int DaysUntil(int from, int to)
    {
        int days = ((to - from) % SeasonsPlans.Days + SeasonsPlans.Days) % SeasonsPlans.Days;
        return days == 0 ? SeasonsPlans.Days : days;
    }

    /// <summary>
    /// Whether a car that moved from <paramref name="before"/> to <paramref name="after"/> went through a gate of the year:
    /// +1 with the year (clockwise, into the next season), −1 against it, 0 not at all. Only a car on the ring counts; the
    /// gate it went through is the gate after <paramref name="season"/>.
    /// </summary>
    public static int Crossed(Vector2 before, Vector2 after, out Season season)
    {
        season = Season.Spring;
        float r0 = before.DistanceTo(SeasonsPlans.Middle),
            r1 = after.DistanceTo(SeasonsPlans.Middle);
        float inner = SeasonsPlans.GardenOuter - 3,
            outer = SeasonsPlans.RingOuter + 2;
        if (r0 < inner || r1 < inner || r0 > outer || r1 > outer)
            return 0;
        var from = SeasonsPlans.SeasonAt(SeasonsPlans.AngleOf(before));
        var to = SeasonsPlans.SeasonAt(SeasonsPlans.AngleOf(after));
        if (from == to)
            return 0;
        if (to == SeasonsPlans.After(from))
        {
            season = from;
            return 1;
        }
        if (to == SeasonsPlans.Before(from))
        {
            season = to;
            return -1;
        }
        return 0;
    }

    /// <summary>Whether a direction of the frame at a point goes round the middle with the year (clockwise).</summary>
    public static bool WithTheYear(Vector2 at, Vector2 direction) =>
        direction.Dot(SeasonsPlans.Clockwise(SeasonsPlans.AngleOf(at))) > 0;

    /// <summary>Whether the looks tapped so far are the start of the year's order, spring first.</summary>
    public static bool InOrder(IReadOnlyList<Season> tapped)
    {
        for (int i = 0; i < tapped.Count; i++)
            if (tapped[i] != (Season)i)
                return false;
        return true;
    }

    /// <summary>
    /// The direction a world vector has in a site's frame, given its across (+X) and inward (+Y) directions: the same
    /// sum the sites use (<c>Local</c>) read back.
    /// </summary>
    public static Vector2 ToFrame(Vector3 across, Vector3 inward, Vector3 world) =>
        new(world.X * across.X + world.Z * across.Z, world.X * inward.X + world.Z * inward.Z);
}
