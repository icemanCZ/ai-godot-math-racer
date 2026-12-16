using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// The music glade of the blackbird bandmaster Bedřich (<c>docs/MUSIC_PLAN.md</c>), in the frame of its place
/// (<see cref="MusicSite"/>): a fenced glade with the tone stairs in the middle (<see cref="ToneStairs"/>), the singing
/// road round them, the stage of the forest band on the left, the shed of the instruments, the woodpecker's tree with
/// its stump and the cards of rhythm on the right, the nest and the big drum by the stage, six bushes, the singing
/// animals, the tortoise and the hare by the gate, and the player of its sounds (<see cref="MusicPlayer"/>). It shows
/// what a lesson asks (the pads and bars that glow) and what it did (who holds an instrument, where the music box is,
/// whether the chicks sleep); the game tells it.
/// </summary>
internal sealed partial class MusicGlade : Node3D
{
    private const string Wood = "a8764a";

    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly ToneStairs stairs;
    private readonly Dictionary<MusicSpot, MeshInstance3D> glows = new();
    private readonly MeshInstance3D[] barLights = new MeshInstance3D[MusicPlans.Bars];
    private readonly float[] barLit = new float[MusicPlans.Bars];
    private readonly Node3D[] musicians = new Node3D[5];
    private readonly Node3D[] inHands = new Node3D[5];
    private readonly Node3D[] onShelf = new Node3D[5];
    private readonly Node3D[] waitingAnimals = new Node3D[6];
    private readonly Node3D cards = new() { Name = "RhythmCards" };
    private readonly Node3D box = new() { Name = "MusicBoxHome", Visible = false };
    private readonly Node3D flag = new() { Name = "MusicFlag", Visible = false };
    private readonly Node3D drummer = new() { Name = "WoodpeckerDrummer" };
    private Node3D[] chicks = Array.Empty<Node3D>();
    private HashSet<MusicSpot> glowing = new();
    private HashSet<int> glowingBars = new();
    private MusicSpot? blinkSpot;
    private int blinkBar = -1;
    private float blink;
    private float time;
    private float peck;
    private float playing;

    internal MusicSite Site { get; }

    /// <summary>Plays the glade's tones, rhythms and songs.</summary>
    internal MusicPlayer Player { get; } = new() { Name = "MusicPlayer" };

    /// <summary>The fence, the huts, the stage and the trees, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The stamps of the card of music, for Ťukálek (<see cref="MusicPlans.Lessons"/> bring him).</summary>
    internal int Stamps { get; set; }

    /// <summary>Whether the chicks in the nest sleep.</summary>
    internal bool ChicksAsleep { get; private set; }

    internal bool FlagShown => flag.Visible;

    /// <summary>The pads and bars that glow gold now, for the checks.</summary>
    internal IReadOnlyCollection<MusicSpot> GlowingSpots => glowing;

    internal IReadOnlyCollection<int> GlowingBars => glowingBars;

    /// <summary>The cards of rhythm on the fence now, for the checks.</summary>
    internal int CardsShown => cards.GetChildCount();

    internal MusicGlade(MusicSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "MusicGlade";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        stairs = new ToneStairs(Floor);
        stairs.Build(this);
        BuildPaint();
        BuildGlows();
        BuildFence();
        BuildStage();
        BuildShed();
        BuildWoodpecker();
        BuildGateSide();
        BuildBushes();
        AddChild(cards);
        AddChild(Player);
    }

    /// <summary>Height above the node of the ground under a point of the glade's frame.</summary>
    internal float Floor(float x, float z)
    {
        var p = Position + basis * new Vector3(x, 0, z);
        return ground.Height(p.X, p.Z) - Position.Y;
    }

    private Transform3D Frame => new(basis, Position);

    /// <summary>A point of the frame on what lies there: the stairs, or the ground.</summary>
    private Vector3 At(float x, float z, float lift = 0) => new(x, (stairs.Top(x, z) ?? Floor(x, z)) + lift, z);

    private Vector3 At(Vector2 p, float lift = 0) => At(p.X, p.Y, lift);

