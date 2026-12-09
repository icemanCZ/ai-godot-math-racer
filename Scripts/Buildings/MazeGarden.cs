using System.Collections.Generic;
using Godot;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>How a plate of the garden maze shows: plain, lit for the gate that opens next, right (green) or wrong (red).</summary>
public enum MazePlateLook
{
    Hidden,
    Plain,
    Lit,
    Right,
    Wrong,
}

/// <summary>
/// The garden maze for two (<c>docs/MAZE_PLAN.md</c>): a lawn on a level deck (<see cref="LevelDeck"/>) with an apron
/// from the road, low hedges with collision (<see cref="MazePlans.Hedges"/>), a gate of wooden slats in the colour of its
/// path in each of the six openings that close a path, a board over each gate with its number and dots, three plates
/// with a number or a sum on the other path for each gate, the chest in the courtyard and a little arch with a red flag
/// over each way in. The node stands at <see cref="MazeSite.Road"/>, turned by <see cref="MazeSite.Yaw"/>, so its frame
/// is the garden's (X across, Z along).
/// </summary>
public partial class MazeGarden : Node3D
{
    private readonly Terrain ground;
    private readonly LevelDeck deck;
    private readonly Basis basis;
    private readonly Node3D[] slats = new Node3D[MazePlans.Gates.Length];
    private readonly CollisionShape3D[] bars = new CollisionShape3D[MazePlans.Gates.Length];
    private readonly Label3D[] boards = new Label3D[MazePlans.Gates.Length];
    private readonly MeshInstance3D[,] plates = new MeshInstance3D[MazePlans.Gates.Length, 3];
    private readonly Label3D[,] faces = new Label3D[MazePlans.Gates.Length, 3];
    private readonly bool[] open = new bool[MazePlans.Gates.Length];
    private readonly float[] swing = new float[MazePlans.Gates.Length];
    private Node3D lid = null!;
    private Node3D treasure = null!;
    private float lidOpen;
    private bool chestOpen;

    internal MazeSite Site { get; }

    /// <summary>The hedges, the gates, the arches and the chest, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The stamps of the gardener's card, for the goat kid (all three bring her); the game sets it.</summary>
    internal int Stamps { get; set; }

    /// <summary>Whether a gate stands open, and what a board and a plate show, for the checks.</summary>
    internal bool GateOpen(int gate) => open[gate];

    internal bool GateBlocks(int gate) => !bars[gate].Disabled;

    internal string BoardText(int gate) => boards[gate].Visible ? boards[gate].Text : "";

    internal string FaceText(int gate, int plate) => faces[gate, plate].Visible ? faces[gate, plate].Text : "";

    internal bool ChestOpen => chestOpen;

    /// <summary>How far the lid of the chest is up, from 0 to 1, for the checks.</summary>
    internal float LidOpen => lidOpen;

    internal MazeGarden(MazeSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "MazeGarden";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        deck = new LevelDeck(GroundFloor, MazePlans.Deck);
        deck.Build(this);
        AddChild(Solid);
        BuildLawn();
        BuildHedges();
        for (int gate = 0; gate < MazePlans.Gates.Length; gate++)
            BuildGate(gate);
        BuildArches();
        BuildChest();
        ShowGates(new bool[MazePlans.Gates.Length]);
    }

    /// <summary>
    /// Height above the node of what lies under a point of the garden's frame: the level deck on the garden and its
    /// apron, the ground elsewhere.
    /// </summary>
    internal float Floor(float x, float z) => deck.Top(x, z) ?? GroundFloor(x, z);

    private float GroundFloor(float x, float z)
    {
        var p = Position + basis * new Vector3(x, 0, z);
        return ground.Height(p.X, p.Z) - Position.Y;
    }

    /// <summary>The height of the deck's top at a point of the world, or null off the deck; the cars drive on it.</summary>
    internal float? DeckTop(float x, float z)
    {
        var local = basis.Inverse() * new Vector3(x - Position.X, 0, z - Position.Z);
        return deck.Top(local.X, local.Z) + Position.Y;
    }

