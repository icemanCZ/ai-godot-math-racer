using System;
using Godot;
using MathRacer.Graphics;
using MathRacer.Tasks;

namespace MathRacer.Buildings;

/// <summary>
/// The signs of the traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>), each a small model on a grey pole that faces the
/// cars it is for, drawn after the Czech road signs of vyhláška 294/2015 Sb., so that a child knows them again in the
/// street: P 6 STOP, IP 6 of the zebra crossing, A 10 before the traffic light, A 12b of the children by the nursery
/// and IP 2 at its bump.
/// </summary>
internal static class TrafficSigns
{
    private const string Pole = "8d939a",
        Red = "d3352c",
        White = "f6f4ee",
        Blue = "2f6fc4",
        Black = "26282c";

    /// <summary>A pole at <paramref name="foot"/> whose sign, at the top, faces <paramref name="facing"/> (in the parent).</summary>
    private static Node3D Post(Node3D parent, Vector3 foot, Vector2 facing, string name)
    {
        var post = new Node3D { Name = name, Position = foot };
        parent.AddChild(post);
        post.Rotation = new Vector3(0, Mathf.Atan2(facing.X, facing.Y), 0);
        Art.Cylinder(post, new(0, 1.3f, 0), .06f, .06f, 2.6f, Pole);
        return post;
    }

    /// <summary>
    /// A flat plate of <paramref name="corners"/> corners facing +Z: a short cylinder laid on its side, first turned
    /// about its own axis by <paramref name="spin"/> (π/8 puts an octagon's edge on top). Godot's cylinder has at least
    /// four sides, so a triangle is made by <see cref="Triangle"/>.
    /// </summary>
    private static void Disc(Node3D parent, Vector3 center, float radius, int corners, float spin, string color)
    {
        var plate = Art.Cylinder(parent, center, radius, radius, .04f, color);
        ((CylinderMesh)plate.Mesh).RadialSegments = corners;
        plate.Basis = new Basis(Vector3.Right, Mathf.Pi / 2) * new Basis(Vector3.Up, spin);
    }

    /// <summary>
    /// A flat equilateral triangle facing +Z, corner up, whose corners lie <paramref name="radius"/> from
    /// <paramref name="center"/>: a thin prism, whose box is centred a quarter of the radius above the triangle's middle.
    /// </summary>
    private static void Triangle(Node3D parent, Vector3 center, float radius, string color) =>
        Art.Mesh(
            parent,
            new PrismMesh { Size = new(radius * Mathf.Sqrt(3), radius * 1.5f, .04f) },
            center + new Vector3(0, radius * .25f, 0),
            Vector3.One,
            color
        );

    /// <summary>P 6 "Stůj, dej přednost v jízdě!": the red octagon with a white rim and the white word STOP.</summary>
    internal static Node3D Stop(Node3D parent, Vector3 foot, Vector2 facing)
    {
        var post = Post(parent, foot, facing, "StopSign");
        Disc(post, new(0, 2.75f, .08f), .62f, 8, Mathf.Pi / 8, White);
        Disc(post, new(0, 2.75f, .11f), .55f, 8, Mathf.Pi / 8, Red);
        var word = new Label3D
        {
            Text = "STOP",
            FontSize = 64,
            PixelSize = .005f,
            OutlineSize = 0,
            Modulate = new Color(White),
            Position = new(0, 2.75f, .145f),
            Shaded = false,
        };
        post.AddChild(word);
        return post;
    }

    /// <summary>
    /// The face of a Czech informative sign with a triangle (IP 2, IP 6): a blue square with a thin white line round
    /// its edge and a white triangle, corner up, in the middle; its picture goes at z = .15.
    /// </summary>
    private static Node3D BlueSquare(Node3D parent, Vector3 foot, Vector2 facing, string name)
    {
        var post = Post(parent, foot, facing, name);
        Art.Block(post, new(0, 2.75f, .07f), new(1.0f, 1.0f, .03f), Blue);
        Art.Block(post, new(0, 2.75f, .09f), new(.92f, .92f, .01f), White);
        Art.Block(post, new(0, 2.75f, .1f), new(.86f, .86f, .01f), Blue);
        Triangle(post, new(0, 2.66f, .12f), .46f, White);
        return post;
    }

    /// <summary>
    /// The face of a Czech warning sign (A 10, A 12b): a red triangle, corner up, with a thin white rim outside and a
    /// white face inside; its picture goes at z = .14.
    /// </summary>
    private static Node3D Warning(Node3D parent, Vector3 foot, Vector2 facing, string name)
    {
        var post = Post(parent, foot, facing, name);
        Triangle(post, new(0, 2.75f, .06f), .71f, White);
        Triangle(post, new(0, 2.75f, .08f), .66f, Red);
        Triangle(post, new(0, 2.75f, .11f), .44f, White);
        return post;
    }

