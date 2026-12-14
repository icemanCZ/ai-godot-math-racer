using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The tree of the year in the middle of the wheel (<c>docs/SEASONS_PLAN.md</c>): an apple tree on a low hill whose crown
/// has four looks and shows the one of the season the car is in. In spring white and pink blossoms on light green; in
/// summer full green leaves with red apples; in autumn orange, yellow and red leaves; in winter bare branches with snow
/// on them. A bird box hangs on it once the spring job was done, the bird feeder hangs on it in winter, and the heap of
/// leaves for the hedgehog lies under it on the autumn side. The node stands at the foot of the trunk, turned as the
/// yard is.
/// </summary>
internal sealed partial class SeasonTree : Node3D
{
    private readonly Node3D[] crowns = new Node3D[4];
    private readonly Node3D birdBox = new() { Name = "TreeBirdBox", Visible = false };
    private readonly Node3D feeder = new() { Name = "TreeFeeder" };
    private readonly Node3D pile = new() { Name = "LeafPile" };
    private Season look = Season.Summer;
    private float time;
    private float shake;

    /// <summary>The look of the tree now.</summary>
    internal Season Look
    {
        get => look;
        set
        {
            look = value;
            for (int i = 0; i < crowns.Length; i++)
                crowns[i].Visible = i == (int)value;
            feeder.Visible = value == Season.Winter;
        }
    }

    /// <summary>Whether the bird box hangs on the tree.</summary>
    internal bool BirdBox
    {
        get => birdBox.Visible;
        set => birdBox.Visible = value;
    }

    /// <summary>How big the heap of leaves under the tree is, 0 (a few) to 1 (a hedgehog can sleep in it).</summary>
    internal float Pile
    {
        set => pile.Scale = Vector3.One * (.5f + .5f * Mathf.Clamp(value, 0, 1));
    }

    /// <param name="pileAt">Where the heap of leaves lies, from the foot of the trunk.</param>
    internal SeasonTree(Vector3 pileAt)
    {
        Name = "TreeOfTheYear";
        Art.Cylinder(this, new(0, 1.6f, 0), .55f, .4f, 3.2f, "7a5232");
        // The branches every look shares.
        foreach (
            var (yaw, lean, length) in new[] { (0f, 40f, 2.6f), (120f, 45f, 2.4f), (240f, 38f, 2.5f), (60f, 20f, 2f) }
        )
        {
            var branch = Art.Cylinder(this, Vector3.Zero, .2f, .1f, length, "7a5232");
            var direction = new Basis(Vector3.Up, Mathf.DegToRad(yaw)) * new Basis(Vector3.Right, Mathf.DegToRad(lean));
            branch.Basis = direction;
            branch.Position = new Vector3(0, 3.1f, 0) + direction * new Vector3(0, length / 2, 0);
        }
        for (int i = 0; i < 4; i++)
        {
            crowns[i] = new Node3D { Name = $"Crown{(Season)i}" };
            AddChild(crowns[i]);
        }
        BuildSpring(crowns[0]);
        BuildSummer(crowns[1]);
        BuildAutumn(crowns[2]);
        BuildWinter(crowns[3]);
        AddChild(birdBox);
        var box = SeasonsModels.BirdBox(1.1f);
        box.Position = new Vector3(0, 2.4f, .5f);
        birdBox.AddChild(box);
        AddChild(feeder);
        var board = Art.Block(feeder, new(.9f, 2.6f, .3f), new(.9f, .08f, .7f), "b07a45");
        board.RotationDegrees = new(0, 30, 0);
        Art.Cylinder(feeder, new(.9f, 3.0f, .3f), .02f, .02f, .8f, "6b4a2e");
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(feeder, new(.9f + side * .25f, 3.35f, .3f), new(.6f, .05f, .8f), "c9482c");
            roof.RotationDegrees = new(0, 30, side * -30);
        }
        Art.Ball(feeder, new(.9f, 2.7f, .3f), new(.5f, .1f, .4f), "d9b98a");
        AddChild(pile);
        pile.Position = pileAt;
        for (int i = 0; i < 5; i++)
            Art.Ball(
                pile,
                new(-.6f + i * .3f, .3f + (i % 2) * .15f, (i % 3 - 1) * .3f),
                new(.9f, .55f, .9f),
                i % 2 == 0 ? "c9482c" : "e07a2c"
            );
        Pile = 0;
        Look = Season.Summer;
    }

    private static void Crown(Node3D crown, string color, float scale, int count = 9)
    {
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.Tau / count;
            float r = i % 2 == 0 ? 1.7f : 1.1f;
            Art.Ball(
                crown,
                new(Mathf.Sin(a) * r, 4.9f + (i % 3) * .45f, Mathf.Cos(a) * r),
                new Vector3(2.1f, 1.7f, 2.1f) * scale,
                color
            );
        }
        Art.Ball(crown, new(0, 5.9f, 0), new Vector3(2.6f, 2, 2.6f) * scale, color);
    }

    private static void Dots(Node3D crown, string[] colors, int count, float size)
    {
        for (int i = 0; i < count; i++)
        {
            float a = i * 2.4f;
            float r = 1.2f + (i % 4) * .45f;
            Art.Ball(
                crown,
                new(Mathf.Sin(a) * r, 4.6f + (i % 5) * .45f, Mathf.Cos(a) * r + .35f),
                new(size, size, size),
                colors[i % colors.Length]
            );
        }
    }

    private static void BuildSpring(Node3D crown)
    {
        Crown(crown, "9fd36a", .85f);
        Dots(crown, new[] { "fbfbf7", "f59ac0", "fbe3ee" }, 26, .4f);
    }

    private static void BuildSummer(Node3D crown)
    {
        Crown(crown, "3f8a34", 1);
        Dots(crown, new[] { "e0433a", "c9302a" }, 14, .38f);
    }

    private static void BuildAutumn(Node3D crown)
    {
        foreach (var (color, i) in new[] { ("e07a2c", 0), ("f2c933", 1), ("c9482c", 2) })
        {
            var part = new Node3D { Rotation = new Vector3(0, i * 2.1f, 0) };
            crown.AddChild(part);
            Crown(part, color, .7f, 3);
        }
    }

    private static void BuildWinter(Node3D crown)
    {
        foreach (var (yaw, lean) in new[] { (30f, 55f), (150f, 60f), (270f, 50f), (90f, 30f), (210f, 35f) })
        {
            var direction = new Basis(Vector3.Up, Mathf.DegToRad(yaw)) * new Basis(Vector3.Right, Mathf.DegToRad(lean));
            var twig = Art.Cylinder(crown, Vector3.Zero, .08f, .03f, 1.8f, "6b4a2e");
            twig.Basis = direction;
            twig.Position = new Vector3(0, 4.6f, 0) + direction * new Vector3(0, 1.3f, 0);
            var snow = Art.Ball(crown, Vector3.Zero, new(.5f, .18f, .5f), SeasonsModels.Snow);
            snow.Position = new Vector3(0, 4.7f, 0) + direction * new Vector3(0, 1.4f, 0);
        }
        Art.Ball(crown, new(0, 3.3f, 0), new(1.1f, .25f, 1.1f), SeasonsModels.Snow);
    }

    /// <summary>The tree shakes for a moment: the apples fall, or a job is done.</summary>
    internal void Shake() => shake = 1;

    internal void Tick(float delta)
    {
        time += delta;
        shake = Mathf.Max(0, shake - delta * 1.5f);
        var crown = crowns[(int)look];
        crown.Rotation = new Vector3(0, 0, Mathf.Sin(time * 18) * .03f * shake);
    }
}
