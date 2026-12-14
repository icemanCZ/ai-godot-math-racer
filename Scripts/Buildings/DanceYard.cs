using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Characters;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// A sound of the dance meadow. None is a recorded or generated sound: the game's voice says each one, as a child would
/// say it (a balloon "puf", a tap "ťuk").
/// </summary>
internal enum DanceSound
{
    Knock,
    Pop,
    Tap,
    Whoosh,
    Clap,
}

/// <summary>
/// The dance meadow of the centipede dancer (<c>docs/DANCE_PLAN.md</c>): a yard behind a low fence with a wide gate, the
/// heart on its left post and the pencil on its right; in the middle the dance floor of 5 × 5 tiles that can glow; on
/// the left the shoe shop by the gate, the racks of the heart and of the pencil and the basket along the fence, and the
/// mirror gate in the lane between them and the floor; on the right the balloon lane; across the far side the six
/// boards, the stage with the butterfly and the great mirror, and the guests' bench. Every place the car stops at is a
/// pad that can glow gold. The ground is not levelled. The node stands at <see cref="DanceSite.Road"/>, turned by
/// <see cref="DanceSite.Yaw"/>, so its frame is the yard's (X across, Z along).
/// </summary>
public partial class DanceYard : Node3D
{
    private static readonly RescueAnimal[] Guests =
    {
        RescueAnimal.Hedgehog,
        RescueAnimal.Bunny,
        RescueAnimal.Fox,
        RescueAnimal.Duck,
        RescueAnimal.Bunny,
    };

    private static readonly string[] BalloonHex = { "e0433a", "f2c933", "3a74d8", "4f9a3c", "f59ac0", "9a5ad0" };

    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly Dictionary<DanceSpot, MeshInstance3D> glows = new();
    private readonly MeshInstance3D[] tiles = new MeshInstance3D[DancePlans.Tiles];
    private readonly StandardMaterial3D[] tileLights = new StandardMaterial3D[DancePlans.Tiles];
    private readonly float[] tileGlow = new float[DancePlans.Tiles];
    private readonly Node3D[] balloons = new Node3D[DancePlans.Cones];
    private readonly float[] balloonRise = new float[DancePlans.Cones];
    private readonly Node3D[] shelves = new Node3D[DancePlans.Racks];
    private readonly int[] shelfCounts = { -1, -1, -1 };
    private readonly Node3D[] boardFaces = new Node3D[DancePlans.Boards];
    private readonly string[] boardKeys = new string[DancePlans.Boards];
    private readonly Node3D[] ribbons = new Node3D[DancePlans.Seats];
    private readonly Node3D mirror = new() { Name = "MirrorFace", Visible = false };
    private readonly Node3D secondWing = new() { Name = "SecondWing", Visible = false };
    private readonly Node3D pup = new() { Name = "DancePup", Visible = false };
    private readonly Node3D goal = new() { Name = "DanceGoal", Visible = false };
    private readonly Node3D[] pots = new Node3D[2];
    private readonly Node3D flag = new() { Name = "CardFlag", Visible = false };
    private HashSet<DanceSpot> glowing = new();
    private HashSet<int> goldTiles = new();
    private float time;
    private float blink;
    private DanceSpot? blinkSpot;
    private float tileBlink;
    private int blinkTile = -1;
    private bool blinkRed;
    private int lit = -1;

    internal DanceSite Site { get; }

    /// <summary>Says a sound of the yard aloud; the game sets it.</summary>
    internal Action<DanceSound>? Sounded { get; set; }

    /// <summary>The fence, the shop, the racks, the boards and the stage, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The stamps of the card, for the pup (<see cref="DancePlans.Lessons"/> bring it).</summary>
    internal int Stamps { get; set; }

    /// <summary>A full card lights the tiles under the car.</summary>
    internal bool Glowing { get; set; }

    internal bool FlagShown => flag.Visible;

