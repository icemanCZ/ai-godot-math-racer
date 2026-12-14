using Godot;
using MathRacer.Foundation;
using MathRacer.Graphics;
using MathRacer.Ui;

namespace MathRacer.Characters;

public partial class Character : Node3D
{
    /// <summary>Assigned before the character enters the scene; roadside friends keep the default.</summary>
    internal ActorRole Role { get; set; } = RoadsideFriendRole.Instance;
    private Node3D wavingArm = null!;
    internal bool IsWaving { get; private set; }

    public void GreetPlayer(Vector3 player, bool active)
    {
        var position = Position;
        var markerDistance = position - player;
        markerDistance.Y = 0;
        markerDistanceBlend = Mathf.SmoothStep(8, 32, markerDistance.Length());
        IsWaving = active && position.DistanceSquaredTo(player) < 24 * 24;
        if (IsWaving && !StaysTurned)
        {
            var direction = player - position;
            if (direction.LengthSquared() > .1f)
                Rotation = new(0, Mathf.Atan2(direction.X, direction.Z), 0);
        }
    }

    public string DisplayName { get; private set; } = "";
    public string Greeting { get; private set; } = "";
    private Node3D model = null!;
    private float time;
    private float celebration;
    internal bool AnimationPaused;
    internal bool Running;

    public void Celebrate() => celebration = 2.5f;

    private Node3D? beacon;
    private float pingTime;

    /// <summary>Lights a tall beam over the character for a while, as the lookout tower does for waiting friends.</summary>
    internal void Ping(float seconds)
    {
        beacon ??= Art.Beacon(this, "7fe8ff");
        beacon.Visible = true;
        pingTime = seconds;
    }

    internal bool Pinged => pingTime > 0;

    private TaskMarker taskMarker = null!;
    private Label3D nameLabel = null!;
    private Sprite3D? roleIcon;
    private float markerDistanceBlend = 1;
    private float markerBlend = 1;

    /// <summary>How much higher the marker rides when seen from afar, above the balloon of the balloonist.</summary>
    private float farMarkerLift;
    public bool RewardAvailable { get; private set; } = true;
    public int Kind { get; private set; }
    public string FurColor { get; private set; } = "";

    public override void _Ready()
    {
        // Hats, aprons and other dress are put on right after the character is made, so the outline waits for them. The
        // first village of a valley is freed before then.
        Callable
            .From(() =>
            {
                if (IsInstanceValid(this))
                    Art.Outline(this);
            })
            .CallDeferred();
        if (Role.Icon != "")
            roleIcon = Art.RoleTaskIcon(taskMarker, Role.Icon);
        Guide(taskMarker.Visible);
    }

    /// <summary>The marker over the head is shown: the yellow one, or the destination's when <see cref="GuidedThere"/>.</summary>
    internal bool Guided => taskMarker.Visible;

    internal bool GuidedThere { get; private set; }

    /// <summary>The colour of the marker over the head, for the checks.</summary>
    internal Color MarkerColor => taskMarker.Modulate;

    public void Guide(bool visible, bool destination = false)
    {
        GuidedThere = visible && destination;
        taskMarker.Visible = visible;
        taskMarker.Text =
            destination ? "!"
            : roleIcon != null ? ""
            : "?";
        if (roleIcon != null)
            roleIcon.Visible = !destination;
        // A task for two has a red marker instead of the yellow one (docs/DUO_PLAN.md).
        taskMarker.Modulate = new Color(
            destination ? "63e7e0"
            : Role.ForTwo ? "ff3b30"
            : "ffeb3b"
        );
    }

    public void SetRewardAvailable(bool available)
    {
        RewardAvailable = available;
        taskMarker.Visible = available;
    }

    internal static Character Create(CharacterSpec spec) => Create(spec.Name, spec.Greeting, spec.Kind, spec.Fur);

