using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Characters;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// A sound of the wheel of the year. None is a recorded or generated sound: the game's voice says each one, as a child
/// would say it (a bell "cink", a shiver "brrr").
/// </summary>
internal enum SeasonsSound
{
    Knock,
    Bell,
    Whoosh,
    Chirp,
    Clap,
    Shiver,
    Snore,
}

/// <summary>
/// The wheel of the year of the dormouse Matylda (<c>docs/SEASONS_PLAN.md</c>): a yard behind a low fence with a wide
/// gate; in the middle the tree of the year on its hill, the four quarters round it, each with the ground and the things
/// of its season, and the ring round them with white arrows the way of the year and four gates of the year; by the gate
/// the dormouse's hollow tree and the year's basket on the right and the wardrobe on the left; the weather hut and its
/// board of five weathers along the left fence; the south gate in the right fence; the week's street of seven houses
/// across the far side. Every place the car stops at is a round pad that can glow gold, and so can each quarter. It
/// snows in the winter quarter and leaves fall in the autumn one. The node stands at <see cref="SeasonsSite.Road"/>,
/// turned by <see cref="SeasonsSite.Yaw"/>, so its frame is the yard's (X across, Z along).
/// </summary>
internal sealed partial class SeasonsYard : Node3D
{
    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly Dictionary<SeasonsSpot, MeshInstance3D> glows = new();
    private readonly MeshInstance3D[] quarterGlows = new MeshInstance3D[4];
    private readonly Node3D[] heaps = new Node3D[SeasonsPlans.Heaps];
    private readonly Node3D[] bags = new Node3D[SeasonsPlans.Days];
    private readonly Node3D waiting = new() { Name = "WaitingAnimals" };
    private readonly Node3D placedAnimals = new() { Name = "PlacedAnimals" };
    private readonly Node3D kit = new() { Name = "DressKit", Visible = false };
    private readonly Node3D kitClothes = new() { Name = "KitClothes" };
    private readonly Node3D flag = new() { Name = "CalendarFlag", Visible = false };
    private readonly Node3D bigSnowman = new() { Name = "BigSnowman", Visible = false };
    private readonly Node3D thermometer = new() { Name = "HutThermometer" };
    private readonly Flurry snow;
    private readonly Flurry leaves;
    private readonly List<(Node3D Bird, float Time)> flying = new();
    private HashSet<SeasonsSpot> glowing = new();
    private Season? goldQuarter;
    private string waitingKey = "",
        placedKey = "",
        kitKey = "";
    private float time;
    private float blink;
    private SeasonsSpot? blinkSpot;

    internal SeasonsSite Site { get; }

    /// <summary>The tree of the year.</summary>
    internal SeasonTree Tree { get; }

    /// <summary>Says a sound of the yard aloud; the game sets it.</summary>
    internal Action<SeasonsSound>? Sounded { get; set; }

    /// <summary>The fence, the huts, the houses and the tree, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The stamps of the calendar, for Hajánek (<see cref="SeasonsPlans.Lessons"/> bring him).</summary>
    internal int Stamps { get; set; }

    internal bool FlagShown => flag.Visible;

    /// <summary>The spots that glow gold now, and the quarter, for the checks.</summary>
    internal IReadOnlyCollection<SeasonsSpot> GlowingSpots => glowing;

    internal Season? GoldQuarter => goldQuarter;

    /// <summary>Whether it snows in the winter quarter, and how thick (for the checks).</summary>
    internal float Snowfall => snow.Visible ? snow.Density : 0;

    /// <summary>Whether Hajánek waits to be dressed, for the checks.</summary>
    internal bool KitShown => kit.Visible;

    internal SeasonsYard(SeasonsSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "SeasonsYard";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        BuildPaint();
        BuildGlows();
        BuildFence();
        BuildGates();
        BuildDecor();
        BuildGateSide();
        BuildWeather();
        BuildWeek();
        var pile = SeasonsPlans.OnCircle(2.6f, SeasonsPlans.AngleOf(Season.Autumn));
        var fromTrunk = pile - SeasonsPlans.Middle;
        Tree = new SeasonTree(new Vector3(fromTrunk.X, 0, fromTrunk.Y))
        {
            Position = At(SeasonsPlans.Middle),
        };
        Solid.AddChild(Tree);
        Obstacles.Trunk(Solid, At(SeasonsPlans.Middle), .7f, 3);
        for (int i = 0; i < heaps.Length; i++)
        {
            heaps[i] = new Node3D { Name = $"Heap{i}", Position = At(SeasonsPlans.HeapAt(i)), Visible = false };
            for (int k = 0; k < 4; k++)
                Art.Ball(
                    heaps[i],
                    new((k - 1.5f) * .4f, .25f, (k % 2) * .3f),
                    new(.8f, .45f, .8f),
                    k % 2 == 0 ? "e07a2c" : "c9482c"
                );
            AddChild(heaps[i]);
        }
        AddChild(waiting);
        AddChild(placedAnimals);
        AddChild(kit);
        var body = new Node3D { Scale = Vector3.One * 2.6f };
        DormouseKitModel.Build(body);
        kit.AddChild(body);
        kit.AddChild(kitClothes);
        snow = new Flurry(FlurryKind.Snow, 220, new Vector2(7, 7), 9, 3)
        {
            Position = At(SeasonsPlans.OnCircle(10, SeasonsPlans.AngleOf(Season.Winter))),
            Density = .5f,
        };
        AddChild(snow);
        leaves = new Flurry(FlurryKind.Leaves, 60, new Vector2(6, 6), 7, 4)
        {
            Position = At(SeasonsPlans.OnCircle(9, SeasonsPlans.AngleOf(Season.Autumn))),
        };
        AddChild(leaves);
    }

    /// <summary>Height above the node of the ground under a point of the yard's frame.</summary>
    internal float Floor(float x, float z)
    {
        var p = Position + basis * new Vector3(x, 0, z);
        return ground.Height(p.X, p.Z) - Position.Y;
    }