    /// <summary>A point of the glade's frame in the world, on what lies there.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => Position + basis * At(p.X, p.Y, lift);

    /// <summary>The top of the tone stairs at a point of the world, or null off them; the cars drive on it.</summary>
    internal float? DeckTop(float x, float z)
    {
        var local = basis.Inverse() * new Vector3(x - Position.X, 0, z - Position.Z);
        return stairs.Top(local.X, local.Z) + Position.Y;
    }

    /// <summary>The height of the top of a bar over the foot of the stairs, for the checks.</summary>
    internal float BarHeight(int bar) => stairs.BarTop(bar).Y - stairs.Foot;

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

    internal void Glow(IEnumerable<MusicSpot> spots) => glowing = spots.ToHashSet();

    internal void GlowBars(IEnumerable<int> bars) => glowingBars = bars.ToHashSet();

    /// <summary>A pad blinks for a while: where the car must go.</summary>
    internal void Blink(MusicSpot spot)
    {
        blinkSpot = spot;
        blinkBar = -1;
        blink = 2.4f;
    }

    /// <summary>A bar blinks for a while: the next tone of a tune.</summary>
    internal void BlinkBar(int bar)
    {
        blinkBar = bar;
        blinkSpot = null;
        blink = 2.4f;
    }

    /// <summary>A bar lights up as it rings.</summary>
    internal void LightBar(int bar, float seconds = .45f) => barLit[bar] = seconds;

    /// <summary>The woodpecker on the tree drums once.</summary>
    internal void Peck() => peck = .14f;

    /// <summary>The band plays for a while: the musicians sway.</summary>
    internal void BandPlays(float seconds) => playing = Mathf.Max(playing, seconds);

    /// <summary>Which musicians hold their instruments; the others' lie on the shelves of the shed.</summary>
    internal void ShowHeld(Func<Instrument, bool> holds, Instrument? onTrailer)
    {
        foreach (var instrument in MusicPlans.Instruments)
        {
            bool held = holds(instrument);
            inHands[(int)instrument].Visible = held;
            onShelf[(int)instrument].Visible = !held && onTrailer != instrument;
        }
    }

    /// <summary>The singing animals that wait by the gate, all but the one on the trailer.</summary>
    internal void ShowAnimals(SingingAnimal? away)
    {
        foreach (var animal in MusicPlans.Animals)
            waitingAnimals[(int)animal].Visible = away != animal;
    }

    /// <summary>The cards of rhythm on the fence, or none.</summary>
    internal void ShowCards(int[][]? rhythms)
    {
        foreach (var child in cards.GetChildren())
        {
            cards.RemoveChild(child);
            child.QueueFree();
        }
        if (rhythms == null)
            return;
        for (int i = 0; i < rhythms.Length; i++)
        {
            var card = MusicModels.RhythmCard(rhythms[i], 2.2f);
            var pad = MusicPlans.CardPad(i);
            card.Position = At(pad.X - 4.2f, pad.Y, 1.6f);
            card.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
            cards.AddChild(card);
            Art.Cylinder(cards, At(pad.X - 4.2f, pad.Y, .6f), .06f, .06f, 1.2f, Wood);
        }
    }

    /// <summary>The music box at home in the nest's tree, or not.</summary>
    internal void ShowBoxHome(bool home) => box.Visible = home;

    /// <summary>Where the music box sounds from, hidden in a bush.</summary>
    internal Vector3 BushSound(int bush) => WorldAt(MusicPlans.BushAt(bush), 1);

    /// <summary>Where a musician sits, in the world, for the sound of his instrument and the views.</summary>
    internal Vector3 SeatAt(Instrument instrument) => WorldAt(MusicPlans.SeatOf((int)instrument), 1.2f);

    /// <summary>The chicks fall asleep (they stop bobbing and duck into the nest) or wake.</summary>
    internal void Sleep(bool asleep) => ChicksAsleep = asleep;

    /// <summary>A full card of music: the flag by the gate.</summary>
    internal void SetComplete(bool complete) => flag.Visible = complete;

