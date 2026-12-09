using System;
using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Vehicles;

/// <summary>Geometry shared by the towed trailer and its garage preview. Local -Z points to the hitch.</summary>
internal static class TrailerModel
{
    internal static readonly (string Id, string Name, string Color)[] Paints =
    {
        ("red", "Červený vozík", "c0573e"),
        ("blue", "Modrý vozík", "4f8fc4"),
    };

    internal static string PaintColor(string id) =>
        Array.Find(Paints, paint => paint.Id == id).Color ?? Paints[0].Color;

    internal sealed class Parts
    {
        internal Node3D Bed = null!;
        internal Node3D Load = null!;
        internal readonly Node3D[] Piles = new Node3D[Enum.GetValues<HaulLoad>().Length];
        internal readonly List<Node3D> Wheels = new();
        internal readonly List<MeshInstance3D> Painted = new();
    }

    internal static Parts Build(Node3D root, string color)
    {
        var parts = new Parts();
        foreach (float x in new[] { -.98f, .98f })
        {
            var wheel = new Node3D { Name = x < 0 ? "LeftWheel" : "RightWheel", Position = new(x, .45f, 0) };
            root.AddChild(wheel);
            Art.Cylinder(wheel, Vector3.Zero, .45f, .45f, .26f, "2f3236").RotationDegrees = new(0, 0, 90);
            Art.Cylinder(wheel, Vector3.Zero, .22f, .22f, .28f, "d8d2c4").RotationDegrees = new(0, 0, 90);
            Art.Block(wheel, Vector3.Zero, new(.3f, .08f, .7f), "8d8a83");
            parts.Wheels.Add(wheel);
        }
        Art.Block(root, new(0, .52f, 0), new(1.9f, .1f, .14f), "5a5650");
        Art.Beam(root, new(0, .55f, -.9f), new(0, .5f, -2.55f), .12f, "5a5650");
        Art.Ball(root, new(0, .5f, -2.6f), Vector3.One * .13f, "35332f");
        // The bed tips about its rear edge to pour out the load.
        parts.Bed = new Node3D { Name = "Bed", Position = new(0, .72f, 1.05f) };
        root.AddChild(parts.Bed);
        parts.Painted.Add(Art.Block(parts.Bed, new(0, 0, -1.05f), new(1.75f, .12f, 2.15f), color));
        foreach (float x in new[] { -.85f, .85f })
            parts.Painted.Add(Art.Block(parts.Bed, new(x, .3f, -1.05f), new(.08f, .55f, 2.15f), color));
        parts.Painted.Add(Art.Block(parts.Bed, new(0, .3f, -2.1f), new(1.75f, .55f, .08f), color));
        Art.Block(parts.Bed, new(0, .3f, -.02f), new(1.75f, .5f, .07f), "e2bb8b");
        foreach (float x in new[] { -.86f, .86f })
            Art.Block(parts.Bed, new(x, .6f, -1.05f), new(.1f, .06f, 2.2f), "e2bb8b");
        parts.Load = new Node3D { Name = "TrailerLoad", Position = new(0, .1f, -1.05f) };
        parts.Bed.AddChild(parts.Load);
        var stones = new Node3D { Name = "Stones" };
        string[] greys = { "8f8f8a", "a7a6a0", "77756f" };
        for (int i = 0; i < 10; i++)
        {
            float x = -.55f + (i % 4) * .37f,
                z = -.7f + (i / 4) * .65f,
                size = .26f + (i * 7 % 5) * .03f;
            Art.Ball(stones, new(x, .18f + (i % 3) * .06f, z), new(size, size * .8f, size), greys[i % 3]);
        }
        Art.Ball(stones, new(0, .42f, 0), new(.34f, .26f, .32f), greys[1]);
        parts.Piles[(int)HaulLoad.Stones] = stones;
        parts.Piles[(int)HaulLoad.Soil] = Mound("Soil", "8a6142", "6f4b33");
        parts.Piles[(int)HaulLoad.Sand] = Mound("Sand", "e3c98a", "d6b873");
        parts.Piles[(int)HaulLoad.Logs] = LogStack();
        parts.Piles[(int)HaulLoad.Planks] = PlankBundles();
        parts.Piles[(int)HaulLoad.Bricks] = BrickStacks();
        parts.Piles[(int)HaulLoad.Gravel] = Mound("Gravel", "b9b4a5", "8f8a7d");
        parts.Piles[(int)HaulLoad.Fabric] = FabricRolls();
        parts.Piles[(int)HaulLoad.Capstone] = Capstone();
        parts.Piles[(int)HaulLoad.Flag] = FlagPole();
        parts.Piles[(int)HaulLoad.Glass] = GlassCrates();
        parts.Piles[(int)HaulLoad.Wheat] = Sacks("Wheat", new[] { "e8dcc0", "dccfae", "efe4c8" }, "c9b78e");
        parts.Piles[(int)HaulLoad.Bread] = BreadCrates();
        parts.Piles[(int)HaulLoad.Flour] = Sacks("Flour", new[] { "f6f2ea", "ece6da", "fbf8f2" }, "d8d0c0");
        parts.Piles[(int)HaulLoad.Guest] = GuestBench();
        parts.Piles[(int)HaulLoad.Rails] = RailBundles();
        parts.Piles[(int)HaulLoad.Anchor] = AnchorPile();
        foreach (var pile in parts.Piles)
        {
            pile.Visible = false;
            parts.Load.AddChild(pile);
        }
        return parts;
    }

