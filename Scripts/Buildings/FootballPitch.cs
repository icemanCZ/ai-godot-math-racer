using System.Collections.Generic;
using Godot;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// The football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>): striped grass with white lines laid on the ground, low
/// boards round it with two ways in on the road side, a goal at each end (blue at +X for the first car, orange at -X
/// for the second) in a usual and a wider version, the scoreboard outside the board on the road side and the big ball.
/// The node stands at <see cref="FootballSite.Road"/>, turned by <see cref="FootballSite.Yaw"/>, so its frame is the
/// pitch's (X across, Z along).
/// </summary>
public partial class FootballPitch : Node3D
{
    private const float BoardHeight = .75f;

    private readonly Terrain ground;
    private readonly LevelDeck deck;
    private readonly Basis basis;
    private readonly Node3D[] goals = new Node3D[4];
    private readonly Node3D ball = new() { Name = "Football", TopLevel = true };
    private Label3D firstScore = null!;
    private Label3D secondScore = null!;
    private Label3D firstRings = null!;
    private Label3D secondRings = null!;
    private Basis roll = Basis.Identity;
    private float time;
    private bool cheering;

    internal FootballSite Site { get; }

    /// <summary>The boards, the goals and the scoreboard, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The matches played to their end, for the chick (one brings him); the game sets it.</summary>
    internal int Matches { get; set; }

    /// <summary>What the scoreboard shows, and which goals are wide, for the checks.</summary>
    internal string ScoreText => $"{firstScore.Text}:{secondScore.Text}";

    internal bool PlusWide => goals[1].Visible;

    internal bool MinusWide => goals[3].Visible;

    /// <summary>Where the ball is drawn now.</summary>
    internal Vector3 BallPosition => ball.GlobalPosition;

    internal FootballPitch(FootballSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "FootballPitch";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        deck = new LevelDeck(GroundFloor, FootballPlans.Deck);
        deck.Build(this);
        AddChild(Solid);
        BuildGrass();
        BuildLines();
        BuildBoards();
        for (int i = 0; i < 4; i++)
            goals[i] = BuildGoal(i < 2 ? 1 : -1, i % 2 == 1);
        BuildScoreboard();
        AddChild(ball);
        BuildBall();
        ShowGoals(false, false);
        ShowScore(0, 0);
        PlaceBall(FootballPlans.Centre, 0, Vector2.Zero);
    }

    /// <summary>
    /// Height above the node of what lies under a point of the pitch's frame: the level deck (<see cref="LevelDeck"/>)
    /// on the pitch and its apron, the ground elsewhere.
    /// </summary>
    internal float Floor(float x, float z) => deck.Top(x, z) ?? GroundFloor(x, z);

    /// <summary>Height above the node of the ground itself under a point of the pitch's frame.</summary>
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

    /// <summary>A point of the pitch's frame in the world, on the ground.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => Position + basis * At(p.X, p.Y, lift);

    // ---- What the match shows ----

    /// <summary>The ball at a point of the pitch, <paramref name="height"/> over the grass, turned by its roll.</summary>
    internal void PlaceBall(Vector2 at, float height, Vector2 rolled)
    {
        var position = WorldAt(at, FootballPlans.BallRadius + height);
        float distance = rolled.Length();
        if (distance > .0001f)
        {
            var along = basis * new Vector3(rolled.X, 0, rolled.Y) / distance;
            var axis = Vector3.Up.Cross(along).Normalized();
            roll = new Basis(axis, distance / FootballPlans.BallRadius) * roll;
            roll = roll.Orthonormalized();
        }
        // The ball is top level, so its own transform is in the world, even before the pitch is in the tree.
        ball.Transform = new Transform3D(roll, position);
    }

    /// <summary>The scoreboard: the goals of each car and a ring for each of the five it needs.</summary>
    internal void ShowScore(int first, int second)
    {
        firstScore.Text = first.ToString();
        secondScore.Text = second.ToString();
        firstRings.Text = Rings(first);
        secondRings.Text = Rings(second);
    }