    public static Character Create(string name, string greeting, int kind, string? furColor = null)
    {
        var a = new Character { DisplayName = name, Greeting = greeting };
        a.model = new Node3D();
        a.AddChild(a.model);
        string color = furColor
            ?? (
                kind == 0 ? "f3e8d5"
                : kind == 1 ? "e9a16a"
                : "b98d71"
            );
        a.Kind = kind;
        a.FurColor = color;
        Art.Ball(a.model, new(0, .8f, 0), new(.65f, .85f, .55f), color);
        Art.Ball(a.model, new(0, 1.8f, 0), new(.82f, .75f, .65f), color);
        Art.Ball(a.model, new(0, 1.5f, .5f), new(.5f, .33f, .26f), "fff0d9");
        foreach (float x in new[] { -.36f, .36f })
        {
            var ear = Art.Ball(
                a.model,
                new(x, kind == 0 ? 2.9f : 2.4f, 0),
                kind == 0 ? new(.23f, .8f, .22f) : new Vector3(.29f, kind == 1 ? .5f : .3f, .25f),
                color
            );
            ear.RotationDegrees = new Vector3(0, 0, -x * 22);
            Art.Ball(
                a.model,
                new(x, kind == 0 ? 2.93f : 2.45f, .19f),
                kind == 0 ? new(.1f, .55f, .06f) : new Vector3(.14f, .2f, .06f),
                "eab4ad"
            );
            Art.Ball(a.model, new(x, 1.93f, .56f), new(.19f, .23f, .12f), "fffaf0");
            Art.Ball(a.model, new(x, 1.92f, .66f), new(.09f, .12f, .05f), "384d51");
            Art.Ball(a.model, new(x - .025f, 1.98f, .71f), Vector3.One * .035f, "ffffff");
            Art.Ball(a.model, new(x, .24f, .26f), new(.32f, .22f, .4f), color);
        }
        Art.Ball(a.model, new(0, 1.58f, .76f), new(.13f, .1f, .09f), "6c5557");
        if (kind == 1)
        {
            var tail = Art.Ball(a.model, new(.5f, .7f, -.65f), new(.3f, .5f, .8f), color);
            tail.RotationDegrees = new(25, 30, 0);
            Art.Ball(a.model, new(.8f, 1, -1.1f), new(.25f, .3f, .32f), "fff0d9");
        }
        a.wavingArm = new Node3D { Position = new(.58f, 1.2f, 0) };
        a.model.AddChild(a.wavingArm);
        Art.Ball(a.wavingArm, new(.32f, -.15f, 0), new(.4f, .23f, .24f), color);
        Art.Ball(a.wavingArm, new(.6f, -.22f, 0), new(.25f, .26f, .25f), color);
        Art.Ball(a.model, new(-.67f, 1.05f, 0), new(.25f, .4f, .24f), color);
        a.taskMarker = Art.TaskMarker(a, new(0, 7.5f, 0), "?");
        a.nameLabel = Art.Sign(a, new(0, 3.65f, 0), name, 30);
        return a;
    }

    internal void DressAsSorcerer() => DressAsWitch();

    /// <summary>A flat paddle tail, two front teeth and a builder's cap.</summary>
    internal void DressAsBeaver()
    {
        var tail = Art.Ball(model, new(0, .25f, -.95f), new(.42f, .1f, .75f), "5b4636");
        tail.RotationDegrees = new(-12, 0, 0);
        for (int i = 0; i < 3; i++)
            Art.Block(model, new(0, .27f, -.7f - i * .3f), new(.6f, .02f, .03f), "47362a");
        foreach (float x in new[] { -.06f, .06f })
            Art.Block(model, new(x, 1.39f, .76f), new(.1f, .16f, .04f), "fffaf0");
        Art.Cylinder(model, new(0, 2.38f, 0), .62f, .5f, .3f, "f2b33d");
        Art.Block(model, new(0, 2.27f, .55f), new(.7f, .06f, .35f), "e09a2c");
    }

    /// <summary>A hard hat with a brim and a work apron for the people at the sawmill, brickworks and gravel works.</summary>
    internal void DressAsWorker(string hat)
    {
        Art.Cylinder(model, new(0, 2.42f, 0), .6f, .48f, .28f, hat);
        Art.Block(model, new(0, 2.3f, .55f), new(.74f, .06f, .36f), hat);
        Art.Block(model, new(0, .95f, .46f), new(.78f, .8f, .12f), "56707a");
    }