    /// <summary>Six sacks of wheat or of flour tied at the neck: four below and two on top.</summary>
    private static Node3D Sacks(string name, string[] colors, string neck)
    {
        var sacks = new Node3D { Name = name };
        for (int i = 0; i < 6; i++)
        {
            bool top = i >= 4;
            float x = top ? (i - 4) * .5f - .25f : -.5f + (i % 2) * 1f;
            float z = top ? 0 : i / 2 * .8f - .4f;
            float y = top ? .5f : 0;
            Art.Ball(sacks, new(x, y + .27f, z), new(.4f, .3f, .34f), colors[i % 3]);
            Art.Ball(sacks, new(x, y + .56f, z), new(.14f, .1f, .12f), neck);
            Art.Block(sacks, new(x, y + .47f, z), new(.24f, .03f, .2f), "b8895f");
        }
        return sacks;
    }

    /// <summary>Two baskets of golden loaves on the bed.</summary>
    private static Node3D BreadCrates()
    {
        var crates = new Node3D { Name = "Bread" };
        foreach (float z in new[] { -.45f, .45f })
        {
            Art.Block(crates, new(0, .1f, z), new(1.3f, .16f, .8f), "8d6a46");
            Art.Block(crates, new(0, .24f, z - .38f), new(1.3f, .14f, .05f), "a77a59");
            Art.Block(crates, new(0, .24f, z + .38f), new(1.3f, .14f, .05f), "a77a59");
            for (int i = 0; i < 4; i++)
            {
                float x = -.42f + i * .28f;
                Art.Ball(
                    crates,
                    new(x, .34f, z - (i % 2) * .12f + .06f),
                    new(.17f, .13f, .17f),
                    i % 2 == 0 ? "d9923f" : "c27a2c"
                );
                Art.Ball(crates, new(x, .43f, z - (i % 2) * .12f + .06f), new(.11f, .06f, .11f), "e8b062");
            }
        }
        return crates;
    }

