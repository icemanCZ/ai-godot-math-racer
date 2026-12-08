using System;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The ramp of the shape yard (<c>docs/SHAPES_PLAN.md</c>) along its right fence: a platform at the top where the giraffe
/// sets a solid down, a slope, a lane with low rails and ten skittles at its end. A solid let go rolls straight down and
/// knocks skittles over (a ball or a cylinder on its side), rolls round in a circle off the ramp (a cone) or slides a
/// little and stands (any other); the skittles stand up again a little later. It is a child of the yard and shares its
/// frame; nothing here is physics, so a roll always ends the same.
/// </summary>
internal sealed partial class ShapeRamp : Node3D
{
    private readonly Func<float, float, float> floor;
    private readonly Node3D[] skittles = new Node3D[ShapePlans.Skittles];
    private readonly Vector3[] standing = new Vector3[ShapePlans.Skittles];
    private Node3D? rolling;
    private ShapeSolid rollingSolid;
    private float rollTime = -1;
    private int knock;
    private float down = -1;

    /// <summary>How many solids were let go, for the checks.</summary>
    internal int Rolls { get; private set; }

    /// <summary>How many skittles lie now.</summary>
    internal int Lying { get; private set; }

    /// <summary>Says a sound; the yard passes it on.</summary>
    internal Action<ShapeSound>? Sounded { get; set; }

    /// <param name="floor">The height of the ground at a point of the yard's frame, above the yard's node.</param>
    /// <param name="solid">Where the parts that get an outline go.</param>
    internal ShapeRamp(Func<float, float, float> floor, Node3D solid)
    {
        Name = "Ramp";
        this.floor = floor;
        const float X = ShapePlans.RampAcross;
        float top = floor(X, ShapePlans.RampTop) + ShapePlans.RampHeight;
        float bottom = floor(X, ShapePlans.RampBottom);
        // The platform at the top on four legs, and the slope down from it.
        Art.Block(solid, new(X, top - .1f, ShapePlans.RampTop - 1.3f), new(2.6f, .2f, 2.6f), "c98a4b");
        foreach (int sx in new[] { -1, 1 })
        foreach (float z in new[] { ShapePlans.RampTop - 2.4f, ShapePlans.RampTop - .2f })
        {
            float h = top - floor(X + sx, z);
            Art.Block(solid, new(X + sx * 1.1f, top - h / 2, z), new(.2f, h, .2f), "8a5a32");
        }
        var slope = new Vector3(0, bottom - top, ShapePlans.RampBottom - ShapePlans.RampTop);
        var plank = Art.Block(
            solid,
            new(X, (top + bottom) / 2, (ShapePlans.RampTop + ShapePlans.RampBottom) / 2),
            new(2.6f, .2f, slope.Length()),
            "e2a35e"
        );
        plank.Rotation = new Vector3(Mathf.Atan2(-slope.Y, slope.Z), 0, 0);
        // The lane with its two low rails, to the skittles.
        for (float z = ShapePlans.RampBottom; z < ShapePlans.SkittlesAt.Y + 2.5f; z += 2)
        {
            foreach (int side in new[] { -1, 1 })
                Art.Block(
                    solid,
                    new(X + side * 1.35f, floor(X + side * 1.35f, z + 1) + .15f, z + 1),
                    new(.15f, .3f, 2),
                    "8a5a32"
                );
            Art.Block(this, new(X, floor(X, z + 1) + .04f, z + 1), new(2.5f, .06f, 2), "e8d3a8");
        }
        // Ten skittles in a triangle, the point towards the ramp.
        int i = 0;
        for (int row = 0; row < 4; row++)
        for (int k = 0; k <= row; k++)
        {
            float x = X + (k - row / 2f) * .6f;
            float z = ShapePlans.SkittlesAt.Y + row * .6f;
            var skittle = ShapeSolids.Skittle();
            standing[i] = new Vector3(x, floor(x, z) + .06f, z);
            skittle.Position = standing[i];
            AddChild(skittle);
            skittles[i++] = skittle;
        }
    }

    /// <summary>The height of the platform at the top of the ramp.</summary>
    private float Top => floor(ShapePlans.RampAcross, ShapePlans.RampTop) + ShapePlans.RampHeight;

    /// <summary>Whether a solid is on its way down now.</summary>
    internal bool Busy => rolling != null;

    /// <summary>A solid set down on the platform and let go; <paramref name="knocked"/> skittles fall if it gets there.</summary>
    internal void Roll(ShapePiece piece, int knocked)
    {
        Clear();
        Stand();
        rolling = ShapeSolids.Piece(piece);
        rollingSolid = piece.Solid;
        AddChild(rolling);
        Art.Outline(rolling, .02f);
        knock = knocked;
        rollTime = 0;
        Rolls++;
        Place(0);
        if (ShapePlans.Rolls(piece.Solid))
            Sounded?.Invoke(ShapeSound.Roll);
    }

