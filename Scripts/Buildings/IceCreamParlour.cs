using Godot;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// The ice-cream parlour of the penguin Kornel (<c>docs/ICECREAM_PLAN.md</c>): a mint kiosk with its counter towards the
/// road, a pink and white striped awning over the counter, a giant cone on the roof that is seen from far away, a chain
/// of bulbs under the awning that light up at night with the windows of the valley, two benches and a pale paved apron
/// where the car pulls in. The frame is <see cref="IceCreamSite"/>; the plan is <see cref="IceCreamPlans"/>.
/// </summary>
internal sealed partial class IceCreamParlour : Node3D
{
    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly Node3D roofCone = new() { Name = "RoofCone" };
    private float spin;

    internal IceCreamSite Site { get; }

    /// <summary>The kiosk, the awning, the benches and the cone, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The stamps of the ice-cream card, for the chick (<see cref="IceCreamPlans.Stamps"/> bring him).</summary>
    internal int Stamps { get; set; }

    internal IceCreamParlour(IceCreamSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "IceCreamParlour";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        BuildPaint();
        BuildKiosk();
        BuildBenches();
    }

    /// <summary>Height above the node of the ground under a point of the frame.</summary>
    internal float Floor(float x, float z)
    {
        var p = Position + basis * new Vector3(x, 0, z);
        return ground.Height(p.X, p.Z) - Position.Y;
    }

    private Transform3D Frame => new(basis, Position);

    private Vector3 At(float x, float z, float lift = 0) => new(x, Floor(x, z) + lift, z);

    private Vector3 At(Vector2 p, float lift = 0) => At(p.X, p.Y, lift);

    /// <summary>A point of the frame in the world, on the ground.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => Position + basis * At(p.X, p.Y, lift);

    /// <summary>The giant cone turns slowly on the roof.</summary>
    internal void Tick(float delta)
    {
        spin = (spin + delta * .5f) % Mathf.Tau;
        roofCone.Rotation = new Vector3(0, spin, 0);
    }

    /// <summary>The pale apron, a pink stripe where the car stops by Kornel, and the way in from the road.</summary>
    private void BuildPaint()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        const float A = IceCreamPlans.ApronAcross;
        Rect(surface, -A, IceCreamPlans.ApronNear, A, IceCreamPlans.KioskFar + 1.5f, "e9e2d2", .03f);
        Rect(surface, -A + .6f, IceCreamPlans.ApronNear + .6f, A - .6f, IceCreamPlans.ApronFar - .6f, "f3eee2", .05f);
        Rect(surface, -6, 1.5f, 6, IceCreamPlans.ApronNear + .6f, "e9e2d2", .03f);
        // A pink square where a shift starts, under the cart.
        var cart = IceCreamPlans.CartSpot;
        Rect(surface, cart.X - 2.2f, cart.Y - 3.2f, cart.X + 2.2f, cart.Y + 3.2f, IceCreamPlans.AwningPink, .08f);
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