    /// <summary>Two trays of pale-blue tumblers stand on the bed.</summary>
    private static Node3D GlassCrates()
    {
        var crates = new Node3D { Name = "Glass" };
        foreach (float z in new[] { -.45f, .45f })
        {
            Art.Block(crates, new(0, .08f, z), new(1.3f, .1f, .8f), "8d6a46");
            for (int i = 0; i < 6; i++)
            {
                float x = -.42f + i % 3 * .42f,
                    dz = -.18f + i / 3 * .36f;
                Art.Cylinder(crates, new(x, .32f, z + dz), .1f, .13f, .38f, "cfeaf4");
                Art.Cylinder(crates, new(x, .22f, z + dz), .09f, .1f, .18f, "8fd3ea");
            }
        }
        return crates;
    }

    /// <summary>Six logs lie along the bed in a pyramid, with their pale ends towards the back.</summary>
    private static Node3D LogStack()
    {
        var stack = new Node3D { Name = "Logs" };
        string[] browns = { "8a5f3f", "a77a59", "7a4f33" };
        int index = 0;
        for (int row = 0; row < 3; row++)
        for (int i = 0; i < 3 - row; i++)
        {
            float x = (i - (2 - row) / 2f) * .42f;
            Art.Log(stack, new(x, .22f + row * .36f, 0), Vector3.Back, .2f, 1.7f, browns[index++ % 3]);
        }
        return stack;
    }

    /// <summary>Two bundles of boards tied with straps lie along the bed.</summary>
    private static Node3D PlankBundles()
    {
        var pile = new Node3D { Name = "Planks" };
        string[] tones = { "d9b27a", "c99d63", "e0bd88" };
        foreach (float x in new[] { -.4f, .4f })
        {
            for (int i = 0; i < 3; i++)
                Art.Block(pile, new(x, .12f + i * .14f, 0), new(.7f, .12f, 1.8f), tones[i]);
            foreach (float strap in new[] { -.55f, .55f })
                Art.Block(pile, new(x, .27f, strap), new(.74f, .46f, .07f), "6f5a46");
        }
        Art.Block(pile, new(0, .45f, 0), new(.7f, .12f, 1.8f), "d9b27a");
        return pile;
    }

