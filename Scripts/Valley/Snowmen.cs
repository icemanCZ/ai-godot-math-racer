using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Foundation;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// A few snowmen in the meadows beside the roads in the winter: three balls of snow with coal eyes and buttons, a
/// carrot nose, arms of sticks, a scarf and a hat or a bucket. They are rare, one every few hundred metres of road at
/// most, and are made the first time snow lies, from a random generator of their own (the valley's seed plus
/// <see cref="SeedOffset"/>), so nothing else moves and no world fingerprint changes. They have no solid parts: a car
/// that drives into one knocks it to a puff of snow, and a while later, when no car is near, it stands again. They grow
/// with the snow and melt with it.
/// </summary>
internal sealed partial class Snowmen : Node3D
{
    private const int SeedOffset = 9851;

    /// <summary>At most this many snowmen in the whole valley.</summary>
    private const int Most = 18;

    /// <summary>No two snowmen stand nearer than this.</summary>
    private const float Apart = 90;

    /// <summary>How near the middle of a car knocks a snowman, and how fast it must go.</summary>
    private const float Reach = 1.7f;
    private const float KnockSpeed = 1.5f;

    /// <summary>How long a knocked snowman lies before it may stand again, and how far the cars must be.</summary>
    internal const float Rebuild = 90;
    private const float RebuildClear = 25;

    private sealed class Snowman(Node3D body, Vector3 foot)
    {
        internal readonly Node3D Body = body;
        internal readonly Vector3 Foot = foot;

        /// <summary>Seconds since it was knocked down, or below 0 while it stands.</summary>
        internal float Down = -1;
    }

    private readonly List<Snowman> all = new();
    private CpuParticles3D poof = null!;
    private float grown = -1;

    /// <summary>Where every snowman stands, for the checks and the screenshots.</summary>
    internal IEnumerable<Vector3> Places => all.Select(s => s.Foot);

    /// <summary>How many snowmen stand now.</summary>
    internal int Standing => all.Count(s => s.Down < 0);

    internal int Count => all.Count;