    private static string Rings(int goals) =>
        new string('●', Mathf.Clamp(goals, 0, FootballPlans.WinGoals))
        + new string('○', FootballPlans.WinGoals - Mathf.Clamp(goals, 0, FootballPlans.WinGoals));

    /// <summary>Which goals are the wider ones now: the goal at +X, and the goal at -X.</summary>
    internal void ShowGoals(bool plusWide, bool minusWide)
    {
        goals[0].Visible = !plusWide;
        goals[1].Visible = plusWide;
        goals[2].Visible = !minusWide;
        goals[3].Visible = minusWide;
    }

    /// <summary>The rings of the scoreboard blink after a match is won.</summary>
    internal void Cheer(bool on)
    {
        cheering = on;
        if (!on)
        {
            firstRings.Visible = true;
            secondRings.Visible = true;
        }
    }

    internal void Tick(float delta)
    {
        time += delta;
        if (!cheering)
            return;
        bool shown = Mathf.Sin(time * 8) > 0;
        firstRings.Visible = shown;
        secondRings.Visible = shown;
    }

    // ---- Building ----

    /// <summary>Striped grass laid on the ground, a little wider than the pitch.</summary>
    private void BuildGrass()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        const float cell = 2;
        float x0 = -FootballPlans.HalfLength - FootballPlans.NetDepth - 1,
            x1 = -x0,
            z0 = FootballPlans.Near - 1.5f,
            z1 = FootballPlans.Far + 1.5f;
        for (float x = x0; x < x1 - .01f; x += cell)
        for (float z = z0; z < z1 - .01f; z += cell)
        {
            float xa = x,
                xb = Mathf.Min(x + cell, x1),
                za = z,
                zb = Mathf.Min(z + cell, z1);
            bool light = Mathf.PosMod(Mathf.FloorToInt((x + FootballPlans.HalfLength) / 4), 2) == 0;
            tool.SetColor(new Color(light ? "6cbf4a" : "5aab3c"));
            Quad(tool, At(xa, za, .05f), At(xb, za, .05f), At(xb, zb, .05f), At(xa, zb, .05f));
        }
        tool.GenerateNormals();
        var grass = new MeshInstance3D
        {
            Name = "PitchGrass",
            Mesh = tool.Commit(),
            MaterialOverride = new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true,
                Roughness = 1,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(grass);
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

    /// <summary>The white lines: the touchlines, the ends, the halfway line, the centre circle and the boxes.</summary>
    private void BuildLines()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetColor(Colors.White);
        const float L = FootballPlans.HalfLength,
            N = FootballPlans.Near,
            F = FootballPlans.Far,
            M = FootballPlans.Mid;
        void Line(Vector2 from, Vector2 to)
        {
            var d = to - from;
            float length = d.Length();
            var side = new Vector2(-d.Y, d.X) / length * .11f;
            int pieces = Mathf.Max(1, Mathf.CeilToInt(length / 1.5f));
            for (int i = 0; i < pieces; i++)
            {
                var a = from + d * (i / (float)pieces);
                var b = from + d * ((i + 1) / (float)pieces);
                Quad(tool, At(a - side, .08f), At(b - side, .08f), At(b + side, .08f), At(a + side, .08f));
            }
        }
        Line(new(-L, N), new(L, N));
        Line(new(-L, F), new(L, F));
        Line(new(-L, N), new(-L, F));
        Line(new(L, N), new(L, F));
        Line(new(0, N), new(0, F));
        const int circle = 28;
        for (int i = 0; i < circle; i++)
        {
            float a = i * Mathf.Tau / circle,
                b = (i + 1) * Mathf.Tau / circle;
            Line(
                FootballPlans.Centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.5f,
                FootballPlans.Centre + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * 4.5f
            );
        }
        foreach (int end in new[] { -1, 1 })
        {
            float line = end * L,
                box = end * (L - 6);
            Line(new(line, M - 8), new(box, M - 8));
            Line(new(box, M - 8), new(box, M + 8));
            Line(new(box, M + 8), new(line, M + 8));
        }
        tool.GenerateNormals();
        AddChild(
            new MeshInstance3D
            {
                Name = "PitchLines",
                Mesh = tool.Commit(),
                MaterialOverride = new StandardMaterial3D
                {
                    VertexColorUseAsAlbedo = true,
                    Roughness = .9f,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            }
        );
        // The centre spot.
        var spot = Art.Cylinder(this, At(FootballPlans.Centre, .09f), .35f, .35f, .03f, "ffffff");
        spot.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>The low boards round the pitch; the ball and the cars stop at them, the cars pass the ways in.</summary>
    private void BuildBoards()
    {
        const float L = FootballPlans.HalfLength,
            N = FootballPlans.Near,
            F = FootballPlans.Far,
            M = FootballPlans.Mid,
            out_ = .35f;
        int piece = 0;
        void Board(Vector2 from, Vector2 to)
        {
            var d = to - from;
            float length = d.Length();
            float yaw = Mathf.Atan2(d.X, d.Y);
            var middle = (from + to) / 2;
            // Short pieces follow the ground.
            int count = Mathf.Max(1, Mathf.CeilToInt(length / 4));
            for (int i = 0; i < count; i++)
            {
                var a = from + d * (i / (float)count);
                var b = from + d * ((i + 1) / (float)count);
                var c = (a + b) / 2;
                string color = piece++ % 2 == 0 ? "f4f2ec" : "3f86e0";
                var block = Art.Block(
                    Solid,
                    At(c, BoardHeight / 2),
                    new Vector3(.12f, BoardHeight, length / count),
                    color
                );
                block.Rotation = new Vector3(0, yaw, 0);
            }
            Obstacles.Box(Solid, At(middle, .6f), new Vector3(.4f, 1.2f, length), new Basis(Vector3.Up, yaw));
        }
        float e = FootballPlans.EntryInner,
            o = FootballPlans.EntryOuter;
        // The road side with its two ways in, the far side, and the ends beside the goals.
        Board(new(-L - out_, N - out_), new(-o, N - out_));
        Board(new(-e, N - out_), new(e, N - out_));
        Board(new(o, N - out_), new(L + out_, N - out_));
        Board(new(-L - out_, F + out_), new(L + out_, F + out_));
        foreach (int end in new[] { -1, 1 })
        {
            float x = end * (L + out_);
            Board(new(x, N - out_), new(x, M - FootballPlans.WideHalf - .3f));
            Board(new(x, M + FootballPlans.WideHalf + .3f), new(x, F + out_));
            // Behind each goal the cars stop; only the ball goes into the net.
            Obstacles.Box(
                Solid,
                At(end * (L + .35f + FootballPlans.NetDepth / 2), M, 1.2f),
                new Vector3(FootballPlans.NetDepth, 2.4f, FootballPlans.WideHalf * 2 + .6f)
            );
        }
        // Little flags where the ways in are.
        foreach (int side in new[] { -1, 1 })
        foreach (float x in new[] { e, o })
        {
            var at = At(side * x, N - out_);
            Art.Cylinder(Solid, at + new Vector3(0, 1, 0), .05f, .05f, 2, "d9d6cf");
            Art.Block(Solid, at + new Vector3(0, 1.8f, .35f), new Vector3(.03f, .4f, .7f), FootballPlans.Red);
        }
    }

    /// <summary>
    /// A goal at the end <paramref name="end"/> (+X: the first car's, blue; -X: the second's, orange), usual or
    /// <paramref name="wide"/>: two posts, a crossbar and a white net.
    /// </summary>
    private Node3D BuildGoal(int end, bool wide)
    {
        float half = wide ? FootballPlans.WideHalf : FootballPlans.GoalHalf;
        var goal = new Node3D { Name = $"Goal{(end > 0 ? "Blue" : "Orange")}{(wide ? "Wide" : "")}" };
        Solid.AddChild(goal);
        float x = end * FootballPlans.HalfLength,
            back = end * (FootballPlans.HalfLength + FootballPlans.NetDepth),
            m = FootballPlans.Mid,
            h = FootballPlans.GoalHeight;
        string color = end > 0 ? FootballPlans.FirstColor : FootballPlans.SecondColor;
        float ground0 = Floor(x, m);
        goal.Position = new Vector3(0, ground0, 0);
        foreach (int side in new[] { -1, 1 })
        {
            Art.Cylinder(goal, new(x, h / 2, m + side * half), .13f, .13f, h, "ffffff");
            // The posts are striped in the colour of the car whose goal it is.
            Art.Cylinder(goal, new(x, h * .3f, m + side * half), .14f, .14f, .4f, color);
            Art.Cylinder(goal, new(x, h * .7f, m + side * half), .14f, .14f, .4f, color);
            Art.Block(
                goal,
                new((x + back) / 2, h - .1f, m + side * half),
                new(FootballPlans.NetDepth, .08f, .08f),
                "d9d6cf"
            );
        }
        Art.Block(goal, new(x, h, m), new(.24f, .24f, half * 2 + .26f), "ffffff");
        Art.Block(goal, new(back, h / 2, m), new(.08f, h, half * 2), "d9d6cf");
        var net = new StandardMaterial3D
        {
            AlbedoColor = new Color(1, 1, 1, .35f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        void Net(Vector3 at, Vector3 size)
        {
            var part = Art.Block(goal, at, size, "ffffff");
            part.MaterialOverride = net;
            part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        Net(new(back, h / 2, m), new(.04f, h, half * 2));
        Net(new((x + back) / 2, h, m), new(FootballPlans.NetDepth, .04f, half * 2));
        foreach (int side in new[] { -1, 1 })
            Net(new((x + back) / 2, h / 2, m + side * half), new(FootballPlans.NetDepth, h, .04f));
        return goal;
    }

    /// <summary>The scoreboard outside the board on the road side, facing the pitch.</summary>
    private void BuildScoreboard()
    {
        var b = FootballPlans.BoardSpot;
        foreach (int side in new[] { -1, 1 })
            Art.Cylinder(Solid, At(b.X + side * 2.4f, b.Y, 1.7f), .14f, .14f, 3.4f, "5a5f66");
        Art.Block(Solid, At(b, 3), new Vector3(5.4f, 2.4f, .25f), "2a2d33");
        Obstacles.Box(Solid, At(b, 1.7f), new Vector3(5.4f, 3.4f, .4f));
        Label3D Label(string name, float x, float y, int size, string color)
        {
            var label = new Label3D
            {
                Name = name,
                Text = "",
                FontSize = size,
                PixelSize = .012f,
                OutlineSize = 10,
                OutlineModulate = new Color("1a1410"),
                Modulate = new Color(color),
                // The text faces the pitch, its +Z.
                Position = At(b.X, b.Y, 0) + new Vector3(x, y, .15f),
                Layers = Art.SignLayer,
            };
            AddChild(label);
            return label;
        }
        // Seen from the pitch the +X side is on the right, so the first car's numbers stand there.
        firstScore = Label("FirstScore", 1.2f, 3.35f, 130, FootballPlans.FirstColor);
        secondScore = Label("SecondScore", -1.2f, 3.35f, 130, FootballPlans.SecondColor);
        Label("ScoreColon", 0, 3.35f, 110, "fff5d9").Text = ":";
        firstRings = Label("FirstRings", 1.3f, 2.3f, 34, FootballPlans.FirstColor);
        secondRings = Label("SecondRings", -1.3f, 2.3f, 34, FootballPlans.SecondColor);
        var title = Label("ScoreTitle", 0, 4.45f, 36, "fff5d9");
        title.Text = "⚽";
    }

    /// <summary>The big ball: white with dark patches, so that it is seen to roll.</summary>
    private void BuildBall()
    {
        float r = FootballPlans.BallRadius;
        Art.Ball(ball, Vector3.Zero, Vector3.One * r, "f8f8f4");
        var patches = new List<Vector3>
        {
            Vector3.Up,
            Vector3.Down,
            Vector3.Left,
            Vector3.Right,
            Vector3.Forward,
            Vector3.Back,
            new Vector3(1, 1, 1).Normalized(),
            new Vector3(-1, -1, 1).Normalized(),
            new Vector3(1, -1, -1).Normalized(),
            new Vector3(-1, 1, -1).Normalized(),
        };
        foreach (var direction in patches)
            Art.Ball(ball, direction * r * .82f, Vector3.One * r * .3f, "23252a");
    }
}