    internal void Tick(float delta, bool near)
    {
        time += delta;
        blink = Mathf.Max(0, blink - delta);
        peck = Mathf.Max(0, peck - delta);
        playing = Mathf.Max(0, playing - delta);
        bool blinking = blink > 0 && Mathf.PosMod(blink * 3, 1) < .5f;
        foreach (var (spot, glow) in glows)
            glow.Visible = glowing.Contains(spot) || blinking && blinkSpot == spot;
        for (int i = 0; i < barLights.Length; i++)
        {
            barLit[i] = Mathf.Max(0, barLit[i] - delta);
            barLights[i].Visible =
                barLit[i] > 0 || glowingBars.Contains(i) && Mathf.PosMod(time, 1) < .7f || blinking && blinkBar == i;
        }
        if (!near)
            return;
        drummer.Rotation = new Vector3(peck > 0 ? .5f : 0, 0, 0);
        for (int i = 0; i < chicks.Length; i++)
            chicks[i].Position = chicks[i].Position with
            {
                Y = ChicksAsleep ? .22f : .32f + Mathf.Abs(Mathf.Sin(time * 4 + i * 1.7f)) * .06f,
            };
        for (int i = 0; i < musicians.Length; i++)
            musicians[i].Rotation = new Vector3(0, -Mathf.Pi / 2, playing > 0 ? Mathf.Sin(time * 5 + i) * .12f : 0);
    }

    // ---- The paint on the ground ----

    private static string PadColor(MusicSpot spot) =>
        spot.Kind switch
        {
            MusicSpotKind.Low => "c79a68",
            MusicSpotKind.High => "9fd0f0",
            MusicSpotKind.Animals => "f5d6a0",
            MusicSpotKind.Tortoise => "c9e39a",
            MusicSpotKind.Hare => "e8d0b0",
            MusicSpotKind.Nest => "d9c8f0",
            MusicSpotKind.Drum => "f4b4a8",
            MusicSpotKind.Stage => ToneStairs.BarColors[spot.Index * 2 % 8],
            MusicSpotKind.Shed => "e6d2b0",
            MusicSpotKind.Stump => "d9b98a",
            MusicSpotKind.Card => "f6efe0",
            MusicSpotKind.Bush => "b9dca0",
            _ => "ffffff",
        };

    private void BuildPaint()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        const float A = MusicPlans.FenceAcross;
        Rect(surface, -A, MusicPlans.FenceNear, A, MusicPlans.FenceFar, "a9d07a", .03f);
        Rect(surface, -MusicPlans.GateHalf, 2.5f, MusicPlans.GateHalf, MusicPlans.FootStart - 1.2f, "d9cdb4", .04f);
        // The singing road: grey with white edges and a white groove at each quarter note.
        float length = MusicPlans.RoadLength;
        for (float s = 0; s < length; s += 1)
        {
            float s1 = Mathf.Min(s + 1, length);
            Strip(surface, s, s1, -MusicPlans.RoadHalf, MusicPlans.RoadHalf, "8f8a84", .05f);
            Strip(surface, s, s1, MusicPlans.RoadHalf - .25f, MusicPlans.RoadHalf, "f4f2ec", .06f);
            Strip(surface, s, s1, -MusicPlans.RoadHalf, -MusicPlans.RoadHalf + .25f, "f4f2ec", .06f);
        }
        for (float s = 4; s < length - 2; s += MusicPlans.QuarterSpacing)
            Strip(surface, s - .12f, s + .12f, -MusicPlans.RoadHalf + .4f, MusicPlans.RoadHalf - .4f, "f4f2ec", .07f);
        foreach (var spot in MusicPlans.AllSpots())
        {
            var pad = MusicPlans.PadOf(spot);
            if (spot.Kind is MusicSpotKind.Low or MusicSpotKind.High)
                continue;
            Disc(surface, pad, MusicPlans.PadRadius - .25f, MusicPlans.PadRadius, "f4f2ec", .08f);
            Disc(surface, pad, 0, MusicPlans.PadRadius - .25f, PadColor(spot), .07f);
        }
        var paint = new MeshInstance3D
        {
            Name = "Paint",
            Mesh = surface.Commit(),
            MaterialOverride = new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true,
                Roughness = 1,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(paint);
        // The note signs of the bars: a little ball of each bar's colour stands on both ends of it.
        for (int bar = 0; bar < MusicPlans.Bars; bar++)
            foreach (int side in new[] { -1, 1 })
            {
                var top = stairs.BarTop(bar);
                var peg = new Vector3(side * (MusicPlans.BarHalf(bar) + .25f), top.Y + .1f, top.Z);
                Art.Ball(Solid, peg, new(.22f, .22f, .22f), "f6efe0");
            }
    }