    /// <summary>The height of the level top above the node, for the checks.</summary>
    internal float DeckLevel => deck.Level;

    private Vector3 At(float x, float z, float lift = 0) => new(x, Floor(x, z) + lift, z);

    private Vector3 At(Vector2 p, float lift = 0) => At(p.X, p.Y, lift);

    /// <summary>A point of the garden's frame in the world, on the deck.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => Position + basis * At(p.X, p.Y, lift);

    // ---- What a garden shows ----

    /// <summary>Which gates stand open: an open gate swings its slats up and lets the cars through.</summary>
    internal void ShowGates(bool[] opened)
    {
        for (int gate = 0; gate < open.Length; gate++)
        {
            open[gate] = opened[gate];
            bars[gate].Disabled = opened[gate];
        }
    }

    /// <summary>The board over a gate: its number and dots, or nothing.</summary>
    internal void ShowBoard(int gate, string? text)
    {
        boards[gate].Visible = text != null;
        boards[gate].Text = text ?? "";
    }

    /// <summary>A plate: what it shows and how.</summary>
    internal void ShowPlate(int gate, int plate, string text, MazePlateLook look)
    {
        var tile = plates[gate, plate];
        var face = faces[gate, plate];
        tile.Visible = look != MazePlateLook.Hidden;
        face.Visible = look != MazePlateLook.Hidden && text != "";
        face.Text = text;
        tile.MaterialOverride = Art.Mat(
            look switch
            {
                MazePlateLook.Lit => "ffe066",
                MazePlateLook.Right => "5fcf5a",
                MazePlateLook.Wrong => "f05a4a",
                _ => "e8dcc0",
            }
        );
    }

    /// <summary>The chest opens with its coins, or stands shut.</summary>
    internal void OpenChest(bool on)
    {
        chestOpen = on;
        treasure.Visible = on;
    }

    internal void Tick(float delta)
    {
        // The slats swing up and down, and the lid with them.
        for (int gate = 0; gate < slats.Length; gate++)
        {
            float goal = open[gate] ? 1 : 0;
            swing[gate] = Mathf.MoveToward(swing[gate], goal, delta * 1.6f);
            slats[gate].Rotation = new Vector3(0, 0, swing[gate] * Mathf.Pi * .45f * MazePlans.Gates[gate].Side);
        }
        lidOpen = Mathf.MoveToward(lidOpen, chestOpen ? 1 : 0, delta * 1.2f);
        lid.Rotation = new Vector3(-lidOpen * 1.9f, 0, 0);
    }

    // ---- Building ----

    /// <summary>The lawn on the level top, in stripes along each row, a little wider than the hedges.</summary>
    private void BuildLawn()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        const float cell = 2;
        float x0 = -MazePlans.DeckHalf,
            x1 = MazePlans.DeckHalf,
            z0 = MazePlans.DeckNear,
            z1 = MazePlans.DeckFar;
        for (float x = x0; x < x1 - .01f; x += cell)
        for (float z = z0; z < z1 - .01f; z += cell)
        {
            float xa = x,
                xb = Mathf.Min(x + cell, x1),
                za = z,
                zb = Mathf.Min(z + cell, z1);
            bool light = Mathf.PosMod(Mathf.FloorToInt(z / 2.5f), 2) == 0;
            tool.SetColor(new Color(light ? "8ccb5e" : "7dbd52"));
            Quad(tool, At(xa, za, .05f), At(xb, za, .05f), At(xb, zb, .05f), At(xa, zb, .05f));
        }
        tool.GenerateNormals();
        AddChild(
            new MeshInstance3D
            {
                Name = "MazeLawn",
                Mesh = tool.Commit(),
                MaterialOverride = new StandardMaterial3D
                {
                    VertexColorUseAsAlbedo = true,
                    Roughness = 1,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            }
        );
    }

    private static void Quad(SurfaceTool tool, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        // Wound so that the face looks up.
        tool.AddVertex(a);
        tool.AddVertex(c);
        tool.AddVertex(b);
        tool.AddVertex(a);
        tool.AddVertex(d);
        tool.AddVertex(c);
    }