    internal void Generate(World world)
    {
        var random = new RandomNumberGenerator { Seed = (ulong)(Settings.Seed + SeedOffset) };
        var friends = world
            .InteractionActors.Select(actor => actor.Position)
            .Concat(world.Hidden.Friends.Select(friend => friend.GlobalPosition))
            .ToArray();
        foreach (var (roads, outland) in new[] { (world.Routes, false), (world.OutlandRoutes, true) })
        {
            var samples = roads.Samples;
            for (int tries = 0; tries < 400 && all.Count < (outland ? Most : Most / 2); tries++)
            {
                int i = random.RandiRange(1, samples.Count - 2);
                var forward = samples[i + 1] - samples[i - 1];
                forward.Y = 0;
                if (forward.LengthSquared() < .01f)
                    continue;
                forward = forward.Normalized();
                var side = forward.Cross(Vector3.Up) * (random.Randf() < .5f ? -1 : 1);
                var p = samples[i] + side * random.RandfRange(6, 11);
                p = world.Ground.At(p.X, p.Z);
                if (
                    !world.Grass.CanGrow(p)
                    || world.Routes.EdgeDistance(p) < 3
                    || world.OutlandRoutes.EdgeDistance(p) < 3
                    || world.Plants.NearTrunk(p, 2.5f)
                    || world.InPavedYard(p)
                    || friends.Any(f => f.DistanceTo(p) < 10)
                    || all.Any(s => s.Foot.DistanceTo(p) < Apart)
                )
                    continue;
                // It looks at the road it stands beside.
                Build(p, Mathf.Atan2(-side.X, -side.Z) + random.RandfRange(-.4f, .4f), random);
            }
        }
        poof = new CpuParticles3D
        {
            Name = "Poof",
            Emitting = false,
            OneShot = true,
            Amount = 40,
            Lifetime = 1.4f,
            Explosiveness = .95f,
            Mesh = new SphereMesh
            {
                Radius = .12f,
                Height = .24f,
                RadialSegments = 6,
                Rings = 3,
            },
            MaterialOverride = Art.Mat("f4f7fc"),
            Direction = Vector3.Up,
            Spread = 70,
            InitialVelocityMin = 2,
            InitialVelocityMax = 5,
            Gravity = new Vector3(0, -9, 0),
            ScaleAmountMin = .5f,
            ScaleAmountMax = 1.6f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = .6f,
            LocalCoords = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(poof);
        Visible = false;
    }

    private void Build(Vector3 foot, float yaw, RandomNumberGenerator random)
    {
        var body = new Node3D
        {
            Name = $"Snowman{all.Count}",
            Position = foot,
            Rotation = new Vector3(0, yaw, 0),
        };
        AddChild(body);
        const string snow = "f4f7fc",
            coal = "26262b";
        Art.Ball(body, new(0, .42f, 0), new(.62f, .52f, .62f), snow);
        Art.Ball(body, new(0, 1.1f, 0), new(.44f, .4f, .44f), snow);
        Art.Ball(body, new(0, 1.62f, 0), new(.3f, .3f, .3f), snow);
        // Coal eyes, a carrot nose and coal buttons on its front (+Z).
        foreach (float x in new[] { -.1f, .1f })
            Art.Ball(body, new(x, 1.7f, .26f), new(.045f, .045f, .03f), coal);
        var nose = Art.Cylinder(body, new(0, 1.62f, .42f), .055f, .005f, .3f, "f07a1c");
        nose.Rotation = new Vector3(Mathf.Pi / 2, 0, 0);
        foreach (float y in new[] { .95f, 1.12f, 1.29f })
            Art.Ball(body, new(0, y, .42f - Mathf.Abs(y - 1.12f) * .35f), new(.05f, .05f, .035f), coal);
        // Arms of sticks with a twig each.
        foreach (float sign in new[] { -1f, 1f })
        {
            var shoulder = new Vector3(sign * .36f, 1.2f, 0);
            var hand = new Vector3(sign * 1.02f, 1.55f + random.RandfRange(-.25f, .1f), random.RandfRange(-.1f, .2f));
            Art.Beam(body, shoulder, hand, .05f, "6b4a2e");
            Art.Beam(body, hand.Lerp(shoulder, .25f), hand + new Vector3(sign * .05f, .22f, 0), .035f, "6b4a2e");
        }
        string[] scarves = { "d8342c", "2f6fd0", "3e9a47", "f2b632", "b048c0" };
        string scarf = scarves[random.RandiRange(0, scarves.Length - 1)];
        Art.Cylinder(body, new(0, 1.36f, 0), .3f, .27f, .12f, scarf);
        Art.Block(body, new(.14f, 1.2f, .26f), new(.12f, .3f, .05f), scarf);
        if (random.Randf() < .5f)
        {
            // A black top hat with a band in the scarf's colour.
            Art.Cylinder(body, new(0, 1.87f, 0), .3f, .3f, .03f, coal);
            Art.Cylinder(body, new(0, 2.03f, 0), .2f, .2f, .32f, coal);
            Art.Cylinder(body, new(0, 1.92f, 0), .205f, .205f, .06f, scarf);
        }
        else
        {
            // A bucket turned upside down.
            var bucket = Art.Cylinder(body, new(0, 1.95f, 0), .22f, .16f, .28f, "c8402e");
            bucket.RotationDegrees = new Vector3(0, 0, 12);
        }
        foreach (var mesh in body.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>())
            mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
        Art.Outline(body);
        all.Add(new Snowman(body, foot));
    }

    /// <summary>The snowmen stand while snow lies, as tall as it is deep, and melt away with it.</summary>
    internal void Show(float snow)
    {
        float size = Mathf.SmoothStep(.3f, .75f, snow);
        Visible = size > .02f;
        if (Mathf.Abs(size - grown) < .005f)
            return;
        grown = size;
        foreach (var snowman in all)
            snowman.Body.Scale = new Vector3(Mathf.Lerp(.6f, 1, size), size, Mathf.Lerp(.6f, 1, size));
    }

    /// <summary>
    /// A car at <paramref name="position"/> going <paramref name="speed"/> knocks down a snowman it drives into; a
    /// knocked one stands again a while later when no car is near. Returns whether one was knocked down now.
    /// </summary>
    internal bool Tick(float dt, IReadOnlyList<(Vector3 Position, float Speed)> cars)
    {
        bool knocked = false;
        if (!Visible)
            return false;
        foreach (var snowman in all)
        {
            if (snowman.Down >= 0)
            {
                snowman.Down += dt;
                if (snowman.Down > Rebuild && cars.All(car => car.Position.DistanceTo(snowman.Foot) > RebuildClear))
                {
                    snowman.Down = -1;
                    snowman.Body.Visible = true;
                }
                continue;
            }
            foreach (var (position, speed) in cars)
            {
                if (
                    Mathf.Abs(speed) < KnockSpeed
                    || new Vector2(position.X - snowman.Foot.X, position.Z - snowman.Foot.Z).Length() > Reach
                    || Mathf.Abs(position.Y - snowman.Foot.Y) > 2
                )
                    continue;
                snowman.Down = 0;
                snowman.Body.Visible = false;
                poof.Position = snowman.Foot + Vector3.Up * 1.1f;
                poof.Restart();
                knocked = true;
                break;
            }
        }
        return knocked;
    }
}