    private void Clear()
    {
        if (rolling == null)
            return;
        RemoveChild(rolling);
        rolling.QueueFree();
        rolling = null;
        rollTime = -1;
    }

    private void Stand()
    {
        for (int i = 0; i < skittles.Length; i++)
        {
            skittles[i].Position = standing[i];
            skittles[i].Rotation = Vector3.Zero;
        }
        Lying = 0;
        down = -1;
    }

    internal void Tick(float delta)
    {
        if (down >= 0)
        {
            down += delta;
            for (int i = 0; i < Lying; i++)
            {
                float t = Mathf.Clamp(down * 3 - i * .15f, 0, 1);
                float side = (i % 3 - 1) * .5f;
                skittles[i].Rotation = new Vector3(t * Mathf.Pi / 2, side, 0);
                skittles[i].Position = standing[i] + new Vector3(side * t * .3f, .15f * t, .4f * t);
            }
            if (down > 5)
                Stand();
        }
        if (rolling == null)
            return;
        rollTime += delta;
        Place(rollTime);
    }

    /// <summary>Where the solid let go is <paramref name="t"/> seconds after.</summary>
    private void Place(float t)
    {
        if (rolling == null)
            return;
        const float X = ShapePlans.RampAcross;
        float r = ShapePlans.Unit / 2;
        float topZ = ShapePlans.RampTop - 1.3f;
        float hold = .6f;
        if (t < hold)
        {
            rolling.Position = new Vector3(X, Top, topZ);
            rolling.Rotation = rollingSolid == ShapeSolid.Cylinder ? new Vector3(0, 0, Mathf.Pi / 2) : Vector3.Zero;
            if (rollingSolid == ShapeSolid.Cylinder)
                rolling.Position += Vector3.Up * r;
            return;
        }
        float s = t - hold;
        if (!ShapePlans.Rolls(rollingSolid))
        {
            // It slides a little way onto the slope and stands; then it is taken away.
            float slide = Mathf.Min(s, .8f) * 1.2f;
            float z = topZ + 1.3f + slide;
            rolling.Position = new Vector3(
                X,
                Mathf.Lerp(
                    Top,
                    floor(X, ShapePlans.RampBottom),
                    (z - ShapePlans.RampTop) / (ShapePlans.RampBottom - ShapePlans.RampTop)
                ),
                z
            );
            if (s > 3)
                Clear();
            return;
        }
        // Down the slope, faster and faster, then along the lane.
        float slopeLength = ShapePlans.RampBottom - topZ;
        float along = Mathf.Min(slopeLength, 2.6f * s * s);
        float onSlope = Mathf.Sqrt(slopeLength / 2.6f);
        if (along >= slopeLength)
            along = slopeLength + (s - onSlope) * 7;
        float zNow = topZ + along;
        float y =
            zNow <= ShapePlans.RampBottom
                ? Mathf.Lerp(Top, floor(X, ShapePlans.RampBottom), Mathf.Clamp((zNow - topZ) / slopeLength, 0, 1))
                : floor(X, zNow);
        float spin = along / r;
        if (rollingSolid == ShapeSolid.Cone)
        {
            // A cone rolls round its point: off the lane in a circle, and lies still.
            float a = Mathf.Min(along, 9) / 2.2f;
            var c = new Vector3(X + 2.2f, 0, topZ + 3);
            var p = c + new Vector3(-Mathf.Cos(a) * 2.2f, 0, Mathf.Sin(a) * 2.2f);
            rolling.Position = new Vector3(p.X, floor(p.X, p.Z) + r * .8f, p.Z);
            rolling.Rotation = new Vector3(0, -a, Mathf.Pi / 2 - .35f);
            if (along > 12)
                Clear();
            return;
        }
        rolling.Position = new Vector3(X, y + (rollingSolid == ShapeSolid.Cylinder ? r : 0), zNow);
        rolling.Rotation =
            rollingSolid == ShapeSolid.Cylinder ? new Vector3(spin, 0, Mathf.Pi / 2) : new Vector3(spin, 0, 0);
        if (zNow >= ShapePlans.SkittlesAt.Y - .4f && down < 0)
        {
            Lying = Math.Clamp(knock, 0, skittles.Length);
            down = 0;
            if (Lying > 0)
                Sounded?.Invoke(ShapeSound.Crash);
        }
        if (zNow > ShapePlans.SkittlesAt.Y + 4)
            Clear();
    }
}
