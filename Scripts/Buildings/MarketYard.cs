using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// A sound of the garden and market. None is a recorded or generated sound: the game's voice says each one, as a child
/// would say it (a coin "cink", a bumblebee "bzzz").
/// </summary>
internal enum MarketSound
{
    Knock,
    Coin,
    Splash,
    Buzz,
    Pick,
}

/// <summary>
/// The garden and market of the hamster stallholder (<c>docs/MARKET_PLAN.md</c>): a yard behind a low fence with a wide
/// gate; on the left the garden, with the well and the apple and pear trees by the near fence, six beds, a box of four
/// flowers and three crates under a roof; on the right four stalls along the fence, each with its seller, and the child's
/// own stall under a cover; across the far side five boxes for the coins and the hamster's own stall. Every place the car
/// stops at is a pad that can glow gold. The ground is not levelled. The node stands at <see cref="MarketSite.Road"/>,
/// turned by <see cref="MarketSite.Yaw"/>, so its frame is the yard's (X across, Z along).
/// </summary>
public partial class MarketYard : Node3D
{
    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly Dictionary<MarketSpot, MeshInstance3D> glows = new();
    private readonly Node3D[] beds = new Node3D[MarketPlans.Beds];
    private readonly string[] bedKeys = new string[MarketPlans.Beds];
    private readonly Node3D[] treeFruit = new Node3D[MarketPlans.Trees];
    private readonly Node3D[] flowers = new Node3D[MarketPlans.Flowers];
    private readonly bool?[] flowerFruit = new bool?[MarketPlans.Flowers];
    private readonly Node3D[] crates = new Node3D[MarketPlans.Crates];
    private readonly int[] crateHeaps = { -1, -1, -1 };
    private readonly Node3D[] crateSigns = new Node3D[MarketPlans.Crates];
    private bool? crateTwo;
    private readonly Node3D cover = new() { Name = "OwnCover" };
    private readonly Node3D ownGoods = new() { Name = "OwnGoods", Visible = false };
    private readonly Node3D[] decor = new Node3D[MarketPlans.Decors];
    private readonly Node3D customers = new() { Name = "Customers" };
    private readonly Node3D flag = new() { Name = "BookFlag", Visible = false };
    private float time;
    private float blink;
    private MarketSpot? blinkSpot;
    private HashSet<MarketSpot> glowing = new();
    private int? customerShown = -1;

    internal MarketSite Site { get; }

    /// <summary>Says a sound of the yard aloud; the game sets it.</summary>
    internal Action<MarketSound>? Sounded { get; set; }

    /// <summary>The fence, the well, the stalls and the crates, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The stamps of the book, for the pup (<see cref="MarketPlans.Lessons"/> bring him).</summary>
    internal int Stamps { get; set; }

    internal bool FlagShown => flag.Visible;

    /// <summary>Whether the child's own stall is open (its cover gone).</summary>
    internal bool OwnOpen => !cover.Visible;

    /// <summary>The spots that glow gold now, for the checks.</summary>
    internal IReadOnlyCollection<MarketSpot> Glowing => glowing;

    /// <summary>The customer who waits at the child's stall, or null, for the checks.</summary>
    internal int? CustomerShown => customerShown;

    internal MarketYard(MarketSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "MarketYard";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        BuildPaint();
        BuildGlows();
        BuildFence();
        BuildGarden();
        BuildMarket();
        BuildFlag();
        ShowCustomer(null);
    }

    /// <summary>Height above the node of the ground under a point of the yard's frame.</summary>
    internal float Floor(float x, float z)
    {
        var p = Position + basis * new Vector3(x, 0, z);
        return ground.Height(p.X, p.Z) - Position.Y;
    }

    /// <summary>Where the frame lies in the world and how it is turned.</summary>
    private Transform3D Frame => new(basis, Position);

    private Vector3 At(float x, float z, float lift = 0) => new(x, Floor(x, z) + lift, z);