    /// <summary>Steel rails from the forge: two layers of long bars lying along the bed, tied with a strap.</summary>
    /// <summary>The ship's anchor lying on the bed, its stock across and its chain coiled beside it.</summary>
    internal static Node3D AnchorPile()
    {
        var pile = new Node3D { Name = "Anchor" };
        const string iron = "4a5258";
        Art.Block(pile, new(0, .22f, 0), new(.24f, .2f, 1.7f), iron);
        Art.Block(pile, new(0, .22f, -.8f), new(1.4f, .2f, .22f), iron);
        foreach (int side in new[] { -1, 1 })
        {
            var arm = Art.Block(pile, new(side * .42f, .22f, .62f), new(.2f, .18f, .9f), iron);
            arm.RotationDegrees = new Vector3(0, side * 38, 0);
            Art.Block(pile, new(side * .7f, .22f, .32f), new(.36f, .16f, .3f), "3a4046");
        }
        Art.Cylinder(pile, new(0, .24f, -.98f), .2f, .2f, .14f, "6a757c");
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 6;
            Art.Ball(
                pile,
                new(-.55f + Mathf.Cos(a) * .28f, .14f, .4f + Mathf.Sin(a) * .28f),
                new(.16f, .1f, .16f),
                "6a757c"
            );
        }
        return pile;
    }

    private static Node3D RailBundles()
    {
        var pile = new Node3D { Name = "Rails" };
        for (int layer = 0; layer < 3; layer++)
        for (int i = 0; i < 4 - layer; i++)
        {
            float x = (i - (3 - layer) / 2f) * .3f;
            var bar = Art.Block(
                pile,
                new(x, .1f + layer * .17f, 0),
                new(.14f, .13f, 2.05f),
                layer == 1 ? "7d8890" : "6a757c"
            );
            Art.Block(bar, new(0, .55f, 0), new(1.5f, .35f, 1), "8b969d");
        }
        foreach (float strap in new[] { -.6f, .6f })
            Art.Block(pile, new(0, .22f, strap), new(1.3f, .62f, .07f), "3a3530");
        return pile;
    }

    /// <summary>A pallet of bricks with a lighter top row.</summary>
    private static Node3D BrickStacks()
    {
        var pile = new Node3D { Name = "Bricks" };
        foreach (float z in new[] { -.55f, .55f })
        {
            Art.Block(pile, new(0, .08f, z), new(1.4f, .12f, .9f), "a77a59");
            Art.Block(pile, new(0, .36f, z), new(1.25f, .44f, .75f), "c4623f");
            foreach (float band in new[] { .24f, .4f, .54f })
                Art.Block(pile, new(0, band, z), new(1.29f, .03f, .79f), "e0a384");
        }
        return pile;
    }

    /// <summary>Rolls of cloth for the mill's sails.</summary>
    private static Node3D FabricRolls()
    {
        var pile = new Node3D { Name = "Fabric" };
        string[] colors = { "f1e9d6", "e8dcc0", "f4efe0" };
        for (int i = 0; i < 3; i++)
        {
            var roll = Art.Cylinder(pile, new(-.45f + i * .45f, .3f, 0), .22f, .22f, 1.4f, colors[i]);
            roll.RotationDegrees = new(0, 0, 90);
            roll.Rotation = new(Mathf.Pi / 2, 0, 0);
            Art.Cylinder(roll, new(0, .72f, 0), .12f, .12f, .02f, "c9b896");
        }
        return pile;
    }

    /// <summary>The stone tip of the lookout tower.</summary>
    private static Node3D Capstone()
    {
        var pile = new Node3D { Name = "Capstone" };
        Art.Block(pile, new(0, .12f, 0), new(1.1f, .24f, 1.1f), "9d9c95");
        Art.Cylinder(pile, new(0, .72f, 0), .04f, .62f, .95f, "b4b3ab");
        Art.Ball(pile, new(0, 1.2f, 0), new(.1f, .1f, .1f), "dcd9c8");
        return pile;
    }

    /// <summary>A flag on a pole, lying along the bed.</summary>
    private static Node3D FlagPole()
    {
        var pile = new Node3D { Name = "Flag" };
        Art.Log(pile, new(0, .2f, 0), Vector3.Back, .05f, 2, "a77a59");
        Art.Block(pile, new(0, .32f, -.6f), new(.04f, .5f, .9f), "e2563b");
        Art.Block(pile, new(0, .32f, -.6f), new(.045f, .16f, .9f), "fff1b8");
        return pile;
    }

    /// <summary>
    /// The bench that a guest of the castle's feast rides on: a red cushion on a wooden seat, a back at the rear of
    /// the trailer and a garland of little flags along it. The guest's figure is put on it by <see cref="Trailer.SetPassenger"/>.
    /// </summary>
    private static Node3D GuestBench()
    {
        var bench = new Node3D { Name = "Guest" };
        Art.Block(bench, new(0, .2f, .1f), new(1.5f, .14f, .8f), "a8754a");
        Art.Block(bench, new(0, .3f, .1f), new(1.4f, .1f, .7f), "c23b30");
        Art.Block(bench, new(0, .6f, .55f), new(1.5f, .7f, .1f), "a8754a");
        foreach (float x in new[] { -.6f, -.2f, .2f, .6f })
            Art.Block(bench, new(x, .98f, .55f), new(.16f, .16f, .04f), x < 0 ? "f2c14e" : "4f8fb8");
        return bench;
    }

    private static Node3D Mound(string name, string color, string shade)
    {
        var mound = new Node3D { Name = name };
        Art.Block(mound, new(0, .14f, 0), new(1.6f, .26f, 2), color);
        Art.Ball(mound, new(0, .32f, 0), new(.75f, .3f, .9f), color);
        Art.Ball(mound, new(-.35f, .3f, .45f), new(.4f, .18f, .4f), shade);
        Art.Ball(mound, new(.4f, .28f, -.5f), new(.38f, .16f, .38f), shade);
        return mound;
    }

    internal static void Paint(Parts parts, string color)
    {
        foreach (var mesh in parts.Painted)
            mesh.MaterialOverride = Art.Mat(color);
    }
}