    /// <summary>A black block of the pictogram, turned in its plane by <paramref name="degrees"/>.</summary>
    private static void Stroke(Node3D post, float x, float y, float z, Vector2 size, float degrees = 0) =>
        Art.Block(post, new(x, y, z), new(size.X, size.Y, .02f), Black).RotationDegrees = new Vector3(0, 0, degrees);

    /// <summary>
    /// IP 6 "Přechod pro chodce": in the white triangle of the blue square a man in a hat striding to the right over the
    /// stripes of a zebra.
    /// </summary>
    internal static Node3D Crossing(Node3D parent, Vector3 foot, Vector2 facing)
    {
        var post = BlueSquare(parent, foot, facing, "CrossingSign");
        for (int i = 0; i < 5; i++)
            Stroke(post, -.2f + i * .1f, 2.5f, .15f, new(.045f, .09f));
        // The walker: a hat, a head, a body, arms swinging and legs apart.
        Stroke(post, .02f, 2.955f, .15f, new(.11f, .02f));
        Stroke(post, .02f, 2.98f, .15f, new(.06f, .04f));
        Art.Ball(post, new(.02f, 2.9f, .15f), new(.045f, .045f, .01f), Black);
        Stroke(post, .01f, 2.76f, .15f, new(.08f, .2f), -6);
        Stroke(post, -.05f, 2.76f, .15f, new(.035f, .15f), -25);
        Stroke(post, .07f, 2.76f, .15f, new(.035f, .15f), 25);
        Stroke(post, -.04f, 2.6f, .15f, new(.045f, .17f), -22);
        Stroke(post, .06f, 2.6f, .15f, new(.045f, .17f), 22);
        return post;
    }

    /// <summary>IP 2 "Zpomalovací práh": in the white triangle of the blue square the black hump of a bump.</summary>
    internal static Node3D Bump(Node3D parent, Vector3 foot, Vector2 facing)
    {
        var post = BlueSquare(parent, foot, facing, "BumpSign");
        Stroke(post, 0, 2.53f, .15f, new(.42f, .05f));
        Art.Ball(post, new(0, 2.55f, .15f), new(.11f, .07f, .01f), Black);
        return post;
    }

    /// <summary>A 10 "Světelné signály": in the triangle the red, amber and green lamps, one under another.</summary>
    internal static Node3D Lights(Node3D parent, Vector3 foot, Vector2 facing)
    {
        var post = Warning(parent, foot, facing, "LightsSign");
        string[] lamps = { Red, "f2b51f", "2e9e4f" };
        for (int i = 0; i < 3; i++)
        {
            float y = 2.88f - i * .14f;
            Art.Ball(post, new(0, y, .135f), new(.064f, .064f, .01f), Black);
            Art.Ball(post, new(0, y, .145f), new(.052f, .052f, .01f), lamps[i]);
        }
        return post;
    }

    /// <summary>
    /// A 12b "Děti": in the triangle two children walking to the left, a smaller girl in a skirt in front and a bigger
    /// boy with a satchel on his back who holds her hand.
    /// </summary>
    internal static Node3D Children(Node3D parent, Vector3 foot, Vector2 facing)
    {
        var post = Warning(parent, foot, facing, "ChildrenSign");
        const float z = .14f,
            ground = 2.55f;
        foreach (var (x, size, girl) in new[] { (-.11f, .8f, true), (.09f, 1f, false) })
        {
            Art.Ball(post, new(x, ground + .33f * size, z), new(.045f * size, .045f * size, .01f), Black);
            if (girl)
                Triangle(post, new(x, ground + .17f * size, z - .01f), .09f * size, Black);
            else
                Stroke(post, x, ground + .2f * size, z, new(.075f, .15f));
            Stroke(post, x - .025f * size, ground + .06f * size, z, new Vector2(.035f, .13f) * size, -16);
            Stroke(post, x + .025f * size, ground + .06f * size, z, new Vector2(.035f, .13f) * size, 16);
        }
        // The boy's satchel, and his hand in hers.
        Stroke(post, .155f, 2.76f, z, new(.06f, .09f));
        Stroke(post, -.01f, 2.71f, z, new(.15f, .025f), 12);
        return post;
    }

    /// <summary>A sign of a fruit shop, a fire station and such: a coloured board on two legs with a picture of balls.</summary>
    internal static void Board(Node3D parent, Vector3 foot, float yaw, string color, string[] dots)
    {
        var board = new Node3D { Position = foot, Rotation = new Vector3(0, yaw, 0) };
        parent.AddChild(board);
        foreach (int side in new[] { -1, 1 })
            Art.Block(board, new(side * .55f, .6f, 0), new(.08f, 1.2f, .08f), "6b4a2e");
        Art.Block(board, new(0, 1.25f, 0), new(1.4f, .7f, .08f), color);
        for (int i = 0; i < dots.Length; i++)
            Art.Ball(board, new(-.4f + i * .4f, 1.25f, .07f), new(.14f, .14f, .05f), dots[i]);
    }
}

