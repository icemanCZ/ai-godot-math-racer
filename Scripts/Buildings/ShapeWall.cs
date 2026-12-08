using System;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The wall with the four holes of the shape yard (<c>docs/SHAPES_PLAN.md</c>), along its right fence like a shape
/// sorter for the youngest, only big: a round, a square, a triangular and an oblong hole, each with its pad in front.
/// A little hedgehog waits at the hole that wants a solid; a solid that fits goes through and is gone, one that does not
/// knocks and comes back. It is a child of the yard and shares its frame.
/// </summary>
internal sealed partial class ShapeWall : Node3D
{
    private readonly Func<float, float, float> floor;
    private readonly Node3D hedgehog;
    private Node3D? pushed;
    private ShapeHole pushedHole;
    private bool fits;
    private float pushTime = -1;

    /// <summary>The hole a little hedgehog waits at, or null.</summary>
    internal ShapeHole? Waiting { get; private set; }

    /// <summary>How many solids went through and how many knocked, for the checks.</summary>
    internal int Through { get; private set; }

    internal int Knocks { get; private set; }

    internal ShapeWall(Func<float, float, float> floor, Node3D solid)
    {
        Name = "HoleWall";
        this.floor = floor;
        const float X = ShapePlans.WallAcross;
        float from = ShapePlans.HoleAt(ShapeHole.Circle).Y - 3.5f,
            to = ShapePlans.HoleAt(ShapeHole.Rectangle).Y + 3.5f;
        // The wall in pieces of a metre, so that it follows the ground; its holes are dark faces on it.
        for (float z = from; z < to; z += 1)
        {
            float base0 = floor(X, z + .5f);
            Art.Block(solid, new(X, base0 + 1.6f, z + .5f), new(.5f, 3.6f, 1), "f2e6c9");
        }
        Art.Block(
            solid,
            new(X, floor(X, (from + to) / 2) + 3.5f, (from + to) / 2),
            new(.8f, .25f, to - from + .4f),
            "c98a4b"
        );
        float mid = (from + to) / 2;
        Obstacles.Box(solid, new(X, floor(X, mid) + 1.6f, mid), new(.6f, 3.6f, to - from));
        foreach (var hole in Enum.GetValues<ShapeHole>())
        {
            var at = ShapePlans.HoleAt(hole);
            var mark = ShapeSolids.Hole(hole);
            mark.Position = new Vector3(X + .27f, floor(X, at.Y) + 1.5f, at.Y);
            AddChild(mark);
        }
        hedgehog = new Node3D { Name = "WaitingHedgehog", Visible = false };
        AddChild(hedgehog);
        var animal = RescueModels.Animal(hedgehog, RescueAnimal.Hedgehog, .7f);
        animal.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
    }

    /// <summary>A little hedgehog waits at a hole, or none.</summary>
    internal void Wait(ShapeHole? hole)
    {
        Waiting = hole;
        hedgehog.Visible = hole != null;
        if (hole is not { } h)
            return;
        var at = ShapePlans.HoleAt(h) + new Vector2(1.4f, 1.8f);
        hedgehog.Position = new Vector3(at.X, floor(at.X, at.Y), at.Y);
    }

    /// <summary>A solid is pushed at a hole: through it when it fits, back with a knock when it does not.</summary>
    internal void Push(ShapeHole hole, ShapePiece piece, bool goesThrough)
    {
        Clear();
        pushed = ShapeSolids.Piece(piece, .75f);
        AddChild(pushed);
        Art.Outline(pushed, .02f);
        pushedHole = hole;
        fits = goesThrough;
        pushTime = 0;
        if (goesThrough)
            Through++;
        else
            Knocks++;
    }

    private void Clear()
    {
        if (pushed == null)
            return;
        RemoveChild(pushed);
        pushed.QueueFree();
        pushed = null;
        pushTime = -1;
    }

    internal void Tick(float delta)
    {
        if (pushed == null)
            return;
        pushTime += delta;
        var at = ShapePlans.HoleAt(pushedHole);
        float y = floor(at.X, at.Y) + 1.5f - ShapePlans.Unit * .35f;
        float start = ShapePlans.WallAcross + 4;
        float x;
        if (fits)
            x = Mathf.Lerp(start, ShapePlans.WallAcross - 1.5f, Mathf.Clamp(pushTime / 1.2f, 0, 1));
        else
        {
            // Up to the wall, a bump, and back.
            float t = pushTime / .7f;
            x =
                t < 1
                    ? Mathf.Lerp(start, ShapePlans.WallAcross + 1, t)
                    : Mathf.Lerp(ShapePlans.WallAcross + 1, start, t - 1);
        }
        pushed.Position = new Vector3(x, y, at.Y);
        if (pushTime > (fits ? 1.3f : 1.5f))
            Clear();
    }
}