    /// <summary>A piece of the road from <paramref name="s0"/> to <paramref name="s1"/> round it, across from a to b.</summary>
    private void Strip(SurfaceTool surface, float s0, float s1, float a, float b, string hex, float lift)
    {
        Vector2 Side(float s) => new(-MusicPlans.RoadWay(s).Y, MusicPlans.RoadWay(s).X);
        var p0 = MusicPlans.RoadAt(s0);
        var p1 = MusicPlans.RoadAt(s1);
        var corners = new[] { p0 + Side(s0) * a, p1 + Side(s1) * a, p1 + Side(s1) * b, p0 + Side(s0) * b };
        Polygon(surface, corners, hex, lift);
    }

    private void Rect(SurfaceTool surface, float x0, float z0, float x1, float z1, string hex, float lift) =>
        GroundCover.Rect(surface, ground, Frame, x0, z0, x1, z1, new Color(hex).SrgbToLinear(), .06f + lift * 3);

    private void Polygon(SurfaceTool surface, Vector2[] corners, string hex, float lift)
    {
        // The paint must not lie under the stairs, where it would show through their banks.
        if (corners.All(c => stairs.Top(c.X, c.Y) != null))
            return;
        GroundCover.Polygon(surface, ground, Frame, corners, new Color(hex).SrgbToLinear(), .06f + lift * 3);
    }