    /// <summary>The hedges: a green box with a lighter top on each, with collision; the cars stop at them.</summary>
    private void BuildHedges()
    {
        const float t = MazePlans.HedgeThickness,
            h = MazePlans.HedgeHeight;
        float level = deck.Level;
        foreach (var (from, to) in MazePlans.Hedges())
        {
            var middle = (from + to) / 2;
            bool alongX = Mathf.Abs(to.X - from.X) > Mathf.Abs(to.Y - from.Y);
            float length = from.DistanceTo(to) + t;
            var size = alongX ? new Vector3(length, h, t) : new Vector3(t, h, length);
            var at = new Vector3(middle.X, level + h / 2, middle.Y);
            Art.Block(Solid, at, size, "3f8f3a");
            Art.Block(
                Solid,
                at + new Vector3(0, h / 2, 0),
                (size with { Y = .12f }) * new Vector3(.94f, 1, .94f),
                "5aac48"
            );
            Obstacles.Box(Solid, at + new Vector3(0, .2f, 0), size with { Y = h + .8f });
        }
    }

    /// <summary>
    /// A gate across its opening: two posts in the colour of its path, slats that swing up, the board over it, the bar
    /// that stops the cars while it is shut, and its three plates on the other path.
    /// </summary>
    private void BuildGate(int index)
    {
        var gate = MazePlans.Gates[index];
        string color = gate.First ? MazePlans.FirstColor : MazePlans.SecondColor;
        float level = deck.Level,
            z = gate.Z,
            a = gate.Side * gate.From,
            b = gate.Side * gate.To;
        foreach (float x in new[] { a, b })
        {
            Art.Cylinder(Solid, new(x, level + 1.2f, z), .14f, .14f, 2.4f, "8a5a32");
            Art.Ball(Solid, new(x, level + 2.45f, z), Vector3.One * .22f, color);
        }
        // The crossbar over the gate holds its board.
        Art.Block(Solid, new((a + b) / 2, level + 2.35f, z), new(Mathf.Abs(b - a), .12f, .12f), "8a5a32");
        // The slats hang from the post nearer the middle hedge and swing up from it.
        float hinge = gate.Side * gate.From;
        var door = new Node3D { Name = $"Gate{index}", Position = new(hinge, level, z) };
        Solid.AddChild(door);
        float width = gate.Width;
        foreach (float y in new[] { .35f, .75f, 1.1f })
            Art.Block(
                door,
                new(gate.Side * width / 2, y, 0),
                new(width - .3f, .14f, .1f),
                y == .75f ? color : "f4efe2"
            );
        for (float s = .9f; s < width - .5f; s += 1.3f)
            Art.Block(door, new(gate.Side * s, .72f, 0), new(.1f, .9f, .08f), "f4efe2");
        slats[index] = door;
        var body = Obstacles.Add(
            Solid,
            new((a + b) / 2, level + .8f, z),
            new BoxShape3D { Size = new Vector3(width, 1.6f, .5f) }
        );
        body.Name = $"GateBar{index}";
        bars[index] = body.GetChild<CollisionShape3D>(0);
        var board = new Label3D
        {
            Name = $"GateBoard{index}",
            Text = "",
            FontSize = 96,
            PixelSize = .012f,
            OutlineSize = 14,
            OutlineModulate = new Color("1a1410"),
            Modulate = new Color("fff5d9"),
            Billboard = BaseMaterial3D.BillboardModeEnum.FixedY,
            Position = new((a + b) / 2, level + 3.3f, z),
            Layers = Art.SignLayer,
            Visible = false,
        };
        AddChild(board);
        boards[index] = board;
        for (int i = 0; i < 3; i++)
        {
            var p = gate.Plates[i];
            var tile = Art.Block(
                this,
                new(p.X, level + .1f, p.Y),
                new(MazePlans.PlateHalf * 2, .1f, MazePlans.PlateHalf * 2),
                "e8dcc0"
            );
            tile.Name = $"Plate{index}_{i}";
            tile.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            // A rim in the colour of the gate the plate opens.
            Art.Block(tile, new(0, -.02f, 0), new(1.12f, .9f, 1.12f), color).CastShadow = GeometryInstance3D
                .ShadowCastingSetting
                .Off;
            plates[index, i] = tile;
            var face = new Label3D
            {
                Name = $"PlateFace{index}_{i}",
                Text = "",
                FontSize = 64,
                PixelSize = .01f,
                OutlineSize = 12,
                OutlineModulate = new Color("1a1410"),
                Modulate = new Color("ffffff"),
                Billboard = BaseMaterial3D.BillboardModeEnum.FixedY,
                Position = new(p.X, level + 1.7f, p.Y),
                Layers = Art.SignLayer,
                Visible = false,
            };
            AddChild(face);
            faces[index, i] = face;
            ShowPlate(index, i, "", MazePlateLook.Hidden);
        }
    }