    /// <summary>A wide flowered hat, a sash across the chest and the golden medal of the mayor.</summary>
    internal void DressAsMayor()
    {
        Art.Cylinder(model, new(0, 2.5f, 0), .92f, .86f, .1f, "f2d6e4");
        Art.Cylinder(model, new(0, 2.78f, 0), .56f, .5f, .5f, "f2d6e4");
        Art.Cylinder(model, new(0, 2.64f, 0), .58f, .58f, .12f, "b5436b");
        Art.Ball(model, new(.38f, 2.82f, .4f), new(.19f, .13f, .19f), "ffd966");
        foreach (float angle in new[] { 0f, 1.25f, 2.5f, 3.75f, 5f })
            Art.Ball(
                model,
                new(.38f + Mathf.Sin(angle) * .17f, 2.82f, .4f + Mathf.Cos(angle) * .17f),
                new(.1f, .08f, .1f),
                "f4b1c6"
            );
        Art.Block(model, new(0, 1.05f, .5f), new(.16f, 1.25f, .1f), "c0504d").RotationDegrees = new(0, 0, 35);
        Art.Ball(model, new(-.28f, 1.22f, .52f), Vector3.One * .15f, "f3cf70");
    }

    /// <summary>A leather apron, a blue cap with goggles on it and a blowpipe with a glowing drop of glass.</summary>
    internal void DressAsGlassmaker()
    {
        Art.Block(model, new(0, .95f, .46f), new(.8f, 1.1f, .12f), "8a5e3c");
        Art.Block(model, new(0, 1.2f, .54f), new(.5f, .3f, .05f), "a87650");
        Art.Block(model, new(0, 1.45f, .3f), new(.08f, .5f, .08f), "8a5e3c").RotationDegrees = new(0, 0, 30);
        Art.Cylinder(model, new(0, 2.45f, 0), .66f, .58f, .3f, "3f6f9a");
        Art.Block(model, new(0, 2.36f, .55f), new(.74f, .06f, .3f), "345e84");
        foreach (float x in new[] { -.17f, .17f })
        {
            Art.Cylinder(model, new(x, 2.34f, .5f), .17f, .17f, .1f, "5b4636").RotationDegrees = new(90, 0, 0);
            Art.Ball(model, new(x, 2.34f, .57f), new(.28f, .28f, .1f), "bfe6f2");
        }
        var pipe = Art.Cylinder(model, new(-.67f, 1.05f, .8f), .035f, .035f, 1.7f, "6b6f73");
        pipe.RotationDegrees = new(90, 0, 0);
        Art.Ball(model, new(-.67f, 1.05f, 1.68f), Vector3.One * .3f, "ff9a3c");
        Art.Ball(model, new(-.67f, 1.05f, 1.7f), Vector3.One * .2f, "ffd24a");
    }

    /// <summary>A red cap with a white band, a yellow neckerchief and a signal paddle held up in the paw.</summary>
    internal void DressAsStationmaster()
    {
        Art.Cylinder(model, new(0, 2.5f, 0), .6f, .52f, .36f, "d9432f");
        Art.Cylinder(model, new(0, 2.38f, 0), .63f, .63f, .1f, "fff5df");
        Art.Block(model, new(0, 2.34f, .56f), new(.74f, .06f, .34f), "b8321f");
        Art.Ball(model, new(0, 2.7f, 0), Vector3.One * .09f, "f2c14e");
        Art.Ball(model, new(0, 1.28f, .5f), new(.42f, .16f, .16f), "f2c14e");
        Art.Cylinder(model, new(.9f, 1.6f, .1f), .035f, .035f, 1.5f, "a77a59");
        Art.Cylinder(model, new(.9f, 2.4f, .1f), .3f, .3f, .05f, "d9432f").RotationDegrees = new(90, 0, 0);
    }

