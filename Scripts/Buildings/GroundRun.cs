using System;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// Long things of a yard laid along the ground in pieces, each piece sloping with the ground from one end to the other:
/// the rails of a fence from each post to the next, a long box of flowers, a long roof. Laid as one level piece at the
/// height of the ground under its middle, such a thing stuck into the ground at one end and hung in the air at the
/// other wherever the yard lies on a slope.
/// </summary>
internal static class GroundRun
{
    /// <summary>
    /// Boxes at <paramref name="heights"/> over the ground, <paramref name="size"/> wide and high, from
    /// <paramref name="from"/> to <paramref name="to"/> of a yard's frame in <paramref name="pieces"/>, and, when
    /// <paramref name="wall"/> is given, a wall that thick and high under each piece that the car meets;
    /// <paramref name="at"/> puts a point of the frame on the ground, lifted.
    /// </summary>
    internal static void Boxes(
        Node3D solid,
        Func<Vector2, float, Vector3> at,
        Vector2 from,
        Vector2 to,
        int pieces,
        float[] heights,
        Vector2 size,
        string color,
        Vector2? wall
    )
    {
        for (int i = 0; i < pieces; i++)
        {
            var a = at(from.Lerp(to, i / (float)pieces), 0);
            var b = at(from.Lerp(to, (i + 1) / (float)pieces), 0);
            var along = b - a;
            var turn = Basis.LookingAt(along.Normalized(), Vector3.Up);
            var middle = (a + b) / 2;
            var box = new Vector3(size.X, size.Y, along.Length() + .05f);
            foreach (float h in heights)
            {
                var piece = Art.Block(solid, middle + Vector3.Up * h, box, color);
                piece.Quaternion = turn.GetRotationQuaternion();
            }
            if (wall is { } w)
                Obstacles.Box(solid, middle + Vector3.Up * w.Y / 2, new Vector3(w.X, w.Y, along.Length()), turn);
        }
    }
}