    internal bool MirrorShown => mirror.Visible;

    /// <summary>The spots that glow gold now, and the gold tiles, for the checks.</summary>
    internal IReadOnlyCollection<DanceSpot> GlowingSpots => glowing;

    internal IReadOnlyCollection<int> GoldTiles => goldTiles;

    /// <summary>Whether the pup of the program shows, for the checks.</summary>
    internal bool PupShown => pup.Visible;

    internal DanceYard(DanceSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "DanceYard";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        BuildPaint();
        BuildGlows();
        BuildFence();
        BuildShop();
        BuildMirror();
        BuildLane();
        BuildFarSide();
        BuildFloorThings();
        BuildFlag();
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

    internal void Glow(IEnumerable<DanceSpot> spots) => glowing = spots.ToHashSet();

    internal void Blink(DanceSpot spot)
    {
        blinkSpot = spot;
        blink = 2.4f;
    }

    /// <summary>The tiles that glow gold: the next one of a dance, or the tiles by the dancer.</summary>
    internal void GlowTiles(IEnumerable<int> gold) => goldTiles = gold.Where(t => t >= 0).ToHashSet();

    /// <summary>A tile blinks for a moment: red where a step went wrong, gold where it should have gone.</summary>
    internal void BlinkTile(int tile, bool red)
    {
        blinkTile = tile;
        blinkRed = red;
        tileBlink = 1.8f;
    }

    /// <summary>The tile under the car, which a full card lights in turn (−1 none).</summary>
    internal void LightUnder(Vector2? car)
    {
        int tile = car is { } p ? DancePlans.TileUnder(p) : -1;
        if (tile >= 0 && tile != lit)
            tileGlow[tile] = 1;
        lit = tile;
    }

    internal void Knock() => Sounded?.Invoke(DanceSound.Knock);

    internal void SetComplete(bool complete) => flag.Visible = complete;

    /// <summary>The balloons: one released flies up and is gone.</summary>
    internal void ShowBalloons(Func<int, bool> released)
    {
        for (int i = 0; i < DancePlans.Cones; i++)
        {
            bool gone = released(i);
            if (gone && balloonRise[i] == 0)
            {
                balloonRise[i] = .01f;
                Sounded?.Invoke(DanceSound.Pop);
            }
            if (!gone)
                balloonRise[i] = 0;
        }
    }

    /// <summary>How many things lie on each rack (none to six): the shoes of the heart, of the pencil, the basket.</summary>
    internal void ShowRacks(IReadOnlyList<int> counts)
    {
        for (int r = 0; r < DancePlans.Racks && r < counts.Count; r++)
        {
            int count = Math.Min(6, counts[r]);
            if (count == shelfCounts[r])
                continue;
            shelfCounts[r] = count;
            foreach (var child in shelves[r].GetChildren())
            {
                shelves[r].RemoveChild(child);
                child.QueueFree();
            }
            for (int k = 0; k < count; k++)
            {
                var thing = r switch
                {
                    0 => k % 2 == 0 ? DanceModels.Shoe(true, 1.1f) : DanceModels.Glove(true, 1.1f),
                    1 => k % 2 == 0 ? DanceModels.Shoe(false, 1.1f) : DanceModels.Glove(false, 1.1f),
                    _ => k % 2 == 0 ? DanceModels.Sock(1.1f) : DanceModels.Cap(1.1f),
                };
                thing.Position = new Vector3(0, (k / 3) * .7f, (k % 3 - 1) * .8f);
                // The things look out of the rack, toward the floor (−X of the frame).
                thing.Rotation = new Vector3(0, -Mathf.Pi / 2, 0);
                shelves[r].AddChild(thing);
            }
        }
    }

    /// <summary>
    /// What the six boards show: the four pictures of a story (<paramref name="story"/> ≥ 0) with a gold frame on those
    /// read, or numbers (−1 a gap), or nothing.
    /// </summary>
    internal void ShowBoards(int story, Func<int, bool> read, int[]? numbers)
    {
        for (int b = 0; b < DancePlans.Boards; b++)
        {
            string key =
                story >= 0 ? $"s{story}:{(b < DancePlans.StoryPictures ? read(b) : false)}"
                : numbers != null ? $"n{numbers[b]}"
                : "";
            if (key == boardKeys[b])
                continue;
            boardKeys[b] = key;
            var face = boardFaces[b];
            foreach (var child in face.GetChildren())
            {
                face.RemoveChild(child);
                child.QueueFree();
            }
            if (story >= 0 && b < DancePlans.StoryPictures)
            {
                var picture = DanceModels.StoryPicture(story, b);
                picture.Scale = Vector3.One * 1.3f;
                face.AddChild(picture);
                if (read(b))
                    Art.Block(face, new(0, 1.1f, .04f), new(1.9f, .12f, .02f), "ffc928");
            }
            else if (numbers != null && numbers[b] >= 0)
            {
                var number = DanceModels.NumberBoard(numbers[b], false, 2.2f);
                number.Position = new Vector3(0, -.85f, .02f);
                face.AddChild(number);
            }
        }
    }

    /// <summary>The ribbons the guests got.</summary>
    internal void ShowRibbons(Func<int, bool> has)
    {
        for (int s = 0; s < DancePlans.Seats; s++)
            ribbons[s].Visible = has(s);
    }

    internal void ShowButterfly(bool both) => secondWing.Visible = both;

    /// <summary>The mirror gate shines (and turns what is driven through it) only in the lessons that use it.</summary>
    internal void ShowMirror(bool on) => mirror.Visible = on;

    /// <summary>The pup of the program: where it stands on the floor and which way it looks, or hidden.</summary>
    internal void ShowPup((Vector2 Point, Vector2 Direction)? at)
    {
        pup.Visible = at != null;
        if (at is not { } shown)
            return;
        pup.Position = At(shown.Point, .05f);
        pup.Rotation = new Vector3(0, YawOf(shown.Direction), 0);
    }

    /// <summary>The flower the pup walks to, and the flower pots in its way (tiles; −1 none).</summary>
    internal void ShowGoal(int goalTile, IReadOnlyList<int> potTiles)
    {
        goal.Visible = goalTile >= 0;
        if (goalTile >= 0)
            goal.Position = At(DancePlans.TileAt(goalTile));
        for (int i = 0; i < pots.Length; i++)
        {
            bool shown = i < potTiles.Count && potTiles[i] >= 0;
            pots[i].Visible = shown;
            if (shown)
                pots[i].Position = At(DancePlans.TileAt(potTiles[i]));
        }
    }

    internal void Tick(float delta)
    {
        time += delta;
        blink = Mathf.Max(0, blink - delta);
        tileBlink = Mathf.Max(0, tileBlink - delta);
        foreach (var (spot, glow) in glows)
        {
            bool blinking = blink > 0 && blinkSpot == spot && Mathf.PosMod(blink * 3, 1) < .5f;
            glow.Visible = glowing.Contains(spot) || blinking;
        }
        bool pulse = Mathf.PosMod(time * 1.5f, 1) < .7f;
        for (int t = 0; t < DancePlans.Tiles; t++)
        {
            tileGlow[t] = Mathf.Max(0, tileGlow[t] - delta * .6f);
            bool blinking = tileBlink > 0 && blinkTile == t && Mathf.PosMod(tileBlink * 3, 1) < .5f;
            Color? color =
                blinking ? (blinkRed ? new Color("e0433a") : new Color("ffd23f"))
                : goldTiles.Contains(t) && pulse ? new Color("ffd23f")
                : Glowing && tileGlow[t] > 0 ? Color.FromHsv(Mathf.PosMod(t * .13f + time * .1f, 1), .6f, 1)
                : null;
            tiles[t].Visible = color != null;
            if (color is { } c)
                tileLights[t].AlbedoColor = c.SrgbToLinear() with
                {
                    A = blinking || goldTiles.Contains(t) ? .7f : .55f * Mathf.Min(1, tileGlow[t] * 2),
                };
        }
        for (int i = 0; i < DancePlans.Cones; i++)
        {
            var balloon = balloons[i];
            if (balloonRise[i] <= 0)
            {
                balloon.Visible = true;
                balloon.Position = new Vector3(Mathf.Sin(time * 1.3f + i) * .06f, 0, 0);
                continue;
            }
            balloonRise[i] = Mathf.Min(30, balloonRise[i] + delta * 6);
            balloon.Position = new Vector3(0, balloonRise[i], 0);
            balloon.Visible = balloonRise[i] < 30;
        }
        // The pup's legs patter while it shows.
        if (pup.Visible)
            pup.GetChild<Node3D>(0).Position = new Vector3(0, Mathf.Abs(Mathf.Sin(time * 12)) * .06f, 0);
    }

    /// <summary>A balloon passed on the wrong side bobs.</summary>
    internal void Bob(int cone)
    {
        if (cone >= 0 && cone < DancePlans.Cones)
            balloonRise[cone] = 0;
        Sounded?.Invoke(DanceSound.Knock);
    }

    // ---- The paint on the ground ----

    private void BuildPaint()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        const float A = DancePlans.FenceAcross;
        Rect(surface, -A, DancePlans.FenceNear, A, DancePlans.FenceFar, "b9d68a", .03f);
        Rect(surface, -DancePlans.GateHalf, 2.5f, DancePlans.GateHalf, DancePlans.FenceNear, "d9cdb4", .04f);
        // The balloon lane and the mirror lane, sandy.
        Rect(surface, -27, 11, -15, 47, "e6dcc4", .04f);
        Rect(surface, DancePlans.MirrorFrom - 1, 12, DancePlans.MirrorTo + 1, 44, "e6dcc4", .04f);
        // The dance floor: a frame and tiles of light and dark wood.
        float near = DancePlans.FloorNear;
        Rect(surface, -10.6f, near - .6f, 10.6f, near + 20.6f, "7a5232", .05f);
        for (int t = 0; t < DancePlans.Tiles; t++)
        {
            var c = DancePlans.TileAt(t);
            bool dark = (t % DancePlans.Columns + t / DancePlans.Columns) % 2 == 1;
            Rect(
                surface,
                c.X - 1.95f,
                c.Y - 1.95f,
                c.X + 1.95f,
                c.Y + 1.95f,
                dark ? DanceModels.FloorDark : DanceModels.Floor,
                .07f
            );
        }
        // The arrow of the mirror gate: it turns only what drives through it away from the gate.
        float m = DancePlans.MirrorMiddle;
        Rect(surface, m - .3f, DancePlans.MirrorAlong - 6, m + .3f, DancePlans.MirrorAlong - 2.5f, "fbfbf7", .06f);
        for (int i = 0; i < 6; i++)
        {
            float w = 1.4f - i * .24f;
            float z = DancePlans.MirrorAlong - 2.5f + i * .2f;
            Rect(surface, m - w, z, m + w, z + .2f, "fbfbf7", .06f);
        }
        foreach (var spot in DancePlans.AllSpots())
        {
            var color = spot.Kind switch
            {
                DanceSpotKind.Counter => "f5b8c8",
                DanceSpotKind.Rack => spot.Index switch
                {
                    0 => "f3a39c",
                    1 => "f7e08a",
                    _ => "e3e6ea",
                },
                DanceSpotKind.Board => "cfe3f3",
                DanceSpotKind.Seat => "e8d6f2",
                DanceSpotKind.Talk => "c9e8a6",
                _ => "f2d6e4",
            };
            var (pad, half) = (DancePlans.PadOf(spot), DancePlans.HalfOf(spot));
            Rect(surface, pad.X - half.X, pad.Y - half.Y, pad.X + half.X, pad.Y + half.Y, "f4f2ec", .06f);
            Rect(
                surface,
                pad.X - half.X + .2f,
                pad.Y - half.Y + .2f,
                pad.X + half.X - .2f,
                pad.Y + half.Y - .2f,
                color,
                .08f
            );
            // Before a board or a seat, two footprints facing it: stand here and look at the row.
            if (DancePlans.Faces(spot))
                foreach (int side in new[] { -1, 1 })
                {
                    float x = pad.X + side * .45f;
                    Rect(surface, x - .25f, pad.Y - .9f, x + .25f, pad.Y + .4f, "6b6f76", .09f);
                    Rect(surface, x - .2f, pad.Y + .5f, x + .2f, pad.Y + .8f, "6b6f76", .09f);
                }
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

    private void Rect(SurfaceTool surface, float x0, float z0, float x1, float z1, string hex, float lift) =>
        GroundCover.Rect(surface, ground, Frame, x0, z0, x1, z1, new Color(hex).SrgbToLinear(), .06f + lift * 3);

    /// <summary>A gold patch over each pad, and a light over each tile, shown when a lesson wants them.</summary>
    private void BuildGlows()
    {
        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color("ffd23f").SrgbToLinear() with { A = .75f },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        foreach (var spot in DancePlans.AllSpots())
        {
            var (pad, half) = (DancePlans.PadOf(spot), DancePlans.HalfOf(spot));
            var surface = new SurfaceTool();
            surface.Begin(Mesh.PrimitiveType.Triangles);
            Rect(surface, pad.X - half.X, pad.Y - half.Y, pad.X + half.X, pad.Y + half.Y, "ffffff", .1f);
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
        for (int t = 0; t < DancePlans.Tiles; t++)
        {
            var c = DancePlans.TileAt(t);
            var surface = new SurfaceTool();
            surface.Begin(Mesh.PrimitiveType.Triangles);
            Rect(surface, c.X - 1.9f, c.Y - 1.9f, c.X + 1.9f, c.Y + 1.9f, "ffffff", .11f);
            tileLights[t] = new StandardMaterial3D
            {
                AlbedoColor = new Color(1, 1, 1, .6f),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            tiles[t] = new MeshInstance3D
            {
                Name = $"Tile{t}",
                Mesh = surface.Commit(),
                MaterialOverride = tileLights[t],
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            AddChild(tiles[t]);
        }
    }

    // ---- The fence, the shop, the mirror, the lane, the far side and the flag ----

    private void BuildFence()
    {
        const float A = DancePlans.FenceAcross;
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
                "f59ac0",
                new Vector2(.4f, 1.2f)
            );
        }
        Run(new(-A, DancePlans.FenceNear), new(-DancePlans.GateHalf, DancePlans.FenceNear));
        Run(new(DancePlans.GateHalf, DancePlans.FenceNear), new(A, DancePlans.FenceNear));
        Run(new(-A, DancePlans.FenceNear), new(-A, DancePlans.FenceFar));
        Run(new(A, DancePlans.FenceNear), new(A, DancePlans.FenceFar));
        Run(new(-A, DancePlans.FenceFar), new(A, DancePlans.FenceFar));
        // The gate: the heart on the left post (+X, seen coming in) and the pencil on the right one.
        float post = DancePlans.GateHalf + .3f;
        foreach (int side in new[] { -1, 1 })
            Art.Block(Solid, At(side * post, DancePlans.FenceNear, 2.3f), new(.5f, 4.6f, .5f), "8a5a32");
        var beamAt = At(0, DancePlans.FenceNear, 4.7f);
        Art.Block(Solid, beamAt, new(DancePlans.GateHalf * 2 + 1.2f, .5f, .5f), "f59ac0");
        var heart = DanceModels.HeartSign(2.4f);
        heart.Position = At(post, DancePlans.FenceNear, 5.6f);
        // The signs face the road, so that they are seen coming in: turned to look along −Z.
        heart.Rotation = new Vector3(0, Mathf.Pi, 0);
        Solid.AddChild(heart);
        var pencil = DanceModels.PencilSign(2.4f);
        pencil.Position = At(-post, DancePlans.FenceNear, 5.6f);
        pencil.Rotation = new Vector3(0, Mathf.Pi, 0);
        Solid.AddChild(pencil);
    }

    /// <summary>The shoe shop by the gate with its counter, and the racks of the heart, the pencil and the basket.</summary>
    private void BuildShop()
    {
        // The shop looks across the yard (−X), its counter before it.
        var shop = Tilted("Shop", DancePlans.Shop, 2.5f, -Mathf.Pi / 2);
        Art.Block(shop, new(0, 1.5f, .4f), new(5, 3, 3.2f), "fbf1e0");
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(shop, new(side * 1.4f, 3.45f, .4f), new(3.2f, .2f, 3.8f), "e0433a");
            roof.RotationDegrees = new(0, 0, side * -28);
        }
        Art.Block(shop, new(0, 2.3f, 2.2f), new(5.2f, .12f, 1.2f), "f59ac0");
        Art.Block(shop, new(0, .55f, 2.3f), new(4.6f, 1.1f, .8f), DanceModels.Wood);
        for (int i = 0; i < 4; i++)
        {
            var thing = i % 2 == 0 ? DanceModels.Shoe(i < 2, 1) : DanceModels.Glove(i < 2, 1);
            thing.Position = new Vector3(-1.5f + i, 1.12f, 2.3f);
            shop.AddChild(thing);
        }
        Obstacles.Box(Solid, At(DancePlans.Shop, 1.5f), new Vector3(3.4f, 3, 5.2f), basis);
        for (int r = 0; r < DancePlans.Racks; r++)
        {
            var at = DancePlans.RackAt(r);
            var rack = Tilted($"Rack{r}", at, 1.5f, -Mathf.Pi / 2);
            string color = r switch
            {
                0 => DanceModels.Heart,
                1 => DanceModels.Pencil,
                _ => "a3a3a0",
            };
            for (int level = 0; level < 2; level++)
                Art.Block(rack, new(0, .6f + level * .7f, 0), new(3, .1f, 1.2f), color);
            foreach (int side in new[] { -1, 1 })
                Art.Block(rack, new(side * 1.45f, 1.1f, 0), new(.12f, 2.2f, 1.2f), DanceModels.Wood);
            Art.Block(rack, new(0, 2.6f, -.4f), new(1.6f, 1.6f, .08f), "fbf6ea");
            Art.Block(rack, new(0, 1.6f, -.4f), new(.1f, .8f, .1f), DanceModels.Wood);
            var sign = r switch
            {
                0 => DanceModels.HeartSign(2.2f),
                1 => DanceModels.PencilSign(2.2f),
                _ => DanceModels.Sock(2.4f),
            };
            sign.Position = new Vector3(0, 2.6f, -.3f);
            if (r == 2)
                sign.Rotation = new Vector3(Mathf.Pi / 2, 0, 0);
            rack.AddChild(sign);
            shelves[r] = new Node3D { Name = $"Shelf{r}", Position = At(at, .7f) };
            AddChild(shelves[r]);
            Obstacles.Box(Solid, At(at, 1.1f), new Vector3(1.2f, 2.2f, 3), basis);
        }
        ShowRacks(new int[DancePlans.Racks]);
    }

    /// <summary>The mirror gate: two posts and a beam with stars, and between them the shining face of the mirror.</summary>
    private void BuildMirror()
    {
        float a = DancePlans.MirrorAlong;
        foreach (float x in new[] { DancePlans.MirrorFrom - .4f, DancePlans.MirrorTo + .4f })
        {
            Art.Block(Solid, At(x, a, 1.8f), new(.4f, 3.6f, .4f), "9a5ad0");
            Obstacles.Box(Solid, At(x, a, 1.8f), new Vector3(.4f, 3.6f, .4f));
        }
        var beam = At(DancePlans.MirrorMiddle, a, 3.8f);
        Art.Block(Solid, beam, new(DancePlans.MirrorTo - DancePlans.MirrorFrom + 1.4f, .4f, .4f), "9a5ad0");
        for (int i = 0; i < 3; i++)
            Art.Ball(Solid, beam + new Vector3(-1.5f + i * 1.5f, .45f, 0), new(.3f, .3f, .1f), "ffd23f");
        mirror.Position = At(DancePlans.MirrorMiddle, a, 1.8f);
        AddChild(mirror);
        var face = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(DancePlans.MirrorTo - DancePlans.MirrorFrom, 3.4f, .05f) },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color("cfe6ff", .55f),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                Metallic = 1,
                Roughness = .05f,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        mirror.AddChild(face);
    }

    /// <summary>The balloon lane: six cones with balloons of six colours.</summary>
    private void BuildLane()
    {
        for (int i = 0; i < DancePlans.Cones; i++)
        {
            var (cone, balloon) = DanceModels.Cone(Solid, At(DancePlans.ConeAt(i)), BalloonHex[i]);
            balloons[i] = balloon;
            Obstacles.Box(Solid, cone.Position + new Vector3(0, .45f, 0), new Vector3(.6f, .9f, .6f));
        }
    }

    /// <summary>The six boards, the stage with the butterfly and the great mirror, and the guests' bench.</summary>
    private void BuildFarSide()
    {
        for (int b = 0; b < DancePlans.Boards; b++)
        {
            var at = DancePlans.BoardAt(b);
            // A board looks toward the floor and the gate (−Z of the frame).
            var board = Tilted($"Board{b}", at, 1.2f, Mathf.Pi);
            foreach (int side in new[] { -1, 1 })
                Art.Block(board, new(side * 1.1f, 1.4f, 0), new(.14f, 2.8f, .14f), DanceModels.Wood);
            Art.Block(board, new(0, 2.2f, 0), new(2.3f, 2.3f, .1f), "fbf6ea");
            boardFaces[b] = new Node3D { Name = $"BoardFace{b}", Position = new Vector3(0, 2.2f, .06f) };
            board.AddChild(boardFaces[b]);
            Obstacles.Box(Solid, At(at, 1.4f), new Vector3(2.4f, 2.8f, .4f), basis);
        }
        ShowBoards(-1, _ => false, null);
        // The stage: a platform, a back wall with the great mirror, lanterns and the butterfly.
        var stage = Tilted("Stage", DancePlans.StageAt, 4, Mathf.Pi);
        Art.Block(stage, new(0, .3f, 0), new(12, .6f, 6), DanceModels.Wood);
        Art.Block(stage, new(0, 2.8f, -3.6f), new(12, 5.6f, .3f), "9a5ad0");
        var great = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(DancePlans.GreatMirrorHalf * 2, 3.6f, .06f) },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color("dfeefc"),
                Metallic = 1,
                Roughness = .04f,
            },
            Position = new Vector3(0, 2.9f, -3.4f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        stage.AddChild(great);
        for (int i = 0; i < 5; i++)
        {
            Art.Cylinder(stage, new(-5 + i * 2.5f, 5.9f, -3.4f), .01f, .01f, .6f, "2a2c30");
            Art.Lamp(stage, new(-5 + i * 2.5f, 5.5f, -3.4f), new(.5f, .55f, .5f), i % 2 == 0 ? "ffd23f" : "f59ac0");
        }
        var butterfly = new Node3D { Name = "Butterfly", Position = new Vector3(0, 2.6f, -1.5f) };
        stage.AddChild(butterfly);
        Art.Cylinder(butterfly, new(0, -1, 0), .05f, .05f, 2, "2a2c30");
        Art.Ball(butterfly, new(0, 0, 0), new(.12f, .5f, .12f), "2a2c30");
        var wing = DanceModels.Wing(true, 2);
        butterfly.AddChild(wing);
        var other = DanceModels.Wing(false, 2);
        secondWing.AddChild(other);
        butterfly.AddChild(secondWing);
        Obstacles.Box(Solid, At(DancePlans.StageAt, .3f), new Vector3(12, .6f, 6), basis);
        // The bench and its five guests, who look toward the floor.
        var first = DancePlans.SeatAt(0);
        var last = DancePlans.SeatAt(DancePlans.Seats - 1);
        GroundRun.Boxes(
            Solid,
            At,
            new(first.X + 2, first.Y),
            new(last.X - 2, last.Y),
            5,
            new[] { .5f },
            new Vector2(1.2f, .12f),
            DanceModels.Wood,
            new Vector2(1.2f, 1)
        );
        for (int s = 0; s < DancePlans.Seats; s++)
        {
            var at = DancePlans.SeatAt(s);
            var guest = RescueModels.Animal(this, Guests[s], 1.1f);
            guest.Position = At(at, .55f);
            guest.Rotation = new Vector3(0, Mathf.Pi, 0);
            ribbons[s] = DanceModels.Ribbon(1.6f);
            ribbons[s].Position = At(at, 2.1f) + new Vector3(0, 0, -.3f);
            ribbons[s].Visible = false;
            AddChild(ribbons[s]);
            Obstacles.Box(Solid, At(at, .5f), new Vector3(1.6f, 1, 1.2f));
        }
    }

