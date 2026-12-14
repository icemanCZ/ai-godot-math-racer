using Godot;
using MathRacer.Buildings;
using MathRacer.Graphics;

namespace MathRacer.Vehicles;

/// <summary>
/// The two flags of the dance meadow (<c>docs/DANCE_PLAN.md</c>) on the car while a lesson is under way: a red one with a
/// heart on the car's left side and a yellow one with a pencil on its right side, the hand that holds the pencil, so the
/// child sees from the camera behind the car which side is which. A flag that the dancer names waves (<see cref="Wave"/>).
/// Every model of the garage wears them beside whatever is widest on it, worked out from its visible parts.
/// </summary>
internal sealed partial class DanceFlags : Node3D
{
    private Node3D car;
    private readonly Node3D heart = new() { Name = "HeartFlag" };
    private readonly Node3D pencil = new() { Name = "PencilFlag" };
    private readonly Node3D heartCloth = new() { Name = "HeartCloth" };
    private readonly Node3D pencilCloth = new() { Name = "PencilCloth" };
    private float time;
    private float fit;
    private float waving;
    private DanceSide waved;

    /// <summary>Whether the flags are on the car.</summary>
    internal bool Shown => Visible;

    /// <summary>The side of the flag that waves now, for the checks.</summary>
    internal DanceSide Waving => waving > 0 ? waved : DanceSide.None;

    internal DanceFlags(Node3D car)
    {
        this.car = car;
        Name = "DanceFlags";
        Visible = false;
        Build(heart, heartCloth, DanceModels.Heart, DanceModels.HeartSign(.55f));
        Build(pencil, pencilCloth, DanceModels.Pencil, DanceModels.PencilSign(.5f));
    }

    private void Build(Node3D pole, Node3D cloth, string color, Node3D sign)
    {
        AddChild(pole);
        Art.Cylinder(pole, new Vector3(0, .6f, 0), .025f, .025f, 1.2f, "d9d6cf");
        cloth.Position = new Vector3(0, 1.0f, 0);
        pole.AddChild(cloth);
        // The cloth flies backward (+Z of the car, which drives along −Z).
        Art.Block(cloth, new Vector3(0, 0, .3f), new Vector3(.03f, .42f, .6f), color);
        sign.Position = new Vector3(0, 0, .3f);
        sign.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
        cloth.AddChild(sign);
        var back = (Node3D)sign.Duplicate();
        back.Rotation = new Vector3(0, -Mathf.Pi / 2, 0);
        cloth.AddChild(back);
    }

    internal void Show(bool shown)
    {
        Visible = shown;
        fit = 1;
        if (shown)
            Fit();
        if (!shown)
            waving = 0;
    }

    /// <summary>The flag of a side waves for a few seconds.</summary>
    internal void Wave(DanceSide side)
    {
        waved = side;
        waving = side == DanceSide.None ? 0 : 3;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        float dt = (float)delta;
        time += dt;
        waving = Mathf.Max(0, waving - dt);
        float flutter = Mathf.Sin(time * 7) * .12f;
        float wave = Mathf.Sin(time * 14) * .6f;
        heartCloth.Rotation = new Vector3(0, flutter + (Waving == DanceSide.Heart ? wave : 0), 0);
        pencilCloth.Rotation = new Vector3(0, -flutter + (Waving == DanceSide.Pencil ? wave : 0), 0);
        float lift = Mathf.Abs(Mathf.Sin(time * 9)) * .25f;
        heart.Scale = Vector3.One * (Waving == DanceSide.Heart ? 1.25f + lift : 1);
        pencil.Scale = Vector3.One * (Waving == DanceSide.Pencil ? 1.25f + lift : 1);
        fit -= dt;
        if (fit <= 0)
        {
            fit = 1;
            Fit();
        }
    }

    /// <summary>The flags go over to <paramref name="other"/>, the car of the game for two that took the lead.</summary>
    internal void Follow(Node3D other)
    {
        if (car == other)
            return;
        car = other;
        Reparent(other, false);
        Fit();
    }

    /// <summary>Sets the poles at the widest visible part of the car, a little behind its middle.</summary>
    private void Fit()
    {
        float side = .9f,
            top = .8f;
        var inverse = car.GlobalTransform.AffineInverse();
        foreach (var node in car.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            if (
                node is not MeshInstance3D mesh
                || mesh is WheelTracks
                || !mesh.IsVisibleInTree()
                || IsAncestorOf(mesh)
                || mesh.Mesh == null
            )
                continue;
            var box = mesh.Mesh.GetAabb();
            var local = inverse * mesh.GlobalTransform;
            for (int corner = 0; corner < 8; corner++)
            {
                var p = local * box.GetEndpoint(corner);
                if (Mathf.Abs(p.X) > 2.5f || Mathf.Abs(p.Z) > 4)
                    continue;
                side = Mathf.Max(side, Mathf.Abs(p.X));
                top = Mathf.Max(top, p.Y);
            }
        }
        // The car's left is −X (it looks along −Z): the heart there, the pencil on +X.
        heart.Position = new Vector3(-side - .05f, top * .5f, .4f);
        pencil.Position = new Vector3(side + .05f, top * .5f, .4f);
    }
}