    /// <summary>A little arch over each way in, in the colour of its path, with the red flag of a task for two.</summary>
    private void BuildArches()
    {
        float level = deck.Level;
        foreach (int side in new[] { 1, -1 })
        {
            string color = side > 0 ? MazePlans.FirstColor : MazePlans.SecondColor;
            float a = side * MazePlans.OuterFrom,
                b = side * MazePlans.OuterTo,
                z = MazePlans.Near;
            foreach (float x in new[] { a, b })
                Art.Cylinder(Solid, new(x, level + 1.5f, z), .12f, .12f, 3, "8a5a32");
            Art.Block(Solid, new((a + b) / 2, level + 3, z), new(Mathf.Abs(b - a) + .4f, .3f, .3f), color);
            Art.Cylinder(Solid, new(b, level + 3.6f, z), .04f, .04f, 1.2f, "d9d6cf");
            Art.Block(Solid, new(b - side * .35f, level + 3.95f, z), new(.7f, .4f, .03f), MazePlans.Red);
            // Flowers in pots by the posts.
            foreach (float x in new[] { a - side * .6f, b + side * .3f })
            {
                Art.Cylinder(Solid, new(x, level + .25f, z - .7f), .25f, .3f, .5f, "b5622a");
                Art.Ball(Solid, new(x, level + .65f, z - .7f), Vector3.One * .3f, side > 0 ? "f26b8a" : "f2c14e");
            }
        }
    }

    /// <summary>The chest in the courtyard: a wooden box with golden bands, a lid that opens and coins inside.</summary>
    private void BuildChest()
    {
        var c = MazePlans.Chest;
        float level = deck.Level;
        var chest = new Node3D { Name = "Chest", Position = new(c.X, level, c.Y) };
        Solid.AddChild(chest);
        Art.Block(chest, new(0, .45f, 0), new(1.8f, .9f, 1.1f), "8a5a32");
        foreach (float x in new[] { -.6f, .6f })
            Art.Block(chest, new(x, .45f, 0), new(.12f, .92f, 1.12f), "f2c14e");
        lid = new Node3D { Name = "Lid", Position = new(0, .9f, -.55f) };
        chest.AddChild(lid);
        var top = Art.Cylinder(lid, new(0, 0, .55f), .55f, .55f, 1.8f, "9a6a3a");
        top.RotationDegrees = new(0, 0, 90);
        top.Scale = new(1, 1, .6f);
        Art.Ball(lid, new(0, 0, 1.1f), new(.15f, .2f, .08f), "f2c14e");
        treasure = new Node3D { Name = "Treasure", Visible = false };
        chest.AddChild(treasure);
        // A heap of gold that rises over the rim, to be seen from the cars and from far, and coins round it.
        Art.Ball(treasure, new(0, .95f, 0), new(1.5f, .7f, .85f), "ffc93a");
        for (int i = 0; i < 7; i++)
            Art.Cylinder(
                treasure,
                new(-.6f + i * .2f, 1.12f + (i % 3) * .1f, (i % 2 == 0 ? -.2f : .2f)),
                .16f,
                .16f,
                .05f,
                "ffe27a"
            );
        Obstacles.Box(Solid, new(c.X, level + .6f, c.Y), new Vector3(1.9f, 1.2f, 1.2f));
    }
}