    /// <summary>
    /// The kiosk on a plinth that reaches down to the lowest ground under it: walls, the counter with its window, the
    /// striped awning sloping towards the road with the bulbs under its edge, the roof and the turning giant cone.
    /// </summary>
    private void BuildKiosk()
    {
        const float near = IceCreamPlans.KioskNear,
            far = IceCreamPlans.KioskFar,
            half = IceCreamPlans.KioskAcross,
            height = IceCreamPlans.KioskHeight;
        float depth = far - near,
            middle = (near + far) / 2;
        float low = Mathf.Min(
            Mathf.Min(Floor(-half, near), Floor(half, near)),
            Mathf.Min(Floor(-half, far), Floor(half, far))
        );
        var kiosk = new Node3D { Name = "Kiosk", Position = new Vector3(0, low, middle) };
        Solid.AddChild(kiosk);
        Art.Block(kiosk, new Vector3(0, -.4f, 0), new(half * 2 + .4f, 1.2f, depth + .4f), "d8cfc0");
        Art.Block(kiosk, new Vector3(0, height / 2 + .2f, 0), new(half * 2, height, depth), "bfe6d8");
        // The counter: a pink front up to the hands, a white ledge and a lit window above it.
        Art.Block(
            kiosk,
            new Vector3(0, .75f, -depth / 2 - .05f),
            new(half * 2 - 1, 1.1f, .2f),
            IceCreamPlans.AwningPink
        );
        Art.Block(kiosk, new Vector3(0, 1.36f, -depth / 2 - .35f), new(half * 2 - .8f, .14f, .8f), "fff6ec");
        Art.Window(kiosk, new Vector3(0, 2.3f, -depth / 2 - .04f), new(half * 2 - 1.6f, 1.5f, .1f), "8fd0e8");
        // Tubs of ice cream behind the window, one of each flavour.
        for (int i = 0; i < 5; i++)
            Art.Ball(
                kiosk,
                new Vector3(-2 + i, 1.6f, -depth / 2 + .3f),
                new(.7f, .45f, .7f),
                IceCreamPlans.ScoopColor((Flavour)i)
            );
        // The roof, a little wider than the walls, white with a pink edge.
        Art.Block(kiosk, new Vector3(0, height + .3f, 0), new(half * 2 + .8f, .2f, depth + .8f), "fff6ec");
        Art.Block(
            kiosk,
            new Vector3(0, height + .14f, 0),
            new(half * 2 + .9f, .12f, depth + .9f),
            IceCreamPlans.AwningPink
        );
        // The striped awning over the counter, sloping down towards the road.
        const int stripes = 9;
        float width = (half * 2 + .6f) / stripes;
        for (int i = 0; i < stripes; i++)
        {
            var stripe = Art.Block(
                kiosk,
                new Vector3(-half - .3f + (i + .5f) * width, height - .35f, -depth / 2 - 1.1f),
                new(width + .01f, .08f, 2.3f),
                i % 2 == 0 ? IceCreamPlans.AwningPink : IceCreamPlans.AwningWhite
            );
            stripe.RotationDegrees = new Vector3(-18, 0, 0);
            // A scallop of the edge, and a bulb under every other stripe.
            Art.Ball(
                kiosk,
                new Vector3(-half - .3f + (i + .5f) * width, height - .78f, -depth / 2 - 2.2f),
                new(width * .95f, .3f, .12f),
                i % 2 == 0 ? IceCreamPlans.AwningPink : IceCreamPlans.AwningWhite
            );
            if (i % 2 == 1)
            {
                var bulb = Art.Ball(
                    kiosk,
                    new Vector3(-half - .3f + (i + .5f) * width, height - 1.05f, -depth / 2 - 2.1f),
                    new(.2f, .26f, .2f),
                    "fff3c4"
                );
                bulb.MaterialOverride = Art.WindowMat("fff3c4");
            }
        }
        // The giant cone on the roof, turning: strawberry, vanilla and pistachio.
        roofCone.Position = new Vector3(0, height + .4f, 0);
        kiosk.AddChild(roofCone);
        var cone = IceCreamModels.Cone(new[] { Flavour.Pistachio, Flavour.Vanilla, Flavour.Strawberry }, 2.3f);
        roofCone.AddChild(cone);
        Obstacles.Box(Solid, new Vector3(0, low + height / 2, middle), new Vector3(half * 2, height + 1, depth));
    }

    /// <summary>Two white benches on the right of the apron, facing the kiosk's middle.</summary>
    private void BuildBenches()
    {
        foreach (var at in IceCreamPlans.Benches)
        {
            var bench = new Node3D
            {
                Name = "Bench",
                Position = At(at),
                Rotation = new Vector3(0, -Mathf.Pi / 2, 0),
            };
            Solid.AddChild(bench);
            Art.Block(bench, new Vector3(0, .5f, 0), new(2.2f, .12f, .6f), "fff6ec");
            Art.Block(bench, new Vector3(0, .95f, .28f), new(2.2f, .5f, .1f), IceCreamPlans.AwningPink);
            foreach (float x in new[] { -.9f, .9f })
                Art.Block(bench, new Vector3(x, .25f, 0), new(.12f, .5f, .5f), "8a8f98");
        }
    }
}