    /// <summary>A khaki safari hat with a brown band, a green neckerchief and a bucket of fish in the paw.</summary>
    internal void DressAsZookeeper()
    {
        Art.Cylinder(model, new(0, 2.38f, 0), .8f, .8f, .07f, "cdae63");
        Art.Cylinder(model, new(0, 2.62f, 0), .52f, .46f, .42f, "d9bc72");
        Art.Cylinder(model, new(0, 2.47f, 0), .54f, .54f, .08f, "6b4a2e");
        Art.Ball(model, new(0, 2.84f, 0), new(.46f, .08f, .46f), "d9bc72");
        Art.Ball(model, new(0, 1.28f, .5f), new(.42f, .16f, .16f), "5aa86f");
        Art.Cylinder(model, new(.92f, .95f, .35f), .26f, .21f, .34f, "d9432f");
        Art.Ball(model, new(.88f, 1.18f, .35f), new(.22f, .06f, .09f), "b8c7d1");
        Art.Ball(model, new(.97f, 1.2f, .38f), new(.18f, .05f, .08f), "9fb3c0");
    }

    internal void DressAsBandit(string scarf)
    {
        nameLabel.Hide();
        Art.Cylinder(model, new(0, 1.27f, 0), .45f, .47f, .18f, scarf);
        Art.Ball(model, new(.38f, 1.13f, .12f), new(.16f, .25f, .12f), scarf).RotateZ(.42f);
        Art.Block(model, new(0, 2.19f, .47f), new(.99f, .13f, .26f), "5a4f65");
    }

    internal void DressAsWitch()
    {
        nameLabel.Position += Vector3.Up * .45f;
        Art.Cylinder(model, new(0, 2.46f, 0), .96f, .92f, .13f, "453758");
        Art.Cylinder(model, new(0, 2.95f, 0), .63f, .025f, 1.05f, "534165").RotationDegrees = new Vector3(0, 0, -10);
        Art.Cylinder(model, new(0, 2.56f, 0), .64f, .56f, .16f, "9d63a8");
        Art.Block(model, new(0, 2.57f, .61f), new(.21f, .15f, .065f), "ffd376");
    }

    /// <summary>
    /// Farther from the camera than this, the waving arm and the bobbing are a pixel or two and are not moved: there are
    /// some seventy characters in the valley, and each move is a call into the engine.
    /// </summary>
    private const float StillDistance = 150;

    private float stillCheck;
    private bool still;
    private float shownMarkerSize = -1;

    public override void _Process(double delta)
    {
        if (AnimationPaused)
            return;
        float dt = (float)delta;
        time += dt;
        if (pingTime > 0 && (pingTime -= dt) <= 0 && beacon != null)
            beacon.Visible = false;
        bool celebrating = celebration > 0;
        if (celebrating)
            celebration = Mathf.Max(0, celebration - dt);
        if ((stillCheck -= dt) <= 0)
        {
            stillCheck = .5f;
            still =
                GetViewport()?.GetCamera3D() is { } camera
                && Viewpoints.DistanceSquared(camera.GlobalPosition, GlobalPosition) > StillDistance * StillDistance;
        }
        markerBlend = Mathf.Lerp(markerBlend, markerDistanceBlend, 1 - Mathf.Exp(-dt * 8));
        float markerSize = Mathf.Lerp(.5f, 1, markerBlend);
        if (markerSize != shownMarkerSize)
        {
            shownMarkerSize = markerSize;
            taskMarker.PixelSize = .0011f * markerSize;
            if (roleIcon != null)
                roleIcon.PixelSize = .00055f * markerSize;
        }
        // The marker is seen from afar and keeps bobbing; this is a field of its own, not a call into the engine.
        taskMarker.AnchorPosition =
            Vector3.Up
            * (
                markerLift
                + farMarkerLift * (1 - markerBlend)
                + Mathf.Lerp(4.7f, 7.5f, markerBlend)
                + Mathf.Sin(time * 2.4f) * Mathf.Lerp(.15f, .6f, markerBlend)
            );
        TickNeck(dt);
        if (still)
            return;
        wavingArm.Rotation = Running
            ? new(Mathf.Sin(time * 17) * .7f, 0, -.35f)
            : new(0, 0, (IsWaving || celebrating) ? .95f + Mathf.Sin(time * 9) * .48f : -.35f);
        var bob = Vector3.Up * Mathf.Sin(time * 1.8f) * .045f;
        if (Running)
            bob += Vector3.Up * Mathf.Abs(Mathf.Sin(time * 12)) * .24f;
        if (celebrating)
            bob += Vector3.Up * Mathf.Abs(Mathf.Sin(celebration * 7)) * .65f;
        model.Position = bob;
    }
}