    private void Disc(SurfaceTool surface, Vector2 center, float r0, float r1, string hex, float lift)
    {
        const int sides = 20;
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.Tau / sides,
                a1 = (i + 1) * Mathf.Tau / sides;
            Vector2 On(float r, float a) => center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            var corners =
                r0 < .01f
                    ? new[] { center, On(r1, a0), On(r1, a1) }
                    : new[] { On(r0, a0), On(r1, a0), On(r1, a1), On(r0, a1) };
            Polygon(surface, corners, hex, lift);
        }
    }

    private void BuildGlows()
    {
        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color("ffd23f").SrgbToLinear() with { A = .7f },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        foreach (var spot in MusicPlans.AllSpots())
        {
            var surface = new SurfaceTool();
            surface.Begin(Mesh.PrimitiveType.Triangles);
            var pad = MusicPlans.PadOf(spot);
            if (stairs.Top(pad.X, pad.Y) is { } top)
            {
                // A pad on the stairs: a flat disc on their top.
                const int sides = 20;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.Tau / sides,
                        a1 = (i + 1) * Mathf.Tau / sides;
                    foreach (
                        var p in new[]
                        {
                            pad,
                            pad + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * MusicPlans.PadRadius,
                            pad + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * MusicPlans.PadRadius,
                        }
                    )
                        surface.AddVertex(new Vector3(p.X, (stairs.Top(p.X, p.Y) ?? top) + .07f, p.Y));
                }
            }
            else
                Disc(surface, pad, 0, MusicPlans.PadRadius, "ffffff", .13f);
            var glow = new MeshInstance3D
            {
                Name = $"Glow{spot.Kind}{spot.Index}",
                Mesh = surface.Commit(),
                MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            AddChild(glow);
            glows[spot] = glow;
        }
        var light = new StandardMaterial3D
        {
            AlbedoColor = new Color("fff6c0").SrgbToLinear() with { A = .65f },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        for (int bar = 0; bar < MusicPlans.Bars; bar++)
        {
            barLights[bar] = stairs.BarLight(bar, light);
            AddChild(barLights[bar]);
        }
    }

    // ---- The fence and the gate ----

    private void BuildFence()
    {
        const float A = MusicPlans.FenceAcross;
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
                "f6efe0",
                new Vector2(.4f, 1.2f)
            );
        }
        float near = MusicPlans.FenceNear,
            far = MusicPlans.FenceFar;
        Run(new(-A, near), new(-MusicPlans.GateHalf, near));
        Run(new(MusicPlans.GateHalf, near), new(A, near));
        Run(new(-A, near), new(-A, far));
        Run(new(A, near), new(A, far));
        Run(new(-A, far), new(A, far));
        // The gate: two posts and a beam with the eight coloured notes of the stairs.
        float post = MusicPlans.GateHalf + .3f;
        foreach (int side in new[] { -1, 1 })
        {
            Art.Block(Solid, At(side * post, near, 2.3f), new(.5f, 4.6f, .5f), "8a5a32");
            Obstacles.Box(Solid, At(side * post, near, 2.3f), new Vector3(.5f, 4.6f, .5f));
        }
        Art.Block(Solid, At(0, near, 4.7f), new(MusicPlans.GateHalf * 2 + 1.2f, .5f, .5f), "8a5a32");
        for (int i = 0; i < MusicPlans.Bars; i++)
        {
            // Seen coming in the notes rise from left to right, as on a stave.
            var note = new Node3D { Position = At((3.5f - i) * 1.3f, near, 5.3f + i * .14f) };
            Solid.AddChild(note);
            Art.Ball(note, Vector3.Zero, new(.55f, .42f, .2f), ToneStairs.BarColors[i]);
            Art.Block(note, new(-.24f, .55f, 0), new(.07f, 1.1f, .07f), "2a2a2e");
        }
    }

    // ---- The stage of the band ----

    private void BuildStage()
    {
        // The shell: a stage between the pads and the road, its back a half dome open to the glade.
        float x0 = 16.4f,
            x1 = 22.2f,
            z0 = 27.5f,
            z1 = 53;
        var shell = Tilted("Shell", new Vector2((x0 + x1) / 2, (z0 + z1) / 2), 6, -Mathf.Pi / 2);
        Art.Block(shell, new(0, .2f, 0), new(z1 - z0, .4f, x1 - x0), "e8d6a8");
        // The arch of the shell over its back wall, one band of white beams.
        Vector3 Arch(int i)
        {
            float a = Mathf.Pi * i / 16;
            return new Vector3(-Mathf.Cos(a) * (z1 - z0) / 2, 3.6f + Mathf.Sin(a) * 2.2f, -2.5f);
        }
        for (int i = 0; i < 16; i++)
            Art.Beam(shell, Arch(i), Arch(i + 1), .35f, "f6efe0");
        Art.Block(shell, new(0, 2.2f, -2.7f), new(z1 - z0, 4.4f, .2f), "c0396b");
        Obstacles.Box(Solid, At((x0 + x1) / 2, (z0 + z1) / 2, 1), new Vector3(x1 - x0, 2, z1 - z0));
        for (int i = 0; i < 5; i++)
        {
            var instrument = (Instrument)i;
            var seat = MusicPlans.SeatOf(i);
            var place = new Node3D { Name = $"Seat{instrument}", Position = At(seat, .4f) };
            AddChild(place);
            Art.Block(place, new(.6f, .3f, 0), new(.8f, .6f, .9f), Wood);
            var musician = MusicModels.Musician(instrument, 2.2f);
            musician.Rotation = new Vector3(0, -Mathf.Pi / 2, 0);
            place.AddChild(musician);
            musicians[i] = musician;
            var hands = MusicModels.Instrument(instrument, instrument == Instrument.Bass ? 1.3f : 1.4f);
            hands.Position = new Vector3(-1, .1f, 0);
            hands.Rotation = new Vector3(0, -Mathf.Pi / 2, 0);
            place.AddChild(hands);
            inHands[i] = hands;
        }
        // The nest of the blackbird's chicks on a post by the near end of the stage, and the big drum at its far end.
        var nestPost = Tilted("NestPost", MusicPlans.NestPad + new Vector2(4.4f, 0), 1);
        Art.Cylinder(nestPost, new(0, .8f, 0), .15f, .15f, 1.6f, Wood);
        var nest = MusicModels.Nest(1.4f, out chicks);
        nest.Position = new Vector3(0, 1.6f, 0);
        nestPost.AddChild(nest);
        box.Position = new Vector3(-.9f, 1.4f, 0);
        box.AddChild(MusicModels.MusicBox(.8f));
        Art.Block(box, new(0, -.04f, 0), new(.6f, .08f, .5f), Wood);
        nestPost.AddChild(box);
        var drum = Tilted("BigDrum", MusicPlans.DrumPad + new Vector2(4.6f, 0), 1.6f);
        var bigDrum = MusicModels.Instrument(Instrument.Drum, 3.2f);
        drum.AddChild(bigDrum);
        Obstacles.Trunk(Solid, At(MusicPlans.DrumPad + new Vector2(4.6f, 0)), 1.1f, 1.8f);
    }

    // ---- The shed of the instruments ----

    private void BuildShed()
    {
        float x = -19.5f,
            z0 = MusicPlans.ShedPad(0).Y - 2.3f,
            z1 = MusicPlans.ShedPad(4).Y + 2.3f;
        var shed = Tilted("Shed", new Vector2(x, (z0 + z1) / 2), 6, Mathf.Pi / 2);
        float length = z1 - z0;
        Art.Block(shed, new(0, 1.6f, -1.6f), new(length, 3.2f, .2f), "c98a4b");
        foreach (int end in new[] { -1, 1 })
            Art.Block(shed, new(end * length / 2, 1.6f, -.4f), new(.2f, 3.2f, 2.6f), "c98a4b");
        var roof = Art.Block(shed, new(0, 3.4f, -.3f), new(length + .6f, .2f, 3.4f), "8a3a2a");
        roof.RotationDegrees = new(-12, 0, 0);
        Obstacles.Box(Solid, At(x - .6f, (z0 + z1) / 2, 1.6f), new Vector3(2.6f, 3.2f, length));
        for (int i = 0; i < 5; i++)
        {
            var pad = MusicPlans.ShedPad(i);
            var shelf = new Node3D { Name = $"Shelf{i}", Position = At(pad.X - 4.3f, pad.Y, .7f) };
            AddChild(shelf);
            Art.Block(shelf, new(0, -.08f, 0), new(1.2f, .14f, 1.6f), Wood);
            var instrument = MusicModels.Instrument((Instrument)i, (Instrument)i == Instrument.Bass ? .7f : .9f);
            instrument.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
            shelf.AddChild(instrument);
            onShelf[i] = instrument;
        }
    }

    // ---- The woodpecker's tree and its stump ----

    private void BuildWoodpecker()
    {
        var at = MusicPlans.StumpPad + new Vector2(-6, 0);
        var tree = Tilted("WoodpeckerTree", at, 2);
        Art.Cylinder(tree, new(0, 2.5f, 0), .8f, .6f, 5, "8a8478");
        Art.Ball(tree, new(0, 6, 0), new(4.6f, 3.2f, 4.6f), "4f9a3c");
        Art.Ball(tree, new(.6f, 2.8f, .6f), new(.5f, .6f, .3f), "2a1d12");
        Obstacles.Trunk(Solid, At(at), .8f, 5);
        drummer.Position = new Vector3(.75f, 3.2f, .1f);
        tree.AddChild(drummer);
        var bird = MusicModels.Musician(Instrument.Drum, .9f);
        bird.Position = new Vector3(0, -.3f, 0);
        bird.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
        drummer.AddChild(bird);
        // The stump drum beside the pad, as high as a wheel: the car taps on it.
        var stump = Tilted("StumpDrum", MusicPlans.StumpPad + new Vector2(-3, 0), 1);
        Art.Cylinder(stump, new(0, .4f, 0), .9f, 1, .8f, "7a5232");
        Art.Cylinder(stump, new(0, .81f, 0), .85f, .85f, .02f, "e0c08a");
        Obstacles.Trunk(Solid, At(MusicPlans.StumpPad + new Vector2(-3, 0)), .9f, .8f);
    }

    // ---- By the gate ----

    private void BuildGateSide()
    {
        // Bedřich's music stand.
        var stand = Tilted("MusicStand", MusicPlans.MusicStand, .5f, Mathf.Pi);
        Art.Cylinder(stand, new(0, .6f, 0), .04f, .04f, 1.2f, "2a2a2e");
        var sheet = Art.Block(stand, new(0, 1.3f, 0), new(.8f, .55f, .04f), "f6efe0");
        sheet.RotationDegrees = new(-20, 0, 0);
        for (int i = 0; i < 4; i++)
            Art.Ball(stand, new(-.25f + i * .17f, 1.2f + i * .06f, -.05f), new(.08f, .06f, .02f), "2a2a2e");
        // The singing animals on their bench, beside their pad.
        var bench = Tilted("AnimalBench", MusicPlans.AnimalsPad + new Vector2(-5.2f, 0), 2.5f, -Mathf.Pi / 2);
        Art.Block(bench, new(0, .25f, 0), new(4.4f, .5f, 1.8f), Wood);
        for (int i = 0; i < 6; i++)
        {
            var animal = MusicModels.Animal((SingingAnimal)i, .9f);
            animal.Position = new Vector3(-1.75f + (i % 3) * 1.75f, .5f, i < 3 ? -.45f : .45f);
            bench.AddChild(animal);
            waitingAnimals[i] = animal;
        }
        Obstacles.Box(Solid, At(MusicPlans.AnimalsPad + new Vector2(-5.2f, 0), .5f), new Vector3(1.8f, 1, 4.4f));
        // The tortoise and the hare, each by its pad, and a heart between them for "just right".
        var tortoise = Tilted("Tortoise", MusicPlans.TortoisePad + new Vector2(-3.6f, -.6f), 1, Mathf.Pi);
        tortoise.AddChild(MusicModels.Tortoise(1.3f));
        var hare = Tilted("Hare", MusicPlans.HarePad + new Vector2(3.6f, -.6f), 1, Mathf.Pi);
        hare.AddChild(MusicModels.Hare(1.6f));
        // The tempo board by the start of the singing road: the tortoise, the heart and the hare on it.
        var board = Tilted("TempoBoard", new Vector2(4.5f, MusicPlans.RoadNear + 4.2f), 1, Mathf.Pi);
        Art.Block(board, new(0, 1.9f, 0), new(3.4f, 1.2f, .1f), "f6efe0");
        foreach (int side in new[] { -1, 1 })
            Art.Cylinder(board, new(side * 1.4f, .9f, 0), .06f, .06f, 1.8f, Wood);
        var small = MusicModels.Tortoise(.6f);
        small.Position = new Vector3(1.1f, 1.6f, -.1f);
        board.AddChild(small);
        Art.Ball(board, new(0, 1.95f, -.08f), new(.4f, .36f, .06f), "e2463b");
        var smallHare = MusicModels.Hare(.6f);
        smallHare.Position = new Vector3(-1.1f, 1.5f, -.1f);
        board.AddChild(smallHare);
        // The flag of a full card of music by the gate.
        flag.Position = At(-MusicPlans.GateHalf - 1.5f, MusicPlans.FenceNear + 1);
        AddChild(flag);
        Art.Cylinder(flag, new Vector3(0, 3.5f, 0), .07f, .05f, 7, "d9d6cf");
        var cloth = new Node3D { Position = new Vector3(0, 6.3f, 0) };
        flag.AddChild(cloth);
        Art.Block(cloth, new Vector3(0, 0, .95f), new Vector3(.04f, 1.2f, 1.9f), "2a2a2e");
        for (int i = 0; i < 4; i++)
        {
            var note = new Vector3(.05f, -.3f + i * .2f, .3f + i * .4f);
            Art.Ball(cloth, note, new(.06f, .25f, .3f), ToneStairs.BarColors[i * 2]);
        }
    }

    private void BuildBushes()
    {
        for (int i = 0; i < MusicPlans.Bushes; i++)
        {
            var at = MusicPlans.BushAt(i);
            var bush = MusicModels.Bush(1.3f, i);
            bush.Position = At(at);
            Solid.AddChild(bush);
        }
    }
}