    private Transform3D Frame => new(basis, Position);

    private Vector3 At(float x, float z, float lift = 0) => new(x, Floor(x, z) + lift, z);

    private Vector3 At(Vector2 p, float lift = 0) => At(p.X, p.Y, lift);

    /// <summary>A point of the yard's frame in the world, on the ground.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => Position + basis * At(p.X, p.Y, lift);

    /// <summary>The turn about Y of the frame that makes a thing looking along +Z look along <paramref name="direction"/>.</summary>
    private static float YawOf(Vector2 direction) => Mathf.Atan2(direction.X, direction.Y);

    private Node3D Tilted(string name, Vector2 at, float reach, float yaw = 0)
    {
        var node = new Node3D
        {
            Name = name,
            Position = At(at),
            Basis = GroundTilt.At(Floor, at, reach) * new Basis(Vector3.Up, yaw),
        };
        Solid.AddChild(node);
        return node;
    }

    // ---- What the lessons show ----

    internal void Glow(IEnumerable<SeasonsSpot> spots) => glowing = spots.ToHashSet();

    /// <summary>The quarter that glows gold, or none.</summary>
    internal void GlowQuarter(Season? season) => goldQuarter = season;

    internal void Blink(SeasonsSpot spot)
    {
        blinkSpot = spot;
        blink = 2.4f;
    }

    internal void Knock() => Sounded?.Invoke(SeasonsSound.Knock);

    /// <summary>A full calendar: the flag by the gate and Matylda's snowman.</summary>
    internal void SetComplete(bool complete)
    {
        flag.Visible = complete;
        bigSnowman.Visible = complete;
    }

    /// <summary>How thick it snows in the winter quarter: a light snow, or the great snow of the great year.</summary>
    internal void Snow(float density) => snow.Density = density;

    /// <summary>The leaf heaps of the autumn job, shown while it is under way and not raked yet.</summary>
    internal void ShowHeaps(bool shown, Func<int, bool> raked)
    {
        for (int i = 0; i < heaps.Length; i++)
            heaps[i].Visible = shown && !raked(i);
    }

    /// <summary>The schoolbags at the doors of the school days they were taken to.</summary>
    internal void ShowBags(Func<int, bool> has)
    {
        for (int i = 0; i < bags.Length; i++)
            bags[i].Visible = has(i);
    }

    /// <summary>The animals of the lesson that wait by the basket.</summary>
    internal void ShowWaiting(IReadOnlyList<WinterAnimal> animals)
    {
        string key = string.Join(",", animals);
        if (key == waitingKey)
            return;
        waitingKey = key;
        Clear(waiting);
        for (int i = 0; i < animals.Count; i++)
        {
            var model = SeasonsModels.Animal(animals[i], animals[i] == WinterAnimal.Stork ? 1.4f : 1.5f);
            model.Position = At(SeasonsPlans.BasketAt + new Vector2(3.5f - i * 1.5f, 2.6f));
            model.Rotation = new Vector3(0, Mathf.Pi, 0);
            waiting.AddChild(model);
        }
    }

    /// <summary>
    /// The animals at their winter places: the hedgehog asleep in the leaves, the frog in the pond, the deer and the hare
    /// at the feeder, the tit on the tree; the birds of the south gate fly off. When <paramref name="spring"/> came, they
    /// are all back in the spring quarter.
    /// </summary>
    internal void ShowPlaced(IReadOnlyList<WinterAnimal> animals, bool spring)
    {
        string key = string.Join(",", animals) + spring;
        if (key == placedKey)
            return;
        var before = placedKey;
        placedKey = key;
        Clear(placedAnimals);
        flying.RemoveAll(f => !IsInstanceValid(f.Bird));
        for (int i = 0; i < animals.Count; i++)
        {
            var animal = animals[i];
            var model = SeasonsModels.Animal(animal, animal == WinterAnimal.Stork ? 1.4f : 1.5f);
            placedAnimals.AddChild(model);
            if (spring)
            {
                var at = SeasonsPlans.OnCircle(8 + (i % 2) * 2.5f, SeasonsPlans.AngleOf(Season.Spring) - .9f + i * .3f);
                model.Position = At(at);
                model.Rotation = new Vector3(0, Mathf.Pi, 0);
                continue;
            }
            var place = SeasonsPlans.PlaceOf(animal);
            var pad = SeasonsPlans.PadOf(SeasonsPlans.SpotOf(place));
            switch (place)
            {
                case WinterPlace.Leaves:
                    model.Position = At(SeasonsPlans.OnCircle(2.9f, SeasonsPlans.AngleOf(Season.Autumn)), .2f);
                    model.Scale = Vector3.One * .8f;
                    break;
                case WinterPlace.Pond:
                    model.Position = At(pad, -.15f);
                    break;
                case WinterPlace.Feeder:
                    model.Position = At(
                        SeasonsPlans.Krmelec + new Vector2(animal == WinterAnimal.Deer ? 1.6f : -1.4f, 0)
                    );
                    break;
                case WinterPlace.BirdFeeder:
                    model.Position = At(SeasonsPlans.Middle + new Vector2(.6f, .6f), 2.7f);
                    model.Scale = Vector3.One * .9f;
                    break;
                default:
                    model.Position = At(pad);
                    model.Rotation = new Vector3(0, -Mathf.Pi / 2, 0);
                    // A bird that came now flies off; one that flew before is gone.
                    if (!before.Contains(animal.ToString()))
                        flying.Add((model, 0));
                    else
                        model.Visible = false;
                    break;
            }
        }
    }