    private Vector3 At(Vector2 p, float lift = 0) => At(p.X, p.Y, lift);

    /// <summary>A point of the yard's frame in the world, on the ground.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => Position + basis * At(p.X, p.Y, lift);

    /// <summary>
    /// A node of the frame on the ground at <paramref name="at"/>, laid on the slope there (<see cref="GroundTilt"/>),
    /// on which a box, a crate or a stall is built so that it sits on the ground and does not sink into it.
    /// </summary>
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

    /// <summary>The pads that glow gold.</summary>
    internal void Glow(IEnumerable<MarketSpot> spots) => glowing = spots.ToHashSet();

    /// <summary>A pad blinks gold for a moment: the one wanted, after a stop at another.</summary>
    internal void Blink(MarketSpot spot)
    {
        blinkSpot = spot;
        blink = 2.4f;
    }

    /// <summary>A knock: the car stopped where it should not.</summary>
    internal void Knock() => Sounded?.Invoke(MarketSound.Knock);

    internal void SetComplete(bool complete) => flag.Visible = complete;

    /// <summary>
    /// Shows the plant of each bed: its crop, how far it has grown (−1 bare soil, 0 a seed … 4 a flower, 5 ripe) and
    /// whether it droops for want of water.
    /// </summary>
    internal void ShowBeds(IReadOnlyList<(MarketItem Crop, int Part, bool Drooping)> plants)
    {
        for (int i = 0; i < MarketPlans.Beds && i < plants.Count; i++)
        {
            var (crop, part, drooping) = plants[i];
            string key = $"{crop}:{part}:{drooping}";
            if (key == bedKeys[i])
                continue;
            bool grew = bedKeys[i] != null && part > 0;
            bedKeys[i] = key;
            foreach (var child in beds[i].GetChildren())
            {
                beds[i].RemoveChild(child);
                child.QueueFree();
            }
            if (part < 0)
                continue;
            for (int k = 0; k < 4; k++)
            {
                var plant = MarketModels.Plant(crop, part, drooping);
                plant.Position = new Vector3((k % 2 - .5f) * 1.8f, 0, (k / 2 - .5f) * 1.8f);
                beds[i].AddChild(plant);
            }
            Art.Outline(beds[i], .015f);
            if (grew && part == 5)
                Sounded?.Invoke(MarketSound.Pick);
        }
    }

    /// <summary>Shows the fruit on the trees, or the trees bare once it is picked.</summary>
    internal void ShowTrees(IReadOnlyList<bool> bearing)
    {
        for (int i = 0; i < MarketPlans.Trees && i < bearing.Count; i++)
            treeFruit[i].Visible = bearing[i];
    }

    /// <summary>Shows each flower, or the fruit grown from it once the bumblebee visited it.</summary>
    internal void ShowFlowers(IReadOnlyList<bool> fruit)
    {
        for (int i = 0; i < MarketPlans.Flowers && i < fruit.Count; i++)
        {
            if (flowerFruit[i] == fruit[i])
                continue;
            flowerFruit[i] = fruit[i];
            foreach (var child in flowers[i].GetChildren())
            {
                flowers[i].RemoveChild(child);
                child.QueueFree();
            }
            var model = MarketModels.Flower(i, fruit[i]);
            flowers[i].AddChild(model);
            Art.Outline(model, .015f);
        }
    }