/// <summary>
/// A trailer that follows the car's tow hitch along its path. It has no collision of its own; the
/// axle trails the hitch like a real drawbar and keeps to the shared driving surface.
/// </summary>
public partial class Trailer : Node3D
{
    /// <summary>Distance from the car's centre to the drawbar ball; the car's rear bumper ends near 1.65.</summary>
    private const float HitchOffset = 1.7f;
    private const float DrawbarLength = 2.6f;
    private const float MaxHitchAngle = 75 * Mathf.Pi / 180;
    private const float FillTime = .8f;
    private const float RaiseTime = .9f;
    private const float PourTime = .7f;
    private const float LowerTime = .7f;
    private readonly World world;
    private Vehicle car;
    private TrailerModel.Parts parts = null!;
    private CpuParticles3D dust = null!;
    private float fill = 1;
    private float dumpTime = -1;
    private Action? dumped;
    private float bounce;
    private float bounceVelocity;
    private float lastPitch;
    private float shake;
    private string paint = TrailerModel.Paints[0].Id;

    internal HaulLoad? Load { get; private set; }

    private Node3D? passenger;

    /// <summary>The figure of a guest of the castle's feast that rides on the bench, or null.</summary>
    internal Node3D? Passenger => passenger;

    /// <summary>Puts a figure on the guest's bench (it sits facing the car), or takes the one there away with null.</summary>
    internal void SetPassenger(Node3D? figure)
    {
        if (passenger == figure)
            return;
        if (passenger != null)
        {
            passenger.GetParent()?.RemoveChild(passenger);
            passenger.QueueFree();
        }
        passenger = figure;
        if (figure == null || parts == null)
            return;
        figure.Position = new Vector3(0, .32f, .05f);
        figure.Rotation = new Vector3(0, Mathf.Pi, 0);
        figure.Scale = Vector3.One * .5f;
        parts.Piles[(int)HaulLoad.Guest].AddChild(figure);
    }

    private Node3D? cargo;

    /// <summary>
    /// Something on the bed that is not a load of the trailer trips (<see cref="HaulLoad"/>): the waste of the collection
    /// yard (<c>docs/RECYCLING_PLAN.md</c>), which is never saved. Null when there is none.
    /// </summary>
    internal Node3D? Cargo => cargo;

    /// <summary>Puts <paramref name="node"/> on the empty bed, growing as a load does, or empties the bed with null.</summary>
    internal void SetCargo(Node3D? node)
    {
        if (cargo == node)
            return;
        SetLoad(null);
        cargo = node;
        if (node != null)
        {
            if (parts != null)
                parts.Load.AddChild(node);
            fill = 0;
        }
        UpdateLoadFactor();
    }

    private void DropCargo()
    {
        if (cargo == null)
            return;
        cargo.GetParent()?.RemoveChild(cargo);
        cargo.QueueFree();
        cargo = null;
    }

    internal bool Attached => Visible;
    internal bool Dumping => dumpTime >= 0;
    internal string PaintId => paint;

    internal Trailer(World world, Vehicle car)
    {
        this.world = world;
        this.car = car;
        Name = "Trailer";
        Visible = false;
    }