    /// <summary>Hajánek waiting to be dressed in a quarter (null: not there), and what he wears.</summary>
    internal void ShowKit(Season? quarter, IReadOnlyList<Clothes> worn)
    {
        kit.Visible = quarter != null;
        if (quarter is not { } q)
            return;
        string key = q + ":" + string.Join(",", worn);
        if (key == kitKey)
            return;
        kitKey = key;
        float a = SeasonsPlans.AngleOf(q);
        kit.Position = At(SeasonsPlans.OnCircle(8.1f, a));
        // He looks out of the middle, toward the pad and the ring.
        kit.Rotation = new Vector3(0, SeasonsPlans.Yaw(a) + Mathf.Pi, 0);
        Clear(kitClothes);
        foreach (var piece in worn)
        {
            var model = SeasonsModels.Piece(piece, piece == Clothes.Umbrella ? 1.2f : .75f);
            model.Position = SeasonsPlans.SlotOf(piece) switch
            {
                ClothesSlot.Head => new Vector3(0, 1.45f, .05f),
                ClothesSlot.Neck => new Vector3(0, 1.0f, .2f),
                ClothesSlot.Hands => piece == Clothes.Umbrella ? new Vector3(.5f, .3f, .1f) : new Vector3(0, .55f, .5f),
                ClothesSlot.Body => new Vector3(0, .25f, .25f),
                ClothesSlot.Legs => new Vector3(0, -.05f, .28f),
                _ => new Vector3(0, 0, .45f),
            };
            kitClothes.AddChild(model);
        }
    }

