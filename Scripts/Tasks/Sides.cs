using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>How a walk of the pup over the floor ended.</summary>
internal enum DanceWalkEnd
{
    /// <summary>Every card was walked and the pup stands on a tile.</summary>
    Walked,

    /// <summary>A card would have walked the pup into a flower pot.</summary>
    Pot,

    /// <summary>A card would have walked the pup off the floor.</summary>
    Edge,
}

/// <summary>The walk of the pup: the tiles it stood on and the facing on each, and how it ended.</summary>
internal sealed record DanceWalk(IReadOnlyList<(int Tile, int Facing)> Path, DanceWalkEnd End)
{
    /// <summary>The tile the pup stands on at the end.</summary>
    public int Last => Path[^1].Tile;
}

/// <summary>
/// Left and right as the dance meadow judges them (<c>docs/DANCE_PLAN.md</c>), without scene nodes: never by the screen
/// or by the frame of the yard as drawn, but from the one who moves or stands there. The heart is the left and the pencil
/// the right. The frame of a site is mirrored as seen from above (<c>docs/LESSONS.md</c>): its +X is the left of one who
/// faces +Y, so a point lies to the left of a way when the cross product of the way and the point is negative.
/// </summary>
internal static class Sides
{
    /// <summary>The side of a point (seen from where one is) for one who looks along <paramref name="forward"/>, in the frame.</summary>
    internal static DanceSide SideOf(Vector2 forward, Vector2 toPoint)
    {
        float cross = forward.X * toPoint.Y - forward.Y * toPoint.X;
        return cross < 0 ? DanceSide.Heart
            : cross > 0 ? DanceSide.Pencil
            : DanceSide.None;
    }

    /// <summary>The left of one who looks along <paramref name="forward"/> in the world: <c>Up × forward</c>.</summary>
    internal static Vector3 LeftInWorld(Vector3 forward) => Vector3.Up.Cross(forward with { Y = 0 }).Normalized();

    /// <summary>The facing after a card: one to the heart side turns left, one to the pencil side right.</summary>
    internal static int Turn(int facing, DanceCard card) =>
        card switch
        {
            DanceCard.Heart => (facing + 3) % 4,
            DanceCard.Pencil => (facing + 1) % 4,
            _ => facing,
        };

    /// <summary>The facing of a side for one who looks along <paramref name="facing"/>.</summary>
    internal static int FacingOfSide(int facing, DanceSide side) =>
        Turn(facing, side == DanceSide.Heart ? DanceCard.Heart : DanceCard.Pencil);

    /// <summary>The tile beside <paramref name="tile"/> on a side of one who stands there facing <paramref name="facing"/>.</summary>
    internal static int Beside(int tile, int facing, DanceSide side) =>
        DancePlans.Next(tile, FacingOfSide(facing, side));

    /// <summary>
    /// The card a way of the car was: <paramref name="way"/> compared with the direction it danced in before; null when
    /// it turned back.
    /// </summary>
    internal static DanceCard? CardOf(Vector2 before, Vector2 way)
    {
        if (before.LengthSquared() < 1e-6f || way.LengthSquared() < 1e-6f)
            return null;
        float angle = Mathf.Abs(before.AngleTo(way));
        if (angle > DancePlans.StepBack)
            return null;
        if (angle < DancePlans.StepTurn)
            return DanceCard.Forward;
        return SideOf(before, way) == DanceSide.Heart ? DanceCard.Heart : DanceCard.Pencil;
    }

    /// <summary>The seat (0–4 from the left) of the guest counted <paramref name="ordinal"/> (1–5) from a side.</summary>
    internal static int SeatOf(int ordinal, bool fromLeft) =>
        fromLeft ? ordinal - 1 : DancePlans.Seats - ordinal;

    /// <summary>
    /// The pup walks a strip of cards: each card one tile straight on, to its heart side or to its pencil side, from where
    /// it stands. It stops before a pot or the edge.
    /// </summary>
    internal static DanceWalk Walk(int start, int facing, IEnumerable<DanceCard> cards, ICollection<int> pots)
    {
        var path = new List<(int, int)> { (start, facing) };
        int tile = start;
        foreach (var card in cards)
        {
            facing = Turn(facing, card);
            int next = DancePlans.Next(tile, facing);
            if (next < 0)
                return new DanceWalk(path, DanceWalkEnd.Edge);
            if (pots.Contains(next))
                return new DanceWalk(path, DanceWalkEnd.Pot);
            tile = next;
            path.Add((tile, facing));
        }
        return new DanceWalk(path, DanceWalkEnd.Walked);
    }

    /// <summary>The way of a strip of dance steps from a start: every tile it passes, the start first.</summary>
    internal static int[] Way(int start, int facing, IEnumerable<DanceCard> cards)
    {
        var tiles = new List<int> { start };
        int tile = start;
        foreach (var card in cards)
        {
            facing = Turn(facing, card);
            tile = DancePlans.Next(tile, facing);
            tiles.Add(tile);
        }
        return tiles.ToArray();
    }
}