/// <summary>
/// The traffic light at the middle crossroads of the park: four poles, one at each corner on the right of the way that
/// comes up to it, each with a head of three lamps facing that way. The head for the near street (index 0) shows what the
/// lesson says (<see cref="TrafficSignal"/>); the one opposite shows the same, the two from the sides the other colour.
/// Outside a lesson that needs it, amber blinks. Each lamp has a material of its own, made here (never shared).
/// </summary>
internal sealed partial class TrafficLight : Node3D
{
    private readonly StandardMaterial3D[][] lamps = new StandardMaterial3D[4][];
    private float time;

    internal TrafficSignal Signal { get; private set; } = TrafficSignal.Blinking;

    private static readonly Color[] On = { new("ff3b30"), new("ffb21f"), new("33d16a") };
    private static readonly Color[] Off = { new("4a1f1d"), new("4a3a1a"), new("1d3a26") };

    /// <summary>
    /// Builds the four poles round the crossroads at <paramref name="center"/>; <paramref name="floor"/> gives the
    /// ground's height under a point of the parent.
    /// </summary>
    internal TrafficLight(Vector2 center, Func<float, float, float> floor)
    {
        Name = "TrafficLight";
        float corner = TrafficParkPlans.HalfStreet + 1;
        // For each way coming up (from the near street, from the far one, from the left, from the right): the corner on
        // its right, and the way the head faces (back towards the cars).
        var heads = new (Vector2 Corner, Vector2 Facing)[]
        {
            (new(-corner, -corner), new(0, -1)),
            (new(corner, corner), new(0, 1)),
            (new(-corner, corner), new(-1, 0)),
            (new(corner, -corner), new(1, 0)),
        };
        for (int h = 0; h < 4; h++)
        {
            var (offset, facing) = heads[h];
            var p = center + offset;
            var pole = new Node3D { Name = $"Head{h}", Position = new(p.X, floor(p.X, p.Y), p.Y) };
            AddChild(pole);
            pole.Rotation = new Vector3(0, Mathf.Atan2(facing.X, facing.Y), 0);
            Art.Cylinder(pole, new(0, 1.6f, 0), .08f, .08f, 3.2f, "3d4247");
            Art.Block(pole, new(0, 3.55f, .05f), new(.46f, 1.3f, .32f), "2b2f33");
            // A white rim round the black box, as the lights have.
            Art.Block(pole, new(0, 3.55f, 0), new(.6f, 1.44f, .1f), "f2f0ea");
            lamps[h] = new StandardMaterial3D[3];
            for (int i = 0; i < 3; i++)
            {
                var material = new StandardMaterial3D
                {
                    AlbedoColor = Off[i],
                    EmissionEnabled = true,
                    Emission = On[i],
                    EmissionEnergyMultiplier = 0,
                    Roughness = .4f,
                };
                var lamp = Art.Ball(pole, new(0, 3.95f - i * .4f, .22f), new(.15f, .15f, .06f), "000000");
                lamp.MaterialOverride = material;
                // A small visor over each lamp.
                Art.Block(pole, new(0, 4.1f - i * .4f, .3f), new(.36f, .04f, .18f), "2b2f33");
                lamps[h][i] = material;
            }
        }
        Show(TrafficSignal.Blinking, true);
    }

    /// <summary>Sets what the light shows; the blinking amber moves on in <see cref="Tick"/>.</summary>
    internal void Show(TrafficSignal signal, bool force = false)
    {
        if (signal == Signal && !force)
            return;
        Signal = signal;
        Paint();
    }

    internal void Tick(float delta)
    {
        if (Signal != TrafficSignal.Blinking)
            return;
        bool before = Mathf.PosMod(time, 1) < .5f;
        time += delta;
        if (before != Mathf.PosMod(time, 1) < .5f)
            Paint();
    }

    /// <summary>Whether a lamp of a head shines now: 0 red, 1 amber, 2 green.</summary>
    internal bool Lit(int head, int lamp) => lamps[head][lamp].EmissionEnergyMultiplier > 0;

    private void Paint()
    {
        bool blink = Mathf.PosMod(time, 1) < .5f;
        for (int h = 0; h < 4; h++)
        {
            bool main = h < 2;
            var shown = Signal switch
            {
                TrafficSignal.Blinking => (false, blink, false),
                TrafficSignal.Red => main ? (true, false, false) : (false, false, true),
                TrafficSignal.RedAmber => main ? (true, true, false) : (false, true, false),
                _ => main ? (false, false, true) : (true, false, false),
            };
            Set(h, 0, shown.Item1);
            Set(h, 1, shown.Item2);
            Set(h, 2, shown.Item3);
        }
    }

    private void Set(int head, int lamp, bool on)
    {
        var material = lamps[head][lamp];
        material.AlbedoColor = on ? On[lamp] : Off[lamp];
        material.EmissionEnergyMultiplier = on ? 2.2f : 0;
    }
}