    /// <summary>
    /// Shows the harvest heaped in each crate (none to six) and the boards over them: roots, leaves and a tree, or with
    /// <paramref name="two"/> a carrot (vegetables) and an apple (fruit) over the first two and nothing over the third.
    /// </summary>
    internal void ShowCrates(IReadOnlyList<int> heaps, bool two)
    {
        if (crateTwo != two)
        {
            crateTwo = two;
            for (int i = 0; i < MarketPlans.Crates; i++)
                BuildCrateSign(i, two);
        }
        for (int i = 0; i < MarketPlans.Crates && i < heaps.Count; i++)
        {
            int heap = Math.Min(6, heaps[i]);
            if (heap == crateHeaps[i])
                continue;
            crateHeaps[i] = heap;
            foreach (var child in crates[i].GetChildren())
            {
                crates[i].RemoveChild(child);
                child.QueueFree();
            }
            for (int k = 0; k < heap; k++)
            {
                var item = MarketModels.Item(MarketPlans.CrateItems[i], .4f);
                item.Position = new Vector3((k % 3 - 1) * .55f, (k / 3) * .2f, (k / 3 - .5f) * .4f);
                crates[i].AddChild(item);
            }
        }
    }

    /// <summary>The child's own stall: under its cover until the last lesson, then open with the harvest on it.</summary>
    internal void ShowOwnStall(bool open)
    {
        cover.Visible = !open;
        ownGoods.Visible = open;
    }

    /// <summary>The decorations of the child's stall bought with koruny: the bunting, the balloons and the crown.</summary>
    internal void ShowDecor(IReadOnlyList<bool> bought)
    {
        for (int i = 0; i < MarketPlans.Decors && i < bought.Count; i++)
            decor[i].Visible = bought[i];
    }

    /// <summary>A customer waits at the child's stall (one of <see cref="MarketPlans.CustomerAnimals"/>), or none.</summary>
    internal void ShowCustomer(int? customer)
    {
        if (customerShown == customer)
            return;
        customerShown = customer;
        for (int i = 0; i < customers.GetChildCount(); i++)
            if (customers.GetChild(i) is Node3D animal)
                animal.Visible = customer == i;
    }

    internal void Tick(float delta)
    {
        time += delta;
        if (blink > 0)
            blink = Mathf.Max(0, blink - delta);
        foreach (var (spot, glow) in glows)
        {
            bool blinking = blink > 0 && blinkSpot == spot && Mathf.PosMod(blink * 3, 1) < .5f;
            glow.Visible = glowing.Contains(spot) || blinking;
        }
        // The waiting customer bobs a little, as if impatient to buy.
        if (customerShown is { } shown && customers.GetChild(shown) is Node3D customer)
        {
            float bob = Mathf.Abs(Mathf.Sin(time * 3)) * .12f;
            customer.Position = customer.Position with { Y = At(MarketPlans.CustomerAt).Y + bob };
        }
    }

    // ---- The paint on the ground ----

    /// <summary>A colour <paramref name="hex"/> moved part of the way toward <paramref name="toward"/>, as hex.</summary>
    private static string Faded(string hex, string toward, float by) =>
        new Color(hex).Lerp(new Color(toward), by).ToHtml(false);