    public override void _Ready()
    {
        parts = TrailerModel.Build(this, TrailerModel.PaintColor(paint));
        // Every load is built in advance and only shown, so the outline covers them all at once.
        Art.Outline(this, .028f);
        dust = new CpuParticles3D
        {
            Name = "SoilDust",
            Emitting = false,
            Amount = 28,
            Lifetime = 1.3f,
            Position = new(0, .9f, .6f),
            Mesh = new SphereMesh
            {
                Radius = .18f,
                Height = .36f,
                RadialSegments = 6,
                Rings = 3,
            },
            Direction = new(0, .4f, 1),
            Spread = 35,
            InitialVelocityMin = .6f,
            InitialVelocityMax = 1.6f,
            Gravity = new(0, .25f, 0),
            ScaleAmountMin = .6f,
            ScaleAmountMax = 1.4f,
            LocalCoords = false,
        };
        dust.MaterialOverride = new StandardMaterial3D
        {
            AlbedoColor = new Color(.62f, .47f, .33f, .45f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        AddChild(dust);
        car.PoseReset += Snap;
        if (cargo != null)
            parts.Load.AddChild(cargo);
        ShowLoad();
    }

    public override void _ExitTree() => car.PoseReset -= Snap;

    /// <summary>The trailer goes with <paramref name="car"/> from now on, hitched behind it if it is hitched.</summary>
    internal void Follow(Vehicle car)
    {
        if (this.car == car)
            return;
        this.car = car;
        if (Visible)
            Snap();
    }

    internal void Attach(bool attached)
    {
        Visible = attached;
        if (attached)
            Snap();
        else
            dust.Emitting = false;
        UpdateLoadFactor();
    }

    internal void SetPaint(string id)
    {
        paint = Array.Exists(TrailerModel.Paints, p => p.Id == id) ? id : TrailerModel.Paints[0].Id;
        if (parts != null)
            TrailerModel.Paint(parts, TrailerModel.PaintColor(paint));
    }

    /// <summary>Changes the load at once, as when restoring a save.</summary>
    internal void SetLoad(HaulLoad? load)
    {
        DropCargo();
        Load = load;
        fill = 1;
        dumpTime = -1;
        dumped = null;
        if (parts != null)
        {
            parts.Bed.Rotation = Vector3.Zero;
            parts.Load.Position = new(0, .1f, -1.05f);
        }
        ShowLoad();
        UpdateLoadFactor();
    }

    /// <summary>Pours a load into the empty bed with a short growing pile.</summary>
    internal void Fill(HaulLoad load)
    {
        SetLoad(load);
        fill = 0;
        ShowLoad();
    }

    /// <summary>Tips the bed and calls <paramref name="onDumped"/> once the load has poured out.</summary>
    internal void Dump(Action onDumped)
    {
        if (Load == null && cargo == null || Dumping)
            return;
        dumpTime = 0;
        dumped = onDumped;
    }

    /// <summary>Places the axle straight behind the hitch, as after a reset or a loaded save.</summary>
    internal void Snap()
    {
        var back = Flat(car.Transform.Basis.Z);
        if (back.LengthSquared() < .001f)
            back = Vector3.Back;
        var hitch = car.Position + back.Normalized() * HitchOffset;
        Place(hitch + back.Normalized() * DrawbarLength, hitch, 0);
    }

    internal void Tick(float delta)
    {
        if (!Visible || parts == null)
            return;
        var back = Flat(car.Transform.Basis.Z).Normalized();
        var hitch = car.Position + back * HitchOffset;
        var trail = Flat(Position - hitch);
        if (trail.LengthSquared() > (DrawbarLength + 4) * (DrawbarLength + 4) || trail.LengthSquared() < .0001f)
        {
            Snap();
            return;
        }
        var direction = trail.Normalized();
        // Limit the hitch angle so reversing cannot fold the trailer into the car.
        float angle = back.SignedAngleTo(direction, Vector3.Up);
        if (Mathf.Abs(angle) > MaxHitchAngle)
            direction = back.Rotated(Vector3.Up, Mathf.Sign(angle) * MaxHitchAngle);
        var previous = Position;
        Place(hitch + direction * DrawbarLength, hitch, delta);
        float rolled = Flat(Position - previous).Length();
        float sign = Flat(Position - previous).Dot(direction) > 0 ? 1 : -1;
        foreach (var wheel in parts.Wheels)
            wheel.RotateX(sign * rolled / .45f);
        AnimateLoad(delta, rolled / Mathf.Max(delta, .0001f));
    }

    private void Place(Vector3 axle, Vector3 hitch, float delta)
    {
        var forward = Flat(hitch - axle);
        if (forward.LengthSquared() < .0001f)
            forward = Vector3.Forward;
        forward = forward.Normalized();
        var right = forward.Cross(Vector3.Up);
        float Height(Vector3 p) => world.DriveSurface(p.X, p.Z);
        axle.Y = Height(axle);
        float pitch = Mathf.Atan((Height(axle + forward * 1.2f) - Height(axle - forward * 1.2f)) / 2.4f);
        float roll = Mathf.Atan((Height(axle + right * .95f) - Height(axle - right * .95f)) / 1.9f);
        Position = axle;
        Rotation = new Vector3(pitch, Mathf.Atan2(-forward.X, -forward.Z), roll);
        if (delta <= 0)
        {
            lastPitch = pitch;
            bounce = bounceVelocity = 0;
            return;
        }
        // Sudden changes of slope set the load bouncing on a soft spring.
        bounceVelocity += (pitch - lastPitch) * 9 - bounce * 140 * delta - bounceVelocity * 9 * delta;
        bounce = Mathf.Clamp(bounce + bounceVelocity * delta, -.09f, .09f);
        lastPitch = pitch;
    }

    private void AnimateLoad(float delta, float speed)
    {
        shake += delta * (14 + speed * 1.5f);
        float rattle = Mathf.Sin(shake) * .012f * Mathf.Min(speed / 8, 1);
        if (fill < 1)
            fill = Mathf.Min(1, fill + delta / FillTime);
        float grown = Mathf.SmoothStep(0, 1, fill);
        parts.Load.Scale = new Vector3(1, Mathf.Max(.05f, grown), 1);
        if (Dumping)
        {
            dumpTime += delta;
            float raise = Mathf.Clamp(dumpTime / RaiseTime, 0, 1);
            float lower = Mathf.Clamp((dumpTime - RaiseTime - PourTime) / LowerTime, 0, 1);
            parts.Bed.Rotation = new Vector3(Mathf.SmoothStep(0, 1, raise - lower) * .85f, 0, 0);
            float pour = Mathf.Clamp((dumpTime - RaiseTime * .6f) / PourTime, 0, 1);
            parts.Load.Position = new Vector3(0, .1f, -1.05f + pour * 1.6f);
            parts.Load.Scale = new Vector3(1, Mathf.Max(.05f, 1 - pour), 1);
            if (pour >= 1 && (Load != null || cargo != null))
            {
                Load = null;
                DropCargo();
                ShowLoad();
                UpdateLoadFactor();
                var callback = dumped;
                dumped = null;
                callback?.Invoke();
            }
            if (dumpTime >= RaiseTime + PourTime + LowerTime)
            {
                dumpTime = -1;
                parts.Bed.Rotation = Vector3.Zero;
                parts.Load.Position = new(0, .1f, -1.05f);
                parts.Load.Scale = Vector3.One;
            }
        }
        else
            parts.Load.Position = new(0, .1f + bounce + rattle, -1.05f);
        dust.Emitting = Load == HaulLoad.Soil && speed > 3 && !Dumping;
    }

    private void ShowLoad()
    {
        if (parts == null)
            return;
        for (int i = 0; i < parts.Piles.Length; i++)
            parts.Piles[i].Visible = Load == (HaulLoad)i;
    }

    private void UpdateLoadFactor() =>
        car.LoadFactor = Visible && (Load != null || cargo != null) ? Settings.LoadedTrailerFactor : 1;

    private static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);
}