    /// <summary>The pup of the program, the flower it walks to and two flower pots, hidden until a lesson wants them.</summary>
    private void BuildFloorThings()
    {
        var body = new Node3D { Scale = Vector3.One * 2.4f };
        CentipedeLetModel.Build(body);
        pup.AddChild(body);
        AddChild(pup);
        Art.Cylinder(goal, new(0, .6f, 0), .06f, .06f, 1.2f, "4f9a3c");
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.Tau / 6;
            Art.Ball(goal, new(Mathf.Sin(angle) * .35f, 1.3f, Mathf.Cos(angle) * .35f), new(.3f, .3f, .3f), "f59ac0");
        }
        Art.Ball(goal, new(0, 1.3f, 0), new(.28f, .28f, .28f), "ffd23f");
        AddChild(goal);
        for (int i = 0; i < pots.Length; i++)
        {
            pots[i] = new Node3D { Name = $"Pot{i}", Visible = false };
            Art.Cylinder(pots[i], new(0, .45f, 0), .7f, .9f, .9f, "c76b3c");
            Art.Ball(pots[i], new(0, 1.3f, 0), new(.9f, .8f, .9f), "4f9a3c");
            Art.Ball(pots[i], new(.3f, 1.7f, .2f), new(.25f, .25f, .25f), "e0433a");
            AddChild(pots[i]);
        }
    }

    /// <summary>A pole by the gate with a pink flag and a heart on it: the full card.</summary>
    private void BuildFlag()
    {
        flag.Position = At(-DancePlans.GateHalf - 1.5f, DancePlans.FenceNear + 1);
        AddChild(flag);
        Art.Cylinder(flag, new Vector3(0, 3.5f, 0), .07f, .05f, 7, "d9d6cf");
        var cloth = new Node3D { Position = new Vector3(0, 6.3f, 0) };
        flag.AddChild(cloth);
        Art.Block(cloth, new Vector3(0, 0, .95f), new Vector3(.04f, 1.2f, 1.9f), "f59ac0");
        var heart = DanceModels.HeartSign(1.2f);
        heart.Position = new Vector3(.05f, 0, .95f);
        heart.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
        cloth.AddChild(heart);
    }
}