    /// <summary>
    /// The trodden ground of the yard and of the way in, the soil of the beds, a pad before every place the car stops
    /// at: one mesh with a colour per vertex, each layer a little above the one under it.
    /// </summary>
    private void BuildPaint()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        const float A = MarketPlans.FenceAcross;
        // The garden half is grass-green, the market half paved.
        Rect(surface, 0, MarketPlans.FenceNear, A, MarketPlans.FenceFar, "9cc46a", .03f);
        Rect(surface, -A, MarketPlans.FenceNear, 0, MarketPlans.FenceFar, "d9cdb4", .03f);
        Rect(surface, -4.5f, MarketPlans.FenceNear, 4.5f, MarketPlans.FenceFar, "cfc8b8", .04f);
        Rect(surface, -MarketPlans.GateHalf, 2.5f, MarketPlans.GateHalf, MarketPlans.FenceNear, "cfc8b8", .04f);
        foreach (var spot in MarketPlans.AllSpots())
        {
            var color = spot.Kind switch
            {
                MarketSpotKind.Bed => MarketModels.Soil,
                MarketSpotKind.Well => "9fc6e6",
                MarketSpotKind.Tree => "b9d68a",
                MarketSpotKind.Flower => "f2d6e4",
                MarketSpotKind.Crate => "e2cfa4",
                MarketSpotKind.Stall => Faded(MarketPlans.StallHex[spot.Index], "cfc8b8", .5f),
                MarketSpotKind.Box => Faded(MarketModels.CoinHex(MarketPlans.Coins[spot.Index]), "fbfbf7", .3f),
                MarketSpotKind.Counter => "f2c933",
                _ => "f5b8c8",
            };
            Pad(surface, MarketPlans.PadOf(spot), MarketPlans.HalfOf(spot), color);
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

    private void Pad(SurfaceTool surface, Vector2 pad, Vector2 h, string color)
    {
        Rect(surface, pad.X - h.X, pad.Y - h.Y, pad.X + h.X, pad.Y + h.Y, "f4f2ec", .06f);
        Rect(surface, pad.X - h.X + .2f, pad.Y - h.Y + .2f, pad.X + h.X - .2f, pad.Y + h.Y - .2f, color, .08f);
    }

    /// <summary>
    /// A rectangle of the frame lying on the ground (<see cref="GroundCover"/>); the layers stand well apart, as close
    /// layers fight each other from far away.
    /// </summary>
    private void Rect(SurfaceTool surface, float x0, float z0, float x1, float z1, string hex, float lift) =>
        GroundCover.Rect(surface, ground, Frame, x0, z0, x1, z1, new Color(hex).SrgbToLinear(), .06f + lift * 3);

    /// <summary>A gold patch over each pad, shown for those a lesson wants.</summary>
    private void BuildGlows()
    {
        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color("ffd23f").SrgbToLinear() with { A = .75f },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        foreach (var spot in MarketPlans.AllSpots())
        {
            // The patch follows the ground, as the paint does: a flat one cut into the pads of a yard on a slope.
            var (pad, half) = (MarketPlans.PadOf(spot), MarketPlans.HalfOf(spot));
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
    }

    // ---- The fence, the garden, the market and the flag ----

    /// <summary>A low wooden fence with green rails round the yard, open at the gate; the car cannot drive through it.</summary>
    private void BuildFence()
    {
        const float A = MarketPlans.FenceAcross;
        void Run(Vector2 from, Vector2 to)
        {
            float length = from.DistanceTo(to);
            int count = Mathf.Max(1, Mathf.CeilToInt(length / 3));
            for (int i = 0; i <= count; i++)
            {
                var p = from.Lerp(to, i / (float)count);
                Art.Block(Solid, At(p, .6f), new Vector3(.18f, 1.2f, .18f), "c98a4b");
            }
            GroundRun.Boxes(
                Solid,
                At,
                from,
                to,
                count,
                new[] { .45f, .95f },
                new Vector2(.08f, .14f),
                "4f9a3c",
                new Vector2(.4f, 1.2f)
            );
        }
        Run(new(-A, MarketPlans.FenceNear), new(-MarketPlans.GateHalf, MarketPlans.FenceNear));
        Run(new(MarketPlans.GateHalf, MarketPlans.FenceNear), new(A, MarketPlans.FenceNear));
        Run(new(-A, MarketPlans.FenceNear), new(-A, MarketPlans.FenceFar));
        Run(new(A, MarketPlans.FenceNear), new(A, MarketPlans.FenceFar));
        Run(new(-A, MarketPlans.FenceFar), new(A, MarketPlans.FenceFar));
        // The gate: two posts and an arch of green leaves with apples and a big coin in its middle.
        float post = MarketPlans.GateHalf + .3f;
        foreach (int side in new[] { -1, 1 })
            Art.Block(Solid, At(side * post, MarketPlans.FenceNear, 2.3f), new(.5f, 4.6f, .5f), "8a5a32");
        var beamAt = At(0, MarketPlans.FenceNear, 4.7f);
        Art.Block(Solid, beamAt, new(MarketPlans.GateHalf * 2 + 1.2f, .5f, .5f), "4f9a3c");
        for (int i = 0; i < 9; i++)
            Art.Ball(
                Solid,
                beamAt + new Vector3(-MarketPlans.GateHalf + i * MarketPlans.GateHalf / 4, .3f, -.3f),
                new(.32f, .32f, .32f),
                i % 2 == 0 ? "d8352a" : "f2c933"
            );
        var coin = MarketModels.Coin(20, 4);
        coin.Position = beamAt + new Vector3(0, .9f, -.3f);
        coin.RotationDegrees = new Vector3(-90, 0, 0);
        Solid.AddChild(coin);
    }

    /// <summary>The well, the two fruit trees, the beds, the box of flowers and the crates under their roof.</summary>
    private void BuildGarden()
    {
        // The well: a round wall of stones, a little roof on two posts and a bucket on its rope.
        var well = new Node3D { Name = "Well", Position = At(MarketPlans.Well) };
        Solid.AddChild(well);
        Art.Cylinder(well, new(0, .45f, 0), 1.1f, 1.15f, .9f, "a3a3a0");
        Art.Cylinder(well, new(0, .91f, 0), .85f, .85f, .02f, "3a74d8");
        foreach (int side in new[] { -1, 1 })
            Art.Block(well, new(side * 1, 1.4f, 0), new(.14f, 1.9f, .14f), "8a5a32");
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(well, new(side * .6f, 2.5f, 0), new(1.4f, .1f, 1.6f), "d8352a");
            roof.RotationDegrees = new(0, 0, side * -28);
        }
        Art.Cylinder(well, new(0, 2.1f, 0), .07f, .07f, 2, "6b3f1f").RotationDegrees = new(0, 0, 90);
        Art.Cylinder(well, new(0, 1.45f, 0), .2f, .16f, .3f, "6b8fb8");
        Obstacles.Box(Solid, At(MarketPlans.Well, 1), new Vector3(2.3f, 2, 2.3f));
        // The apple tree and the pear tree, with their fruit.
        for (int t = 0; t < MarketPlans.Trees; t++)
        {
            var tree = new Node3D { Name = $"Tree{t}", Position = At(MarketPlans.TreeAt(t)) };
            Solid.AddChild(tree);
            Art.Cylinder(tree, new(0, 1.1f, 0), .22f, .3f, 2.2f, "7a5232");
            Art.Ball(tree, new(0, 3, 0), new(2.1f, 1.7f, 2.1f), DarkLeafOf(t));
            Art.Ball(tree, new(.6f, 3.6f, .4f), new(1.3f, 1.1f, 1.3f), MarketModels.Leaf);
            treeFruit[t] = new Node3D { Name = $"TreeFruit{t}" };
            tree.AddChild(treeFruit[t]);
            for (int k = 0; k < 9; k++)
            {
                float angle = k * 2.4f;
                var fruit = MarketModels.Item(MarketPlans.TreeCrop(t), .55f);
                fruit.Position = new Vector3(Mathf.Sin(angle) * 1.7f, 2.4f + (k % 3) * .55f, Mathf.Cos(angle) * 1.7f);
                treeFruit[t].AddChild(fruit);
            }
            Obstacles.Box(Solid, At(MarketPlans.TreeAt(t), 1.1f), new Vector3(.6f, 2.2f, .6f));
        }
        // The beds: a frame of boards round the soil, which holds the plants; it lies on the slope of the ground.
        for (int i = 0; i < MarketPlans.Beds; i++)
        {
            var pad = MarketPlans.BedPad(i);
            var tilt = GroundTilt.At(Floor, pad, 2);
            var frame = new Node3D
            {
                Name = $"BedFrame{i}",
                Position = At(pad),
                Basis = tilt,
            };
            AddChild(frame);
            foreach (int side in new[] { -1, 1 })
            {
                Art.Block(frame, new(side * 2.25f, .12f, 0), new(.12f, .24f, 4.6f), MarketModels.Wood);
                Art.Block(frame, new(0, .12f, side * 2.25f), new(4.6f, .24f, .12f), MarketModels.Wood);
            }
            beds[i] = new Node3D
            {
                Name = $"Bed{i}",
                Position = At(pad, .15f),
                Basis = tilt,
            };
            AddChild(beds[i]);
        }
        // The box of four flowers, each before its pad, in pieces that follow the ground.
        float flowerZ = MarketPlans.FlowerAt(0).Y;
        GroundRun.Boxes(
            Solid,
            At,
            new(5.25f, flowerZ),
            new(29.25f, flowerZ),
            6,
            new[] { .3f },
            new Vector2(1.6f, .6f),
            MarketModels.Wood,
            new Vector2(1.6f, 1)
        );
        for (int i = 0; i < MarketPlans.Flowers; i++)
        {
            flowers[i] = new Node3D { Name = $"FlowerAt{i}", Position = At(MarketPlans.FlowerAt(i), .6f) };
            AddChild(flowers[i]);
        }
        ShowFlowers(new bool[MarketPlans.Flowers]);
        // The three crates under one roof, which runs from post to post with the ground, with a board over each.
        float roofZ = MarketPlans.CrateAt(0).Y;
        foreach (float x in new[] { 6f, 28.5f })
            Art.Block(Solid, At(x, roofZ, 1.5f), new(.16f, 3, .16f), "8a5a32");
        GroundRun.Boxes(Solid, At, new(5.5f, roofZ), new(29, roofZ), 1, new[] { 3f }, new(2.6f, .16f), "d8352a", null);
        for (int i = 0; i < MarketPlans.Crates; i++)
        {
            var at = MarketPlans.CrateAt(i);
            var crate = Tilted($"CrateBox{i}", at, 1.2f);
            Art.Block(crate, new(0, .45f, 0), new(2.6f, .9f, 1.8f), MarketModels.Wood);
            Art.Block(crate, new(0, .91f, 0), new(2.3f, .04f, 1.5f), "5e3d22");
            Obstacles.Box(Solid, At(at, .5f), new Vector3(2.6f, 1, 1.8f));
            crates[i] = new Node3D { Name = $"Crate{i}", Position = At(at, .92f) };
            AddChild(crates[i]);
            crateSigns[i] = new Node3D { Name = $"CrateSign{i}", Position = At(at, 2.2f) + new Vector3(0, 0, -.2f) };
            AddChild(crateSigns[i]);
        }
        ShowCrates(new int[MarketPlans.Crates], false);
    }

    private static string DarkLeafOf(int tree) => tree == 0 ? "4f9a3c" : "5c9e48";

    /// <summary>The board over a crate: what grows under the ground (roots), above it (leaves) or on a tree.</summary>
    private void BuildCrateSign(int crate, bool two)
    {
        var sign = crateSigns[crate];
        foreach (var child in sign.GetChildren())
        {
            sign.RemoveChild(child);
            child.QueueFree();
        }
        if (two && crate == 2)
            return;
        Art.Block(sign, Vector3.Zero, new(1.6f, 1.1f, .06f), "fbf6ea");
        if (two)
        {
            var item = MarketModels.Item(crate == 0 ? MarketItem.Carrot : MarketItem.Apple, .8f);
            item.Position = new Vector3(0, -.35f, -.1f);
            sign.AddChild(item);
            return;
        }
        switch (crate)
        {
            case 0:
                // Roots: a brown ground line with white roots under it.
                Art.Block(sign, new(0, .1f, -.05f), new(1.4f, .08f, .02f), MarketModels.Soil);
                for (int i = -1; i <= 1; i++)
                {
                    var root = Art.Block(sign, new(i * .35f, -.18f, -.05f), new(.06f, .5f, .02f), "c9a46b");
                    root.RotationDegrees = new(0, 0, i * 15);
                }
                break;
            case 1:
                for (int i = -1; i <= 1; i++)
                {
                    var leaf = Art.Ball(sign, new(i * .38f, 0, -.05f), new(.22f, .14f, .02f), MarketModels.Leaf);
                    leaf.RotationDegrees = new(0, 0, i * 30);
                }
                break;
            default:
                Art.Block(sign, new(0, -.25f, -.05f), new(.12f, .4f, .02f), "7a5232");
                Art.Ball(sign, new(0, .15f, -.05f), new(.5f, .35f, .02f), MarketModels.Leaf);
                break;
        }
    }

    /// <summary>The four stalls with their sellers, the child's stall, the boxes of the coins and the hamster's stall.</summary>
    private void BuildMarket()
    {
        for (int i = 0; i < MarketPlans.Stalls; i++)
        {
            var at = MarketPlans.StallAt(i);
            var stall = MarketModels.Stall(MarketPlans.StallHex[i], MarketPlans.StallItems[i]);
            stall.Position = At(at);
            // It faces into the yard, +X of the frame.
            stall.Basis = GroundTilt.At(Floor, at, 1.5f) * new Basis(Vector3.Up, Mathf.Pi / 2);
            Solid.AddChild(stall);
            var seller = RescueModels.Animal(this, MarketPlans.StallSellers[i], 1.1f);
            seller.Position = At(at.X - 1.3f, at.Y);
            seller.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
            Obstacles.Box(Solid, At(at, 1), new Vector3(1.4f, 2, 3.8f));
        }
        // The child's own stall, facing the gate, under a cover until the last lesson.
        var own = MarketModels.Stall("f59ac0", MarketItem.Tomato, 3.2f);
        own.Position = At(MarketPlans.OwnStall);
        own.Basis = GroundTilt.At(Floor, MarketPlans.OwnStall, 1.5f) * new Basis(Vector3.Up, Mathf.Pi);
        Solid.AddChild(own);
        Obstacles.Box(Solid, At(MarketPlans.OwnStall, 1), new Vector3(3.4f, 2, 1.4f));
        cover.Position = At(MarketPlans.OwnStall);
        cover.Basis = own.Basis;
        AddChild(cover);
        Art.Block(cover, new(0, 2, 0), new(3.8f, 4.2f, 1.9f), "8a7a6a");
        Art.Block(cover, new(0, 4.15f, 0), new(4, .12f, 2.1f), "6e6052");
        ownGoods.Position = At(MarketPlans.OwnStall, 1.15f);
        AddChild(ownGoods);
        for (int i = 0; i < 3; i++)
        {
            var item = MarketModels.Item(MarketPlans.CrateItems[i], .4f);
            item.Position = new Vector3((i - 1) * .9f, 0, -.3f);
            ownGoods.AddChild(item);
        }
        BuildDecor();
        AddChild(customers);
        for (int i = 0; i < MarketPlans.CustomerAnimals.Length; i++)
        {
            var animal = RescueModels.Animal(customers, MarketPlans.CustomerAnimals[i], 1);
            animal.Position = At(MarketPlans.CustomerAt);
            // The customer looks across to the stall and the car before it.
            animal.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
        }
        // The five boxes of the coins, each with its coin big on its lid.
        for (int i = 0; i < MarketPlans.Coins.Length; i++)
        {
            var at = MarketPlans.BoxAt(i);
            int value = MarketPlans.Coins[i];
            var box = Tilted($"CoinBox{value}", at, 1.2f);
            Art.Block(box, new(0, .6f, 0), new(2.4f, 1.2f, 1.6f), "8a5a32");
            Art.Block(box, new(0, 1.21f, 0), new(2.5f, .04f, 1.7f), MarketModels.CoinHex(value));
            Art.Block(box, new(0, 1.23f, 0), new(.9f, .02f, .12f), "2a2c30");
            var face = MarketModels.Coin(value, 3.2f);
            face.Position = At(at, 1.4f) + new Vector3(0, .7f, -.7f);
            face.RotationDegrees = new Vector3(-75, 0, 0);
            Solid.AddChild(face);
            Obstacles.Box(Solid, At(at, .6f), new Vector3(2.4f, 1.2f, 1.6f));
        }
        // The hamster's own stall, with a till and a sack of coins, and the counter before it.
        var hamster = MarketModels.Stall("f2c933", MarketItem.Pear, 4.4f);
        hamster.Position = At(MarketPlans.HamsterStall);
        hamster.Basis = GroundTilt.At(Floor, MarketPlans.HamsterStall, 2) * new Basis(Vector3.Up, Mathf.Pi);
        Solid.AddChild(hamster);
        Obstacles.Box(Solid, At(MarketPlans.HamsterStall, 1), new Vector3(4.6f, 2, 1.4f));
        var till = MarketModels.Coin(10, 3);
        till.Position = At(MarketPlans.HamsterStall, 1.2f) + new Vector3(1.4f, 0, 0);
        Solid.AddChild(till);
    }

    /// <summary>The decorations of the child's stall, hidden until bought.</summary>
    private void BuildDecor()
    {
        var at = At(MarketPlans.OwnStall);
        // The bunting: little triangles of colours on a line across the awning.
        decor[0] = new Node3D
        {
            Name = "Bunting",
            Position = at,
            Visible = false,
        };
        for (int i = 0; i < 7; i++)
        {
            string hex = MarketModels.BuntingHex[i % 3];
            var flag = Art.Block(decor[0], new(-1.5f + i * .5f, 3.5f, -1.05f), new(.3f, .3f, .02f), hex);
            flag.RotationDegrees = new Vector3(0, 0, 45);
        }
        // The balloons: three on strings from the posts.
        decor[1] = new Node3D
        {
            Name = "Balloons",
            Position = at,
            Visible = false,
        };
        for (int i = 0; i < 3; i++)
        {
            Art.Cylinder(decor[1], new(1.8f, 3.6f + i * .2f, -.5f + i * .4f), .01f, .01f, 1.6f, "fbfbf7");
            string hex = MarketModels.BalloonHex[i];
            Art.Ball(decor[1], new(1.8f, 4.5f + i * .25f, -.5f + i * .4f), new(.35f, .42f, .35f), hex);
        }
        // The crown: a golden crown on top of the board.
        decor[2] = new Node3D
        {
            Name = "Crown",
            Position = at,
            Visible = false,
        };
        Art.Cylinder(decor[2], new(0, 4.5f, 0), .45f, .45f, .3f, "e2b13c");
        for (int i = 0; i < 5; i++)
        {
            float angle = i * Mathf.Tau / 5;
            var tip = new Vector3(Mathf.Sin(angle) * .38f, 4.8f, Mathf.Cos(angle) * .38f);
            Art.Cylinder(decor[2], tip, .1f, .01f, .35f, "e2b13c");
        }
        foreach (var node in decor)
            AddChild(node);
    }

    /// <summary>A pole at the gate with a green flag and a golden coin on it: the full book.</summary>
    private void BuildFlag()
    {
        flag.Position = At(MarketPlans.GateHalf + 1.5f, MarketPlans.FenceNear + 1);
        AddChild(flag);
        Art.Cylinder(flag, new Vector3(0, 3.5f, 0), .07f, .05f, 7, "d9d6cf");
        var cloth = new Node3D { Position = new Vector3(0, 6.3f, 0) };
        flag.AddChild(cloth);
        Art.Block(cloth, new Vector3(0, 0, .95f), new Vector3(.04f, 1.2f, 1.9f), "4f9a3c");
        var coin = MarketModels.Coin(20, 2);
        coin.Position = new Vector3(.05f, 0, .95f);
        coin.RotationDegrees = new Vector3(0, 0, 90);
        cloth.AddChild(coin);
    }
}