    private static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>The yard moves on; <paramref name="near"/> lets it snow and the leaves fall while the car is near.</summary>
    internal void Tick(float delta, bool near)
    {
        time += delta;
        blink = Mathf.Max(0, blink - delta);
        foreach (var (spot, glow) in glows)
        {
            bool blinking = blink > 0 && blinkSpot == spot && Mathf.PosMod(blink * 3, 1) < .5f;
            glow.Visible = glowing.Contains(spot) || blinking;
        }
        bool pulse = Mathf.PosMod(time * 1.2f, 1) < .75f;
        for (int i = 0; i < 4; i++)
            quarterGlows[i].Visible = goldQuarter == (Season)i && pulse;
        snow.Visible = near && snow.Density > 0;
        leaves.Visible = near;
        snow.Tick(delta);
        leaves.Tick(delta);
        Tree.Tick(delta);
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            var (bird, t) = flying[i];
            if (!IsInstanceValid(bird))
            {
                flying.RemoveAt(i);
                continue;
            }
            t += delta;
            flying[i] = (bird, t);
            var from = SeasonsPlans.SouthPad;
            var to = from + new Vector2(-30, 0);
            bird.Position = At(from.Lerp(to, Mathf.Min(1, t / 4)), t * 4);
            if (t > 4)
            {
                bird.Visible = false;
                flying.RemoveAt(i);
            }
        }
        if (kit.Visible)
            kit.GetChild<Node3D>(0).Position = new Vector3(0, Mathf.Abs(Mathf.Sin(time * 3)) * .05f, 0);
    }

    // ---- The paint on the ground ----

    private void BuildPaint()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        const float A = SeasonsPlans.FenceAcross;
        Rect(surface, -A, SeasonsPlans.FenceNear, A, SeasonsPlans.FenceFar, "b9d68a", .03f);
        Rect(surface, -SeasonsPlans.GateHalf, 2.5f, SeasonsPlans.GateHalf, SeasonsPlans.FenceNear, "d9cdb4", .04f);
        float ringIn = SeasonsPlans.RingRadius - SeasonsPlans.RingHalf;
        Rect(surface, -4, SeasonsPlans.FenceNear, 4, SeasonsPlans.Middle.Y - ringIn + 1, "d9cdb4", .04f);
        // The four quarters, each with the ground of its season, round the hill.
        foreach (var season in SeasonsPlans.Seasons)
        {
            float a = SeasonsPlans.AngleOf(season);
            Sector(
                surface,
                SeasonsPlans.HillRadius,
                ringIn,
                a - Mathf.Pi / 4,
                a + Mathf.Pi / 4,
                SeasonsModels.GroundOf(season),
                .05f
            );
        }
        Sector(surface, 0, SeasonsPlans.HillRadius, 0, Mathf.Tau, "7aa84f", .06f);
        // The ring with its white edges and the arrows of the year.
        Sector(surface, ringIn, SeasonsPlans.RingOuter, 0, Mathf.Tau, "cbbfa6", .05f);
        Sector(surface, ringIn - .25f, ringIn, 0, Mathf.Tau, "f4f2ec", .07f);
        Sector(surface, SeasonsPlans.RingOuter, SeasonsPlans.RingOuter + .25f, 0, Mathf.Tau, "f4f2ec", .07f);
        for (int i = 0; i < 8; i++)
        {
            float a = SeasonsPlans.AngleOf(Season.Spring) + (i + .5f) * Mathf.Tau / 8 - Mathf.Pi / 8 + .2f;
            var c = SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, a);
            var along = SeasonsPlans.Clockwise(a);
            var side = new Vector2(along.Y, -along.X);
            Polygon(
                surface,
                new[] { c + along * 1.3f, c - along * .9f + side * 1.1f, c - along * .9f - side * 1.1f },
                "f4f2ec",
                .08f
            );
        }
        // The frozen pond.
        Disc(surface, SeasonsPlans.PondPad, 0, 3, "9cc3e0", .07f);
        // The way back from Sunday to Monday along the week's street.
        float lane = SeasonsPlans.DayPad(0).Y - 3.2f;
        Rect(surface, SeasonsPlans.DayPad(6).X, lane - .4f, SeasonsPlans.DayPad(0).X, lane + .4f, "e6dcc4", .05f);
        for (int i = 0; i < 6; i++)
        {
            var c = new Vector2(SeasonsPlans.DayPad(i).X - 3.5f, lane);
            Polygon(
                surface,
                new[] { c + new Vector2(.9f, 0), c + new Vector2(-.5f, .6f), c + new Vector2(-.5f, -.6f) },
                "a3907a",
                .07f
            );
        }
        foreach (var spot in SeasonsPlans.AllSpots())
        {
            var pad = SeasonsPlans.PadOf(spot);
            Disc(surface, pad, SeasonsPlans.PadRadius - .25f, SeasonsPlans.PadRadius, "f4f2ec", .1f);
            Disc(surface, pad, 0, SeasonsPlans.PadRadius - .25f, PadColor(spot), .11f);
        }
        AddChild(
            new MeshInstance3D
            {
                Name = "Paint",
                Mesh = surface.Commit(),
                MaterialOverride = new StandardMaterial3D
                {
                    VertexColorUseAsAlbedo = true,
                    Roughness = .95f,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            }
        );
    }

    private static string PadColor(SeasonsSpot spot) =>
        spot.Kind switch
        {
            SeasonsSpotKind.Basket => "f5d6a0",
            SeasonsSpotKind.Talk => "c9e8a6",
            SeasonsSpotKind.Wardrobe => "e8d6f2",
            SeasonsSpotKind.Board => ((SkyWeather)spot.Index) switch
            {
                SkyWeather.Sun => "f7e08a",
                SkyWeather.Rain => "a9c8e8",
                SkyWeather.Wind => "cfe6f2",
                SkyWeather.Storm => "b9bcc4",
                _ => "ffffff",
            },
            SeasonsSpotKind.South => "f7c9a0",
            SeasonsSpotKind.Tree => "e6dcc4",
            SeasonsSpotKind.Kit => "fbe3ee",
            SeasonsSpotKind.Pond => "dcefff",
            SeasonsSpotKind.Feeder => "d9b98a",
            _ => SeasonsModels.DayColors[spot.Index],
        };

    private void Rect(SurfaceTool surface, float x0, float z0, float x1, float z1, string hex, float lift) =>
        GroundCover.Rect(surface, ground, Frame, x0, z0, x1, z1, new Color(hex).SrgbToLinear(), .06f + lift * 3);

    private void Polygon(SurfaceTool surface, Vector2[] corners, string hex, float lift) =>
        GroundCover.Polygon(surface, ground, Frame, corners, new Color(hex).SrgbToLinear(), .06f + lift * 3);

    /// <summary>A ring of paint round the middle of the wheel from <paramref name="a0"/> to <paramref name="a1"/>.</summary>
    private void Sector(SurfaceTool surface, float r0, float r1, float a0, float a1, string hex, float lift) =>
        Ring(surface, SeasonsPlans.Middle, r0, r1, a0, a1, hex, lift);

    private void Disc(SurfaceTool surface, Vector2 center, float r0, float r1, string hex, float lift) =>
        Ring(surface, center, r0, r1, 0, Mathf.Tau, hex, lift);

    private void Ring(
        SurfaceTool surface,
        Vector2 center,
        float r0,
        float r1,
        float a0,
        float a1,
        string hex,
        float lift
    )
    {
        var color = new Color(hex).SrgbToLinear();
        int nr = Mathf.Max(1, Mathf.CeilToInt((r1 - r0) / 2));
        int na = Mathf.Max(6, Mathf.CeilToInt((a1 - a0) * r1 / 2));
        Vector2 On(float r, float a) => center + new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * r;
        for (int i = 0; i < nr; i++)
        for (int j = 0; j < na; j++)
        {
            float ra = Mathf.Lerp(r0, r1, i / (float)nr),
                rb = Mathf.Lerp(r0, r1, (i + 1) / (float)nr),
                aa = Mathf.Lerp(a0, a1, j / (float)na),
                ab = Mathf.Lerp(a0, a1, (j + 1) / (float)na);
            var corners =
                ra < .01f
                    ? new[] { On(0, aa), On(rb, aa), On(rb, ab) }
                    : new[] { On(ra, aa), On(rb, aa), On(rb, ab), On(ra, ab) };
            GroundCover.Polygon(surface, ground, Frame, corners, color, .06f + lift * 3);
        }
    }

    /// <summary>A gold patch over each pad and over each quarter, shown when a lesson wants them.</summary>
    private void BuildGlows()
    {
        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color("ffd23f").SrgbToLinear() with { A = .7f },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        MeshInstance3D Glowing(string name, Action<SurfaceTool> paint)
        {
            var surface = new SurfaceTool();
            surface.Begin(Mesh.PrimitiveType.Triangles);
            paint(surface);
            var glow = new MeshInstance3D
            {
                Name = name,
                Mesh = surface.Commit(),
                MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            AddChild(glow);
            return glow;
        }
        foreach (var spot in SeasonsPlans.AllSpots())
            glows[spot] = Glowing(
                $"Glow{spot.Kind}{spot.Index}",
                s => Disc(s, SeasonsPlans.PadOf(spot), 0, SeasonsPlans.PadRadius, "ffffff", .13f)
            );
        float ringIn = SeasonsPlans.RingRadius - SeasonsPlans.RingHalf;
        foreach (var season in SeasonsPlans.Seasons)
        {
            float a = SeasonsPlans.AngleOf(season);
            quarterGlows[(int)season] = Glowing(
                $"GlowQuarter{season}",
                s =>
                    Sector(s, ringIn - 1.2f, ringIn - .3f, a - Mathf.Pi / 4 + .05f, a + Mathf.Pi / 4 - .05f, "ffffff", .13f)
            );
        }
    }

    // ---- The fence and the gates ----

    private void BuildFence()
    {
        const float A = SeasonsPlans.FenceAcross;
        void Run(Vector2 from, Vector2 to)
        {
            float length = from.DistanceTo(to);
            int count = Mathf.Max(1, Mathf.CeilToInt(length / 3));
            for (int i = 0; i <= count; i++)
                Art.Block(Solid, At(from.Lerp(to, i / (float)count), .6f), new Vector3(.18f, 1.2f, .18f), "c98a4b");
            GroundRun.Boxes(
                Solid,
                At,
                from,
                to,
                count,
                new[] { .45f, .95f },
                new Vector2(.08f, .14f),
                "e8d6a8",
                new Vector2(.4f, 1.2f)
            );
        }
        float near = SeasonsPlans.FenceNear,
            far = SeasonsPlans.FenceFar,
            south = SeasonsPlans.SouthGate.Y;
        Run(new(-A, near), new(-SeasonsPlans.GateHalf, near));
        Run(new(SeasonsPlans.GateHalf, near), new(A, near));
        Run(new(-A, near), new(-A, south - 3));
        Run(new(-A, south + 3), new(-A, far));
        Run(new(A, near), new(A, far));
        Run(new(-A, far), new(A, far));
        // The gate: two posts and a beam with the four signs of the seasons.
        float post = SeasonsPlans.GateHalf + .3f;
        foreach (int side in new[] { -1, 1 })
        {
            Art.Block(Solid, At(side * post, near, 2.3f), new(.5f, 4.6f, .5f), "8a5a32");
            Obstacles.Box(Solid, At(side * post, near, 2.3f), new Vector3(.5f, 4.6f, .5f));
        }
        Art.Block(Solid, At(0, near, 4.7f), new(SeasonsPlans.GateHalf * 2 + 1.2f, .5f, .5f), "8a5a32");
        for (int i = 0; i < 4; i++)
        {
            // Seen coming in, from the left: spring, summer, autumn, winter (the way of the year turns left).
            var sign = SeasonSign((Season)i, 1.6f);
            sign.Position = At((1.5f - i) * 2.4f, near, 5.6f);
            sign.Rotation = new Vector3(0, Mathf.Pi, 0);
            Solid.AddChild(sign);
        }
        // The south gate: an arch with the sun over a hill, through which the birds fly away.
        foreach (int side in new[] { -1, 1 })
            Art.Block(Solid, At(-A, south + side * 3, 2), new(.4f, 4, .4f), "8a5a32");
        Art.Block(Solid, At(-A, south, 4.1f), new(.4f, .4f, 6.4f), "8a5a32");
        var hill = Art.Ball(Solid, At(-A, south, 4.8f), new(.2f, .8f, 2), "7cc24a");
        hill.Position += new Vector3(0, 0, 0);
        Art.Ball(Solid, At(-A + .1f, south, 5.6f), new(.2f, .7f, .7f), "f2c933");
    }

    /// <summary>The sign of a season: a snowdrop, a sun with a strawberry, a maple leaf, a snowflake.</summary>
    internal static Node3D SeasonSign(Season season, float size)
    {
        var root = new Node3D { Name = $"Sign{season}", Scale = Vector3.One * size };
        Art.Cylinder(root, new(0, 0, -.04f), .5f, .5f, .05f, "fbfbf7").RotationDegrees = new(90, 0, 0);
        switch (season)
        {
            case Season.Spring:
                Art.Cylinder(root, new(0, -.1f, .02f), .03f, .03f, .5f, SeasonsModels.Leaf);
                Art.Ball(root, new(.08f, .18f, .03f), new(.16f, .22f, .06f), "fbfbf7");
                Art.Ball(root, new(.08f, .18f, .02f), new(.2f, .26f, .04f), "dfe6ec");
                break;
            case Season.Summer:
                Art.Ball(root, new(-.08f, .08f, .02f), new(.4f, .4f, .05f), "f2c933");
                Art.Ball(root, new(.16f, -.16f, .04f), new(.2f, .24f, .05f), "e0433a");
                break;
            case Season.Autumn:
                for (int i = 0; i < 5; i++)
                {
                    float a = (i - 2) * .55f;
                    var lobe = Art.Ball(
                        root,
                        new(Mathf.Sin(a) * .16f, .02f + Mathf.Cos(a) * .16f, .02f),
                        new(.16f, .3f, .05f),
                        "e07a2c"
                    );
                    lobe.RotationDegrees = new(0, 0, -a * 180 / Mathf.Pi);
                }
                Art.Block(root, new(0, -.24f, .02f), new(.03f, .2f, .03f), "8a5a32");
                break;
            default:
                SeasonsModels.Snowflake(root, new(0, 0, .03f), .32f);
                break;
        }
        return root;
    }

    /// <summary>The four gates of the year over the ring, each into the season after it and dressed for it.</summary>
    private void BuildGates()
    {
        foreach (var season in SeasonsPlans.Seasons)
        {
            float a = SeasonsPlans.GateAngle(season);
            var next = SeasonsPlans.After(season);
            var inner = SeasonsPlans.OnCircle(SeasonsPlans.RingRadius - SeasonsPlans.RingHalf - .7f, a);
            var outer = SeasonsPlans.OnCircle(SeasonsPlans.RingOuter + .7f, a);
            foreach (var p in new[] { inner, outer })
            {
                Art.Block(Solid, At(p, 2), new(.4f, 4, .4f), "8a5a32");
                Obstacles.Box(Solid, At(p, 2), new Vector3(.4f, 4, .4f));
            }
            var top0 = At(inner, 4.1f);
            var top1 = At(outer, 4.1f);
            Art.Beam(Solid, top0, top1, .4f, SeasonsModels.ColorOf(next));
            string[] dots = next switch
            {
                Season.Spring => new[] { "fbfbf7", "7cc24a" },
                Season.Summer => new[] { "f2c933", "6b4a2e" },
                Season.Autumn => new[] { "e07a2c", "c9482c" },
                _ => new[] { "dfeefc", "fbfbf7" },
            };
            for (int i = 0; i < 6; i++)
            {
                var at = top0.Lerp(top1, (i + .5f) / 6) + Vector3.Up * .35f;
                if (next == Season.Winter)
                    Art.Cylinder(Solid, at - Vector3.Up * .8f, .02f, .1f, .7f, dots[i % 2]).RotationDegrees = new(
                        180,
                        0,
                        0
                    );
                else
                    Art.Ball(Solid, at, new(.45f, .45f, .45f), dots[i % 2]);
            }
            var sign = SeasonSign(next, 1.2f);
            sign.Position = top0.Lerp(top1, .5f) + Vector3.Up * 1.1f;
            // The sign looks back down the ring, at the car that comes to the gate.
            sign.Rotation = new Vector3(0, YawOf(-SeasonsPlans.Clockwise(a)), 0);
            Solid.AddChild(sign);
        }
    }

    // ---- The quarters ----

    /// <summary>A place for a thing of a quarter: two inner and two outer, beside the pads.</summary>
    private static Vector2 DecorAt(Season season, int slot)
    {
        float a = SeasonsPlans.AngleOf(season);
        return slot switch
        {
            0 => SeasonsPlans.OnCircle(8.2f, a - .62f),
            1 => SeasonsPlans.OnCircle(8.2f, a + .62f),
            2 => SeasonsPlans.OnCircle(11.6f, a - .3f),
            _ => SeasonsPlans.OnCircle(11.6f, a + .3f),
        };
    }

    private void Put(Node3D thing, Vector2 at, float yaw = 0)
    {
        thing.Position = At(at);
        thing.Rotation = new Vector3(0, yaw, 0);
        Solid.AddChild(thing);
    }

    private void BuildDecor()
    {
        // Spring: tulips, snowdrops, a nest with eggs and a basket of painted eggs.
        var tulips = new Node3D { Name = "Tulips" };
        for (int i = 0; i < 7; i++)
        {
            var at = new Vector3((i % 4 - 1.5f) * .5f, 0, (i / 4) * .6f);
            Art.Cylinder(tulips, at + new Vector3(0, .3f, 0), .03f, .03f, .6f, SeasonsModels.Leaf);
            Art.Ball(tulips, at + new Vector3(0, .65f, 0), new(.22f, .3f, .22f), i % 2 == 0 ? "e0433a" : "f2c933");
        }
        Put(tulips, DecorAt(Season.Spring, 0));
        var drops = SeasonsModels.Thing(YearThing.Snowdrop, 1.4f);
        Put(drops, DecorAt(Season.Spring, 1));
        var nest = new Node3D { Name = "Nest" };
        Art.Cylinder(nest, new(0, .15f, 0), .5f, .35f, .3f, "8a6a3a");
        for (int i = 0; i < 3; i++)
            Art.Ball(nest, new((i - 1) * .18f, .32f, 0), new(.16f, .2f, .16f), "cfe6f2");
        Put(nest, DecorAt(Season.Spring, 2));
        var eggs = SeasonsModels.Thing(YearThing.EasterEgg, 1.2f);
        Put(eggs, DecorAt(Season.Spring, 3));
        // Summer: a strawberry bed, sunflowers, a paddling pool and a sunshade.
        var bed = new Node3D { Name = "StrawberryBed" };
        Art.Block(bed, new(0, .1f, 0), new(2.2f, .2f, 1.2f), "6b4a2e");
        for (int i = 0; i < 6; i++)
            Art.Ball(
                bed,
                new((i % 3 - 1) * .6f, .3f, (i / 3 - .5f) * .5f),
                new(.22f, .22f, .22f),
                i % 2 == 0 ? "e0433a" : SeasonsModels.Leaf
            );
        Put(bed, DecorAt(Season.Summer, 0));
        var flowers = new Node3D { Name = "Sunflowers" };
        for (int i = 0; i < 3; i++)
        {
            var at = new Vector3((i - 1) * .7f, 0, (i % 2) * .4f);
            Art.Cylinder(flowers, at + new Vector3(0, 1.1f, 0), .05f, .05f, 2.2f, SeasonsModels.Leaf);
            Art.Cylinder(flowers, at + new Vector3(0, 2.25f, .05f), .4f, .4f, .06f, "f2c933").RotationDegrees = new(
                80,
                0,
                0
            );
            Art.Cylinder(flowers, at + new Vector3(0, 2.25f, .1f), .18f, .18f, .08f, "6b4a2e").RotationDegrees = new(
                80,
                0,
                0
            );
        }
        Put(flowers, DecorAt(Season.Summer, 1));
        var pool = new Node3D { Name = "Pool" };
        Art.Cylinder(pool, new(0, .15f, 0), 1.1f, 1.1f, .3f, "f59ac0");
        Art.Cylinder(pool, new(0, .2f, 0), .95f, .95f, .3f, "7fc4ee");
        Put(pool, DecorAt(Season.Summer, 2));
        var shade = new Node3D { Name = "Sunshade" };
        Art.Cylinder(shade, new(0, 1.1f, 0), .04f, .04f, 2.2f, "fbfbf7");
        Art.Cylinder(shade, new(0, 2.2f, 0), 1.2f, .05f, .5f, "e0433a");
        Put(shade, DecorAt(Season.Summer, 3));
        Obstacles.Box(Solid, At(DecorAt(Season.Summer, 3), 1), new Vector3(.3f, 2, .3f));
        // Autumn: pumpkins, mushrooms, a kite on a pole and a crate of apples.
        var pumpkins = new Node3D { Name = "Pumpkins" };
        for (int i = 0; i < 3; i++)
        {
            var pumpkin = SeasonsModels.Thing(YearThing.Pumpkin, 1 + i * .25f);
            pumpkin.Position = new Vector3((i - 1) * .9f, 0, (i % 2) * .5f);
            pumpkins.AddChild(pumpkin);
        }
        Put(pumpkins, DecorAt(Season.Autumn, 0));
        var mushrooms = new Node3D { Name = "Mushrooms" };
        for (int i = 0; i < 4; i++)
        {
            var at = new Vector3((i % 2 - .5f) * .8f, 0, (i / 2 - .5f) * .8f);
            Art.Cylinder(mushrooms, at + new Vector3(0, .15f, 0), .08f, .08f, .3f, "fbf1e0");
            Art.Ball(mushrooms, at + new Vector3(0, .32f, 0), new(.4f, .2f, .4f), "8a4b2a");
        }
        Put(mushrooms, DecorAt(Season.Autumn, 1));
        var pole = new Node3D { Name = "KitePole" };
        Art.Cylinder(pole, new(0, 1.5f, 0), .05f, .05f, 3, DarkWood);
        var kite = SeasonsModels.Thing(YearThing.Kite, 1.6f);
        kite.Position = new Vector3(.3f, 2.2f, 0);
        pole.AddChild(kite);
        Put(pole, DecorAt(Season.Autumn, 2));
        Obstacles.Box(Solid, At(DecorAt(Season.Autumn, 2), 1.5f), new Vector3(.3f, 3, .3f));
        var crate = SeasonsModels.Apples(1.6f);
        Put(crate, DecorAt(Season.Autumn, 3));
        // Winter: reeds by the frozen pond, a snowman, a sled on a little heap of snow, and the deer feeder.
        var reeds = new Node3D { Name = "Reeds" };
        for (int i = 0; i < 5; i++)
            Art.Cylinder(reeds, new((i - 2) * .25f, .6f, (i % 2) * .2f), .03f, .02f, 1.2f, "a3907a");
        Put(reeds, SeasonsPlans.OnCircle(9.5f, SeasonsPlans.AngleOf(Season.Winter) - 1.05f));
        var snowman = new Node3D { Name = "QuarterSnowman" };
        SeasonsModels.Snowman(snowman, 2.2f);
        Put(snowman, DecorAt(Season.Winter, 2), Mathf.Pi);
        Obstacles.Box(Solid, At(DecorAt(Season.Winter, 2), 1), new Vector3(1, 2, 1));
        var sled = new Node3D { Name = "SledHill" };
        Art.Ball(sled, new(0, 0, 0), new(2.4f, .9f, 2.4f), SeasonsModels.Snow);
        var thing = SeasonsModels.Thing(YearThing.Sled, 1.4f);
        thing.Position = new Vector3(0, .4f, 0);
        sled.AddChild(thing);
        Put(sled, DecorAt(Season.Winter, 3));
        var hut = new Node3D { Name = "Krmelec" };
        foreach (var (x, z) in new[] { (-1f, -.6f), (1f, -.6f), (-1f, .6f), (1f, .6f) })
            Art.Block(hut, new(x, .9f, z), new(.15f, 1.8f, .15f), DarkWood);
        Art.Block(hut, new(0, .9f, 0), new(1.8f, .9f, .3f), Wood);
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(hut, new(0, 2.05f, side * .45f), new(2.6f, .12f, 1.2f), DarkWood);
            roof.RotationDegrees = new(side * 30, 0, 0);
            Art.Block(hut, new(0, 2.15f, side * .4f), new(2.6f, .06f, 1.0f), SeasonsModels.Snow).RotationDegrees = new(
                side * 30,
                0,
                0
            );
        }
        Art.Ball(hut, new(0, .3f, .7f), new(1.4f, .4f, .4f), "c9b46a");
        Put(hut, SeasonsPlans.Krmelec, YawOf(SeasonsPlans.FeederPad - SeasonsPlans.Krmelec));
        Obstacles.Box(
            Solid,
            At(SeasonsPlans.Krmelec, 1),
            new Vector3(2.2f, 2, 1.4f),
            new Basis(Vector3.Up, YawOf(SeasonsPlans.FeederPad - SeasonsPlans.Krmelec))
        );
    }

    private const string Wood = SeasonsModels.Wood,
        DarkWood = SeasonsModels.DarkWood;

    // ---- By the gate ----

    /// <summary>The hollow tree of the dormouse, the year's basket, the wardrobe, the flag and the snowman of a full calendar.</summary>
    private void BuildGateSide()
    {
        var hollow = Tilted("HollowTree", SeasonsPlans.HollowTree, 2);
        Art.Cylinder(hollow, new(0, 1.8f, 0), 1.7f, 1.3f, 3.6f, "7a5232");
        Art.Ball(hollow, new(0, 1.3f, 1.15f), new(1.1f, 1.5f, .6f), "2a1d12");
        Art.Ball(hollow, new(0, 4.3f, 0), new(3.2f, 2.2f, 3.2f), "5a9a3c");
        Art.Ball(hollow, new(.8f, 3.4f, .9f), new(.5f, .5f, .5f), "7a5232");
        Art.Block(hollow, new(0, 2.7f, 1.3f), new(.9f, .08f, .3f), Wood);
        Art.Lamp(hollow, new(-.9f, 2.4f, 1.2f), new(.25f, .3f, .25f), "ffd23f");
        Obstacles.Trunk(Solid, At(SeasonsPlans.HollowTree), 1.7f, 3.6f);
        var basket = Tilted("YearBasket", SeasonsPlans.BasketAt, 1.2f);
        Art.Cylinder(basket, new(0, .5f, 0), 1.0f, .8f, 1, "c9a05a");
        Art.Cylinder(basket, new(0, 1.02f, 0), 1.05f, 1.05f, .1f, "a67c3a");
        var handle = Art.Block(basket, new(0, 1.5f, 0), new(1.9f, .1f, .1f), "a67c3a");
        handle.RotationDegrees = new(0, 30, 0);
        for (int i = 0; i < 4; i++)
        {
            var peek = SeasonsModels.Thing(SeasonsPlans.Things[i * 3], .7f);
            peek.Position = new Vector3((i - 1.5f) * .45f, .95f, (i % 2) * .3f);
            basket.AddChild(peek);
        }
        Obstacles.Box(Solid, At(SeasonsPlans.BasketAt, .5f), new Vector3(2, 1, 2));
        // The wardrobe looks across the yard (−X), its doors open and the clothes on hangers.
        var wardrobe = Tilted("Wardrobe", SeasonsPlans.WardrobeAt, 2.5f, -Mathf.Pi / 2);
        Art.Block(wardrobe, new(0, 1.6f, 0), new(4.4f, 3.2f, 2.4f), "e8d6f2");
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(wardrobe, new(side * 1.2f, 3.55f, 0), new(2.8f, .2f, 3), "9a5ad0");
            roof.RotationDegrees = new(0, 0, side * -28);
            var door = Art.Block(wardrobe, new(side * 2.5f, 1.4f, 1.7f), new(.1f, 2.6f, 1.1f), "9a5ad0");
            door.RotationDegrees = new(0, side * 30, 0);
        }
        Art.Block(wardrobe, new(0, 2.5f, 1.15f), new(3.8f, .06f, .06f), "8a8f96");
        for (int i = 0; i < 6; i++)
        {
            var piece = SeasonsModels.Piece(SeasonsPlans.AllClothes[i * 2 + 1], .8f);
            piece.Position = new Vector3(-1.6f + i * .64f, 1.7f, 1.25f);
            wardrobe.AddChild(piece);
        }
        Obstacles.Box(Solid, At(SeasonsPlans.WardrobeAt, 1.6f), new Vector3(2.4f, 3.2f, 4.4f));
        // The flag of a full calendar and Matylda's snowman by her hollow tree.
        flag.Position = At(SeasonsPlans.GateHalf + 1.5f, SeasonsPlans.FenceNear + 1);
        AddChild(flag);
        Art.Cylinder(flag, new Vector3(0, 3.5f, 0), .07f, .05f, 7, "d9d6cf");
        var cloth = new Node3D { Position = new Vector3(0, 6.3f, 0) };
        flag.AddChild(cloth);
        Art.Block(cloth, new Vector3(0, 0, .95f), new Vector3(.04f, 1.2f, 1.9f), "7cc24a");
        for (int i = 0; i < 4; i++)
            Art.Ball(
                cloth,
                new Vector3(.05f, .3f - (i / 2) * .6f, .5f + (i % 2) * .9f),
                new(.06f, .4f, .4f),
                SeasonsModels.ColorOf((Season)i)
            );
        bigSnowman.Position = At(SeasonsPlans.HollowTree + new Vector2(-3.5f, -4));
        bigSnowman.Rotation = new Vector3(0, Mathf.Pi, 0);
        SeasonsModels.Snowman(bigSnowman, 2.6f);
        Art.Ball(bigSnowman, new(0, 2.6f, 0), new(.7f, .5f, .7f), "c9482c");
        AddChild(bigSnowman);
    }

    // ---- The weather and the week ----

    private void BuildWeather()
    {
        var hut = Tilted("WeatherHut", SeasonsPlans.WeatherHut, 1.5f, -Mathf.Pi / 2);
        foreach (var (x, z) in new[] { (-.6f, -.6f), (.6f, -.6f), (-.6f, .6f), (.6f, .6f) })
            Art.Block(hut, new(x, .8f, z), new(.12f, 1.6f, .12f), "fbfbf7");
        Art.Block(hut, new(0, 2.1f, 0), new(1.6f, 1.2f, 1.6f), "fbfbf7");
        for (int i = 0; i < 4; i++)
            Art.Block(hut, new(0, 1.7f + i * .25f, .81f), new(1.5f, .06f, .02f), "dfe6ec");
        Art.Block(hut, new(0, 2.8f, 0), new(1.9f, .12f, 1.9f), "fbfbf7");
        Art.Cylinder(hut, new(0, 3.6f, 0), .04f, .04f, 1.5f, "2a2c30");
        var vane = Art.Block(hut, new(0, 4.2f, 0), new(.08f, .3f, 1.1f), "c9482c");
        vane.RotationDegrees = new(0, 40, 0);
        thermometer.Position = new Vector3(-1.4f, 0, .2f);
        hut.AddChild(thermometer);
        thermometer.AddChild(SeasonsModels.Thermometer(.6f, 2.6f));
        Obstacles.Box(Solid, At(SeasonsPlans.WeatherHut, 1.4f), new Vector3(1.8f, 2.8f, 1.8f));
        for (int i = 0; i < SeasonsPlans.Weathers; i++)
        {
            var at = SeasonsPlans.BoardSign(i);
            // The sign looks across the yard (−X), at the car on its pad.
            var post = Tilted($"BoardSign{i}", at, .8f, -Mathf.Pi / 2);
            Art.Block(post, new(0, 1.1f, 0), new(.14f, 2.2f, .14f), DarkWood);
            var sign = SeasonsModels.WeatherSign((SkyWeather)i, 1.9f);
            sign.Position = new Vector3(0, 2.6f, .1f);
            post.AddChild(sign);
            Obstacles.Box(Solid, At(at, 1.1f), new Vector3(.3f, 2.2f, .3f));
        }
    }

    private void BuildWeek()
    {
        for (int day = 0; day < SeasonsPlans.Days; day++)
        {
            var at = SeasonsPlans.HouseAt(day);
            // The house looks toward the street and the gate (−Z of the frame).
            var house = Tilted($"Day{day}", at, 2, Mathf.Pi);
            var model = SeasonsModels.House(day);
            model.Rotation = new Vector3(0, Mathf.Pi, 0);
            house.AddChild(model);
            if (SeasonsPlans.SchoolDay(day))
            {
                var sign = SeasonsModels.Schoolbag(.9f);
                sign.Position = new Vector3(-1.3f, 1.5f, 1.6f);
                house.AddChild(sign);
            }
            else
            {
                foreach (int side in new[] { -1, 1 })
                    Art.Block(house, new(side * 1.5f, .7f, 2.4f), new(.12f, 1.4f, .12f), DarkWood);
                var hammock = Art.Block(house, new(0, .7f, 2.4f), new(2.8f, .08f, .5f), "f2c933");
                hammock.RotationDegrees = new(0, 0, 0);
                for (int i = 0; i < 5; i++)
                    Art.Ball(
                        house,
                        new(-1.6f + i * .8f, 3.6f, 0),
                        new(.3f, .3f, .05f),
                        SeasonsModels.DayColors[(i + day) % 7]
                    );
            }
            var bell = Art.Ball(house, new(1.4f, 2.2f, 1.6f), new(.3f, .3f, .3f), "e2b13c");
            bell.Name = "Bell";
            Obstacles.Box(Solid, At(at, 1.3f), new Vector3(4, 2.6f, 3));
            bags[day] = SeasonsModels.Schoolbag(1.1f);
            bags[day].Position = At(SeasonsPlans.DayPad(day) + new Vector2(1.2f, 2.6f));
            bags[day].Visible = false;
            AddChild(bags[day]);
        }
    }
}
